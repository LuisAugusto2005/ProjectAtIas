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
        if (Keyboard.current != null && Keyboard.current[toggleCursorKey].wasPressedThisFrame)
        {
            SetCursorLocked(!cursorLocked);
        }
    }

    void LateUpdate()
    {
        if (target == null || Mouse.current == null) return;

        // Só aplicamos o olhar do mouse quando o cursor está travado
        // Assim, se o jogador destravar (ex: pra um menu de pausa), a camera não fica girando sozinha por causa do cursor livre
        if (cursorLocked)
        {
            Vector2 mouseDelta = Mouse.current.delta.ReadValue();
            x += mouseDelta.x * xSpeed * 0.02f;
            y -= mouseDelta.y * ySpeed * 0.02f;
            y = ClampAngle(y, yMinLimit, yMaxLimit);
        }

        float scroll = Mouse.current.scroll.ReadValue().y;
        distance = Mathf.Clamp(distance - scroll * zoomSpeed, minDistance, maxDistance);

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