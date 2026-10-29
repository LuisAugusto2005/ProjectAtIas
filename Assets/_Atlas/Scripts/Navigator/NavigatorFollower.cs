using UnityEngine;

/// <summary>
/// Floats near the player's shoulder.
/// </summary>
public class NavigatorFollower : MonoBehaviour
{
    [SerializeField] private Transform target;          // Player transform.
    [SerializeField] private Transform visual;          // Child containing the navigator model (receives the bob).
    [SerializeField] private Vector3 offset = new Vector3(0.7f, 1.9f, -0.2f);
    [Tooltip("Apply the horizontal offset relative to the camera to keep the navigator visible.")]
    [SerializeField] private bool relativeToCamera = true;
    [SerializeField] private float smoothTime = 0.25f;
    [SerializeField] private float bobAmplitude = 0.08f;
    [SerializeField] private float bobFrequency = 1.6f;
    [SerializeField] private float teleportDistance = 15f;   // Catch up immediately after a respawn.

    [Header("Facing")]
    [Tooltip("Turn the visual to face the same direction as the player.")]
    [SerializeField] private bool faceSameDirectionAsTarget = true;
    [Tooltip("Model correction: the Y rotation at which the visual looks forward.")]
    [SerializeField] private float visualYawOffset = 90f;
    [SerializeField] private float turnSpeed = 6f;

    [Header("Walls")]
    [Tooltip("Keep the navigator out of walls by moving it closer to the player when the ideal spot is blocked.")]
    [SerializeField] private bool avoidWalls = true;
    [Tooltip("Layers treated as obstacles. The player and triggers are always ignored.")]
    [SerializeField] private LayerMask obstacleMask = ~((1 << 2) | (1 << 5)); // Everything except Ignore Raycast and UI.
    [Tooltip("Collision radius, slightly larger than the model including the bob.")]
    [SerializeField] private float collisionRadius = 0.3f;
    [Tooltip("Height above the player pivot used as the cast origin. It must stay inside the player body.")]
    [SerializeField] private float anchorHeight = 1.4f;
    [Tooltip("Switch shoulders when the current side is blocked and the other is free.")]
    [SerializeField] private bool switchSides = true;
    [SerializeField] private float sideSwitchSpeed = 2.5f;

    private Vector3 velocity;
    private Camera cam;
    private float side = 1f;        // 1 = right, -1 = left.
    private float sideBlend = 1f;   // Eases toward side so switching shoulders is a flight, not a jump.
    private readonly RaycastHit[] hits = new RaycastHit[16];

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

        Vector3 anchor = target.position + Vector3.up * anchorHeight;

        if (avoidWalls && switchSides) ChooseSide(anchor, right, forward);
        sideBlend = Mathf.MoveTowards(sideBlend, side, Time.deltaTime * sideSwitchSpeed);

        Vector3 desired = OffsetPoint(right, forward, sideBlend);
        if (avoidWalls) desired = ClampToFreeSpace(anchor, desired);

        if ((desired - transform.position).sqrMagnitude > teleportDistance * teleportDistance)
            transform.position = desired;

        Vector3 next = Vector3.SmoothDamp(transform.position, desired, ref velocity, smoothTime);

        // Smoothing can cut through a corner; if it does, pull toward the player immediately.
        if (avoidWalls)
        {
            Vector3 clamped = ClampToFreeSpace(anchor, next);
            if (clamped != next) velocity = Vector3.zero;
            next = clamped;
        }
        transform.position = next;

        if (visual != null)
        {
            visual.localPosition = Vector3.up * (Mathf.Sin(Time.time * bobFrequency) * bobAmplitude);

            if (faceSameDirectionAsTarget)
            {
                // PlayerController rotates the transform, so its forward is the facing direction.
                Vector3 facing = Vector3.ProjectOnPlane(target.forward, Vector3.up);
                if (facing.sqrMagnitude > 0.001f)
                {
                    Quaternion desiredRot = Quaternion.LookRotation(facing.normalized, Vector3.up)
                                            * Quaternion.Euler(0f, visualYawOffset, 0f);
                    float t = 1f - Mathf.Exp(-turnSpeed * Time.deltaTime);   // Frame rate independent smoothing.
                    visual.rotation = Quaternion.Slerp(visual.rotation, desiredRot, t);
                }
            }
        }
    }

    private Vector3 OffsetPoint(Vector3 right, Vector3 forward, float sideSign) =>
        target.position + right * (offset.x * sideSign) + Vector3.up * offset.y + forward * offset.z;

    /// <summary>
    /// Switches shoulders when the current side is much more blocked than the other, with hysteresis to avoid flicker.
    /// </summary>
    private void ChooseSide(Vector3 anchor, Vector3 right, Vector3 forward)
    {
        float current = FreeFraction(anchor, OffsetPoint(right, forward, side));
        if (current > 0.75f) return;

        float other = FreeFraction(anchor, OffsetPoint(right, forward, -side));
        if (other > current + 0.25f) side = -side;
    }

    private float FreeFraction(Vector3 anchor, Vector3 point)
    {
        float dist = Vector3.Distance(anchor, point);
        return dist < 0.001f ? 1f : Vector3.Distance(anchor, ClampToFreeSpace(anchor, point)) / dist;
    }

    /// <summary>
    /// Like a third person camera: sphere casts from the player to the point and stops before the first wall.
    /// </summary>
    private Vector3 ClampToFreeSpace(Vector3 anchor, Vector3 point)
    {
        Vector3 toPoint = point - anchor;
        float dist = toPoint.magnitude;
        if (dist < 0.001f) return point;
        Vector3 dir = toPoint / dist;

        int count = Physics.SphereCastNonAlloc(anchor, collisionRadius, dir, hits, dist, obstacleMask, QueryTriggerInteraction.Ignore);
        float nearest = dist;
        for (int i = 0; i < count; i++)
        {
            Transform t = hits[i].transform;
            if (t.IsChildOf(target) || t.IsChildOf(transform)) continue;
            if (hits[i].distance <= 0f) continue; // Ignore hits where the sphere starts overlapping, e.g. the player is against a wall.
            nearest = Mathf.Min(nearest, hits[i].distance);
        }
        return nearest < dist ? anchor + dir * nearest : point;
    }
}
