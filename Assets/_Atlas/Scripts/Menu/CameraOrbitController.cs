using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Orbita a camera ao redor de um alvo (o planeta) usando o botão esquerdo
/// do mouse para arrastar, e a roda do mouse para dar zoom
///
/// Durante o foco em uma região (controlado pelo RegionSelector), a órbita
/// fica desativada e a camera é posicionada manualmente
/// </summary>
public class CameraOrbitController : MonoBehaviour
{
    [Header("Alvo")]
    public Transform target;

    [Header("Órbita")]
    public float xSpeed = 5f;
    public float ySpeed = 4f;
    public float yMinLimit = -80f;
    public float yMaxLimit = 80f;

    [Header("Zoom")]
    public float distance = 12f;
    public float minDistance = 6f;
    public float maxDistance = 20f;
    public float zoomSpeed = 0.01f;

    private float x;
    private float y;
    private bool orbitEnabled = true;

    void Start()
    {
        Vector3 angles = transform.eulerAngles;
        x = angles.y;
        y = angles.x;
    }

    void LateUpdate()
    {
        if (target == null) return;

        if (orbitEnabled && Mouse.current != null)
        {
            Vector2 mouseDelta = Vector2.zero;
            bool isDragging = Mouse.current.leftButton.isPressed;
            if (isDragging)
                mouseDelta = Mouse.current.delta.ReadValue();

            float scroll = Mouse.current.scroll.ReadValue().y;

            bool hasInput = (isDragging && mouseDelta.sqrMagnitude > 0.0001f) || Mathf.Abs(scroll) > 0.0001f;
            if (!hasInput) return;

            if (isDragging)
            {
                x += mouseDelta.x * xSpeed * 0.02f;
                y -= mouseDelta.y * ySpeed * 0.02f;
                y = ClampAngle(y, yMinLimit, yMaxLimit);
            }

            distance = Mathf.Clamp(distance - scroll * zoomSpeed, minDistance, maxDistance);

            Quaternion rotation = Quaternion.Euler(y, x, 0);
            Vector3 position = rotation * new Vector3(0f, 0f, -distance) + target.position;

            transform.rotation = rotation;
            transform.position = position;
        }
    }

    private float ClampAngle(float angle, float min, float max)
    {
        if (angle < -360f) angle += 360f;
        if (angle > 360f) angle -= 360f;
        return Mathf.Clamp(angle, min, max);
    }

    public void SetOrbitEnabled(bool enabled)
    {
        orbitEnabled = enabled;
    }

    /// <summary>
    /// Sincroniza os ângulos internos com a posição atual da camera
    /// depois de mover camera manualmente, antes de reativar a órbita, tava dando um mini stutter, não mais
    /// </summary>
    public void SyncAnglesFromCurrentTransform()
    {
        Vector3 angles = transform.eulerAngles;
        x = angles.y;
        y = angles.x > 180f ? angles.x - 360f : angles.x;
        if (target != null)
            distance = Vector3.Distance(transform.position, target.position);
    }

    public bool IsOrbitEnabled => orbitEnabled;
}