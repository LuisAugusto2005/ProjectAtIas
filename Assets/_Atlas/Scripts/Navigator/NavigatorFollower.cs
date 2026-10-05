using UnityEngine;

/// <summary>Flutua perto do ombro do jogador (estilo Pod do Nier / Navi).</summary>
public class NavigatorFollower : MonoBehaviour
{
    [SerializeField] private Transform target;          // jogador
    [SerializeField] private Transform visual;          // filho com o modelo (recebe o "bob")
    [SerializeField] private Vector3 offset = new Vector3(0.7f, 1.9f, -0.2f);
    [Tooltip("Se ligado, o offset X segue o lado direito da CÂMERA (fica sempre visível na tela).")]
    [SerializeField] private bool relativeToCamera = true;
    [SerializeField] private float smoothTime = 0.25f;
    [SerializeField] private float bobAmplitude = 0.08f;
    [SerializeField] private float bobFrequency = 1.6f;
    [SerializeField] private float teleportDistance = 15f;   // se o jogador "sumir" (respawn), teleporta

    [Header("Direção do olhar")]
    [Tooltip("Faz o Visual encarar a mesma direção que o jogador.")]
    [SerializeField] private bool faceSameDirectionAsTarget = true;
    [Tooltip("Correção do modelo: rotação Y em que o Visual 'olha para frente'. No seu caso, 90.")]
    [SerializeField] private float visualYawOffset = 90f;
    [SerializeField] private float turnSpeed = 6f;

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

        if (visual != null)
        {
            visual.localPosition = Vector3.up * (Mathf.Sin(Time.time * bobFrequency) * bobAmplitude);

            if (faceSameDirectionAsTarget)
            {
                // O jogador gira via transform.rotation (PlayerController), então basta ler o forward dele
                Vector3 facing = Vector3.ProjectOnPlane(target.forward, Vector3.up);
                if (facing.sqrMagnitude > 0.001f)
                {
                    Quaternion desiredRot = Quaternion.LookRotation(facing.normalized, Vector3.up)
                                            * Quaternion.Euler(0f, visualYawOffset, 0f);
                    float t = 1f - Mathf.Exp(-turnSpeed * Time.deltaTime);   // suavização independente de FPS
                    visual.rotation = Quaternion.Slerp(visual.rotation, desiredRot, t);
                }
            }
        }
    }
}