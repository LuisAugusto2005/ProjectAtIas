using UnityEngine;

/// <summary>
/// Floats near the player's shoulder.
/// </summary>
public class NavigatorFollower : MonoBehaviour
{
    [SerializeField] private Transform target; // Player transform.
    [SerializeField] private Transform visual; // Child containing the navigator model.
    [SerializeField] private Vector3 offset = new Vector3(0.7f, 1.9f, -0.2f);
    [Tooltip("Apply the horizontal offset relative to the camera to keep the navigator visible.")]
    [SerializeField] private bool relativeToCamera = true;
    [SerializeField] private float smoothTime = 0.25f;
    [SerializeField] private float bobAmplitude = 0.08f;
    [SerializeField] private float bobFrequency = 1.6f;
    [SerializeField] private float teleportDistance = 15f; // Catch up immediately after a respawn.
    [SerializeField, Min(0f)] private float facingTurnSpeed = 540f;

    private Vector3 velocity;
    private Camera cam;

    private void Start() => cam = Camera.main;

    private void LateUpdate()
    {
        if (target == null) return;

        Vector3 right = relativeToCamera && cam != null
            ? Vector3.ProjectOnPlane(cam.transform.right, Vector3.up).normalized
            : target.right;
        Vector3 forward = relativeToCamera && cam != null
            ? Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized
            : target.forward;

        Vector3 desired = target.position + right * offset.x + Vector3.up * offset.y + forward * offset.z;

        if ((desired - transform.position).sqrMagnitude > teleportDistance * teleportDistance)
            transform.position = desired;

        transform.position = Vector3.SmoothDamp(transform.position, desired, ref velocity, smoothTime);

        Vector3 facing = Vector3.ProjectOnPlane(target.forward, Vector3.up);
        if (facing.sqrMagnitude > 0.001f)
        {
            Quaternion desiredRotation = Quaternion.LookRotation(facing, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                desiredRotation,
                facingTurnSpeed * Time.deltaTime);
        }

        if (visual != null)
            visual.localPosition = Vector3.up * (Mathf.Sin(Time.time * bobFrequency) * bobAmplitude);
    }
}
