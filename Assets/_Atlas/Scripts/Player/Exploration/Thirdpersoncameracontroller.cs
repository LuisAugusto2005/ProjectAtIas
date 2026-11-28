using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Camera de terceira pessoa: orbita ao redor de um alvo (o player)
/// seguindo o movimento do mouse, com o cursor travado no centro da tela
/// </summary>
public class ThirdPersonCameraController : MonoBehaviour
{
    [Header("Alvo")]
    public Transform target; // o player
    [Tooltip("Altura acima do target para onde a camera aponta")]
    public float pivotHeight = 1.6f;

    [Header("Órbita (mouse)")]
    public float xSpeed = 6f;
    public float ySpeed = 4f;
    public float yMinLimit = -30f;
    public float yMaxLimit = 60f;

    [Header("Zoom")]
    public float distance = 5f;
    public float minDistance = 2f;
    public float maxDistance = 8f;
    public float zoomSpeed = 0.01f;
    [Min(0f)] public float zoomKeyboardSpeed = 4f;
    [Min(0f)] public float zoomGamepadSpeed = 4f;

    [Header("Colisão da camera")]
    [Tooltip("O que conta como obstáculo capaz de empurrar a câmera pra mais perto")]
    public LayerMask collisionMask = ~0;
    [Tooltip("'Grossura' do teste de colisão (SphereCast). Valores maiores evitam a camera encostar demais na parede")]
    public float collisionRadius = 0.3f;
    [Tooltip("Margem extra entre a camera e o obstáculo, pra não ficar colada na parede")]
    public float collisionBuffer = 0.15f;
    [Tooltip("Quão rápido a camera reage ao aproximar/afastar por causa de colisão")]
    public float collisionSmoothSpeed = 15f;

    [Header("Cursor")]
    [Tooltip("Trava o cursor no centro da tela e esconde ele")]
    public bool lockCursor = true;
    [Tooltip("Tecla para soltar/travar o cursor de novo (útil pra debug)")]
    public Key toggleCursorKey = Key.Escape;

    private float x;
    private float y;
    private bool cursorLocked;
    private bool dialogueActive;
    private bool cursorLockedBeforeDialogue;
    private int dialogueClosedFrame = -1;

    public bool IsDialogueActive => dialogueActive;

    [Header("Dialogue framing")]
    [Min(0.1f)] public float dialogueTransitionDuration = 0.65f;
    [Min(1.5f)] public float dialogueDistance = 3.6f;
    private Vector3 shotPosition;
    private Quaternion shotRotation;
    private Vector3 transitionPosition;
    private Quaternion transitionRotation;
    private float transitionElapsed;
    private bool returningFromDialogue;
    private Transform dialogueNpc;
    private Vector3 dialogueFocus;

    /// <param name="focus">
    /// Where the conversation partner is, as seen from the player: for a person their feet, for a big prop the side
    /// of it facing the player. Framed from the pivot, the harbour's stone lantern put the camera inside the stone.
    /// </param>
    public void BeginDialogueShot(Transform npc, Vector3? focus = null)
    {
        dialogueNpc = npc;
        dialogueFocus = focus ?? npc.position;
        SetDialogueActive(true);
        Vector3 axis = Vector3.ProjectOnPlane(dialogueFocus - target.position, Vector3.up).normalized;
        if (axis.sqrMagnitude < 0.01f) axis = target.forward;
        Vector3 side = Vector3.Cross(Vector3.up, axis);
        Vector3 center = (dialogueFocus + target.position) * 0.5f + Vector3.up * 1.35f;
        Vector3 preferred = center + side * dialogueDistance + Vector3.up * 0.45f;
        Vector3 alternate = center - side * dialogueDistance + Vector3.up * 0.45f;
        // Favor a side-on view, keeping free screen space beside the speaker.
        if (AvailableDistance(center, alternate) > AvailableDistance(center, preferred) + 0.5f)
            preferred = alternate;
        shotPosition = ResolveDialogueCollision(center, preferred);
        Vector3 right = Vector3.Cross(Vector3.up, (center - shotPosition).normalized).normalized;
        shotRotation = Quaternion.LookRotation(center + right * 0.85f - shotPosition, Vector3.up);
    }

    /// <summary>Moves to a fixed shot (pause menu) with the dialogue transition; SetDialogueActive(false) returns to orbit.</summary>
    public void BeginFocusShot(Vector3 position, Vector3 lookAt)
    {
        dialogueNpc = null;
        SetDialogueActive(true);
        shotPosition = ResolveDialogueCollision(lookAt, position);
        shotRotation = Quaternion.LookRotation(lookAt - shotPosition, Vector3.up);
    }

    private float AvailableDistance(Vector3 origin, Vector3 destination)
    {
        Vector3 delta = destination - origin;
        float available = delta.magnitude;
        foreach (var hit in Physics.SphereCastAll(origin, collisionRadius, delta.normalized, available,
            collisionMask, QueryTriggerInteraction.Ignore))
        {
            if (hit.transform.IsChildOf(target) || (dialogueNpc != null && hit.transform.IsChildOf(dialogueNpc))) continue;
            available = Mathf.Min(available, Mathf.Max(0.1f, hit.distance - collisionBuffer));
        }
        return available;
    }

    private Vector3 ResolveDialogueCollision(Vector3 origin, Vector3 destination)
    {
        return origin + (destination - origin).normalized * AvailableDistance(origin, destination);
    }

    private void StartDialogueTransition()
    {
        transitionPosition = transform.position;
        transitionRotation = transform.rotation;
        transitionElapsed = 0f;
    }

    public void SetDialogueActive(bool active)
    {
        if (dialogueActive == active) return;
        dialogueActive = active;
        StartDialogueTransition();
        if (active)
        {
            returningFromDialogue = false;
            shotPosition = transform.position;
            shotRotation = transform.rotation;
            cursorLockedBeforeDialogue = cursorLocked;
            SetCursorLocked(false);
        }
        else
        {
            returningFromDialogue = true;
            dialogueClosedFrame = Time.frameCount;
            SetCursorLocked(cursorLockedBeforeDialogue);
        }
    }

    // Distância realmente aplicada a camera
    // Normalmente igual a "distance", mas fica menor temporariamente quando tem um obstáculo no caminho
    private float currentDistance;

    void Start()
    {
        Vector3 angles = transform.eulerAngles;
        x = angles.y;
        y = angles.x;
        currentDistance = distance;

        SetCursorLocked(lockCursor);
    }

    void Update()
    {
        if (dialogueActive || returningFromDialogue || dialogueClosedFrame == Time.frameCount) return;

        if (Keyboard.current != null && Keyboard.current[toggleCursorKey].wasPressedThisFrame)
        {
            SetCursorLocked(!cursorLocked);
        }
    }

    void LateUpdate()
    {
        if (dialogueActive)
        {
            transitionElapsed += Time.unscaledDeltaTime;
            float blend = Mathf.SmoothStep(0f, 1f, transitionElapsed / dialogueTransitionDuration);
            Vector3 position = Vector3.Lerp(transitionPosition, shotPosition, blend);
            if (target != null && dialogueNpc != null)
            {
                Vector3 center = (target.position + dialogueFocus) * 0.5f + Vector3.up * 1.35f;
                position = ResolveDialogueCollision(center, position);
            }
            transform.SetPositionAndRotation(position, Quaternion.Slerp(transitionRotation, shotRotation, blend));
            return;
        }

        if (target == null) return;

        // Só aplicamos o olhar do mouse quando o cursor está travado
        // Assim, se o jogador destravar (ex: pra um menu de pausa), a camera não fica girando sozinha por causa do cursor livre
        if (cursorLocked && !returningFromDialogue && Mouse.current != null && dialogueClosedFrame != Time.frameCount)
        {
            Vector2 mouseDelta = Mouse.current.delta.ReadValue();
            x += mouseDelta.x * xSpeed * 0.02f;
            y -= mouseDelta.y * ySpeed * 0.02f;
            y = ClampAngle(y, yMinLimit, yMaxLimit);
        }

        float zoomDelta = 0f;
        if (!returningFromDialogue)
        {
            if (Mouse.current != null)
                zoomDelta += Mouse.current.scroll.ReadValue().y * zoomSpeed;

            if (Keyboard.current != null)
            {
                float keyboardZoom = (Keyboard.current.pageUpKey.isPressed ? 1f : 0f)
                    - (Keyboard.current.pageDownKey.isPressed ? 1f : 0f);
                zoomDelta += keyboardZoom * zoomKeyboardSpeed * Time.unscaledDeltaTime;
            }

            if (Gamepad.current != null)
            {
                float gamepadZoom = (Gamepad.current.rightShoulder.isPressed ? 1f : 0f)
                    - (Gamepad.current.leftShoulder.isPressed ? 1f : 0f);
                zoomDelta += gamepadZoom * zoomGamepadSpeed * Time.unscaledDeltaTime;
            }
        }

        distance = Mathf.Clamp(distance - zoomDelta, minDistance, maxDistance);

        Quaternion rotation = Quaternion.Euler(y, x, 0);
        Vector3 pivot = target.position + Vector3.up * pivotHeight;
        Vector3 backDirection = rotation * Vector3.back; // direção da camera se afastando do pivot

        // Verifica se existe algo no caminho entre o pivot e a distância desejada
        // Se houver, aproxima a camera até um pouco antes do obstáculo, em vez de deixar ela atravessar a parede
        float targetDistance = distance;
        if (Physics.SphereCast(pivot, collisionRadius, backDirection, out RaycastHit hit, distance, collisionMask, QueryTriggerInteraction.Ignore))
        {
            targetDistance = Mathf.Clamp(hit.distance - collisionBuffer, 0.1f, distance);
        }

        currentDistance = Mathf.Lerp(currentDistance, targetDistance, collisionSmoothSpeed * Time.deltaTime);

        Vector3 desiredPosition = pivot + backDirection * currentDistance;

        if (returningFromDialogue)
        {
            transitionElapsed += Time.unscaledDeltaTime;
            float blend = Mathf.SmoothStep(0f, 1f, transitionElapsed / dialogueTransitionDuration);
            Vector3 returnPosition = ResolveDialogueCollision(pivot, Vector3.Lerp(transitionPosition, desiredPosition, blend));
            transform.SetPositionAndRotation(returnPosition,
                Quaternion.Slerp(transitionRotation, rotation, blend));
            if (blend >= 1f) returningFromDialogue = false;
            return;
        }

        transform.rotation = rotation;
        transform.position = desiredPosition;
    }

    private void SetCursorLocked(bool locked)
    {
        cursorLocked = locked;
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    public void EnableControl()
    {
        enabled = true;

        Animator introAnimator = GetComponent<Animator>();
        if (introAnimator != null)
            introAnimator.enabled = false;
    }

    private float ClampAngle(float angle, float min, float max)
    {
        if (angle < -360f) angle += 360f;
        if (angle > 360f) angle -= 360f;
        return Mathf.Clamp(angle, min, max);
    }
}
