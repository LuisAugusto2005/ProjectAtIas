using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Componente central do personagem
/// Lê o input (novo Input System), calcula a direção de movimento relativa a camera, aplica gravidade, 
/// e "delega" toda a lógica de "o que fazer agora" para o state machine (IdleState, WalkState, e futuramente outros)
///
/// Este script exige um CharacterController e um Animator no mesmo objeto
/// (a Unity adiciona o CharacterController automaticamente se faltar)
/// </summary>
[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(Animator))]
public class PlayerController : MonoBehaviour
{
    [Header("Referências")]
    [Tooltip("Transform usado como referência de direção para o movimento (geralmente a camera)")]
    public Transform cameraReference;

    [Header("Movimento")]
    public float walkSpeed = 3.5f;
    [Tooltip("Velocidade correndo (segurando Shift / apertando o analógico esquerdo)")]
    public float runSpeed = 6f;
    [Tooltip("Quão rápido o personagem ganha velocidade até a velocidade de andar (unidades/seg²)")]
    public float acceleration = 10f;
    [Tooltip("Quão rápido o personagem perde velocidade até parar (unidades/seg²)")]
    public float deceleration = 14f;
    public float rotationSpeed = 10f;
    public float gravity = -20f;

    [Header("Animator")]
    [Tooltip("Nome do parâmetro Float no Animator Controller com a velocidade relativa à de andar (0 = parado, 1 = andando, runSpeed/walkSpeed = correndo)")]
    public string speedParam = "Speed";
    [Tooltip("Tempo de suavização ao mudar o valor de Speed no Animator")]
    public float animatorDampTime = 0.1f;

    [Header("Intro cinemática (opcional)")]
    [Tooltip("Nome do parâmetro Trigger no Animator usado para sair da animação de intro e ir para o Idle")]
    public string introDoneTrigger = "IntroDone";

    public CharacterController Controller { get; private set; }
    public Animator Animator { get; private set; }
    public PlayerStateMachine StateMachine { get; private set; }

    /// <summary>Input bruto do jogador, cada eixo entre -1 e 1.</summary>
    public Vector2 MoveInput { get; private set; }

    /// <summary>Direção de movimento já convertida para o espaço do mundo, relativa à câmera.</summary>
    public Vector3 MoveDirectionWorld { get; private set; }

    /// <summary>Se o botão de correr está pressionado (os estados decidem se isso vira corrida).</summary>
    public bool RunHeld { get; private set; }

    /// <summary>
    /// Velocidade atual já suavizada (entre 0 e a MaxSpeed do estado atual). O movimento real do personagem
    /// E o parâmetro Speed do Animator usam sempre este MESMO valor — assim eles nunca ficam dessincronizados,
    /// o que é a causa mais comum do efeito de "deslizar" ao andar
    /// </summary>
    public float CurrentSpeed { get; private set; }

    public float WalkSpeed => walkSpeed;
    public float RunSpeed => runSpeed;

    public bool IsDialogueActive { get; private set; }

    /// <summary>
    /// Another script moves the character (the boss fight): input, gravity and movement stop, and the Animator's
    /// Speed is left alone. Unlike disabling the component, the intro's EndIntro event cannot turn it back on.
    /// </summary>
    public bool ScriptedControl { get; set; }

    public void SetDialogueActive(bool active)
    {
        IsDialogueActive = active;
        MoveInput = Vector2.zero;
        RunHeld = false;
        MoveDirectionWorld = Vector3.zero;
        CurrentSpeed = 0f;
        if (Animator != null && Animator.runtimeAnimatorController != null)
            Animator.SetFloat(speedParam, 0f);
    }

    private float verticalVelocity;

    void Awake()
    {
        Controller = GetComponent<CharacterController>();
        Animator = ResolveAnimator();
        StateMachine = new PlayerStateMachine();
    }

    /// <summary>
    /// The outfit's Animator (Greek, Meso...) when a PlayerCharacterVisual child exists, otherwise the placeholder's.
    /// Both expose the same parameters (Speed, IntroDone) and fire EndIntro at the end of the intro.
    /// </summary>
    private Animator ResolveAnimator()
    {
        var visual = GetComponentInChildren<Atlas.Exploration.PlayerCharacterVisual>();
        if (visual != null && visual.Animator != null)
        {
            if (TryGetComponent(out Animator own) && own != visual.Animator) own.enabled = false;
            return visual.Animator;
        }
        return GetComponent<Animator>();
    }

    void Start()
    {
        if (cameraReference == null && Camera.main != null)
            cameraReference = Camera.main.transform;

        StateMachine.Initialize(new IdleState(this));
    }

    void Update()
    {
        if (ScriptedControl) return;
        ReadInput();
        UpdateCurrentSpeed();
        UpdateVerticalVelocity();
        ApplyMovement();
        Animator.SetFloat(speedParam, walkSpeed > 0f ? CurrentSpeed / walkSpeed : 0f, animatorDampTime, Time.deltaTime);
        StateMachine.Tick();
    }

    void FixedUpdate()
    {
        StateMachine.FixedTick();
    }

    private void ReadInput()
    {
        if (IsDialogueActive)
        {
            MoveInput = Vector2.zero;
            MoveDirectionWorld = Vector3.zero;
            RunHeld = false;
            return;
        }

        Vector2 raw = Vector2.zero;
        bool run = false;

        if (Keyboard.current != null)
        {
            if (Keyboard.current.wKey.isPressed) raw.y += 1f;
            if (Keyboard.current.sKey.isPressed) raw.y -= 1f;
            if (Keyboard.current.dKey.isPressed) raw.x += 1f;
            if (Keyboard.current.aKey.isPressed) raw.x -= 1f;
            run |= Keyboard.current.leftShiftKey.isPressed;
        }

        // Se tiver um controle conectado com o stick mais "puxado" que o teclado, usa o stick (dá pra jogar com os dois sem conflito)
        if (Gamepad.current != null)
        {
            Vector2 stick = Gamepad.current.leftStick.ReadValue();
            if (stick.sqrMagnitude > raw.sqrMagnitude)
                raw = stick;
            run |= Gamepad.current.leftStickButton.isPressed;
        }

        RunHeld = run;

        MoveInput = Vector2.ClampMagnitude(raw, 1f);

        // Converte o input local (x = lateral, y = frente/trás) para o espaço do mundo, relativo pra onde a camera está olhando
        // assim "W" sempre anda "pra frente da camera"
        Vector3 camForward = cameraReference != null ? cameraReference.forward : Vector3.forward;
        Vector3 camRight = cameraReference != null ? cameraReference.right : Vector3.right;
        camForward.y = 0f;
        camRight.y = 0f;
        camForward.Normalize();
        camRight.Normalize();

        MoveDirectionWorld = camForward * MoveInput.y + camRight * MoveInput.x;
    }

    private void UpdateVerticalVelocity()
    {
        if (Controller.isGrounded && verticalVelocity < 0f)
            verticalVelocity = -2f; // pequena força pra manter "grudado" no chão
        else
            verticalVelocity += gravity * Time.deltaTime;
    }

    public void EndIntro()
    {
        if (!string.IsNullOrEmpty(introDoneTrigger))
            Animator.SetTrigger(introDoneTrigger);

        enabled = true;
    }

    /// <summary>
    /// Suaviza a velocidade atual em direção à velocidade desejada (com base no quanto o input está "puxado"),
    /// usando taxas diferentes para acelerar e desacelerar
    /// É essa rampa que dá a sensação de peso e evita o personagem sair andando/parando instantaneamente
    /// </summary>
    private void UpdateCurrentSpeed()
    {
        float maxSpeed = StateMachine.CurrentState != null ? StateMachine.CurrentState.MaxSpeed : walkSpeed;
        float targetSpeed = MoveInput.magnitude * maxSpeed;
        float rate = targetSpeed > CurrentSpeed ? acceleration : deceleration;
        CurrentSpeed = Mathf.MoveTowards(CurrentSpeed, targetSpeed, rate * Time.deltaTime);
    }

    /// <summary>
    /// Aplica o movimento horizontal (usando a CurrentSpeed já suavizada) e a
    /// gravidade, e rotaciona o personagem suavemente para encarar a direção
    /// do movimento. Chamado todo frame, independente do estado atual
    /// </summary>
    private void ApplyMovement()
    {
        Vector3 motion = MoveDirectionWorld * CurrentSpeed;
        motion.y = verticalVelocity;
        Controller.Move(motion * Time.deltaTime);

        if (MoveDirectionWorld.sqrMagnitude > 0.001f && CurrentSpeed > 0.05f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(MoveDirectionWorld, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }
    }
}
