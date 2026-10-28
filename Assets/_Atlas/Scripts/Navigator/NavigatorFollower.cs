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

    [Header("Paredes")]
    [Tooltip("Impede o Navi de entrar nas paredes: se o lugar ideal estiver bloqueado, ele chega mais perto do jogador.")]
    [SerializeField] private bool avoidWalls = true;
    [Tooltip("Camadas que contam como obstáculo. O próprio jogador e triggers são sempre ignorados.")]
    [SerializeField] private LayerMask obstacleMask = ~((1 << 2) | (1 << 5)); // tudo menos Ignore Raycast e UI
    [Tooltip("Raio de colisão do Navi, um pouco maior que o modelo (inclui o bob).")]
    [SerializeField] private float collisionRadius = 0.3f;
    [Tooltip("Altura, a partir do pivô do jogador, de onde se testa o caminho até o Navi. Precisa ficar DENTRO do corpo do jogador.")]
    [SerializeField] private float anchorHeight = 1.4f;
    [Tooltip("Se o ombro atual estiver bloqueado e o outro livre, o Navi troca de lado.")]
    [SerializeField] private bool switchSides = true;
    [SerializeField] private float sideSwitchSpeed = 2.5f;

    private Vector3 velocity;
    private Camera cam;
    private float side = 1f;        // 1 = direita, -1 = esquerda
    private float sideBlend = 1f;   // vai suavemente até "side", para a troca de ombro ser um voo e não um salto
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

        // A suavização pode cortar caminho por dentro de uma quina; se isso acontecer, puxa para perto do jogador na hora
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

    private Vector3 OffsetPoint(Vector3 right, Vector3 forward, float sideSign) =>
        target.position + right * (offset.x * sideSign) + Vector3.up * offset.y + forward * offset.z;

    /// <summary>
    /// Troca de ombro quando o lado atual está bem mais bloqueado que o outro (com folga, para não ficar alternando)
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
    /// Igual câmera de terceira pessoa: lança uma esfera do jogador até o ponto e para antes da primeira parede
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
            if (hits[i].distance <= 0f) continue; // esfera já começou encostada (ex.: jogador colado na parede), ignora esse
            nearest = Mathf.Min(nearest, hits[i].distance);
        }
        return nearest < dist ? anchor + dir * nearest : point;
    }
}
