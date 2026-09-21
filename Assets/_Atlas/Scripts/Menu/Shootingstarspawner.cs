using System.Collections;
using UnityEngine;

/// <summary>
/// Gera "estrelas cadentes" (partículas rápidas com rastro) em intervalos aleatorios, riscando o céu em direções random
/// </summary>
[RequireComponent(typeof(ParticleSystem))]
public class ShootingStarSpawner : MonoBehaviour
{
    [Header("Intervalo entre estrelas caindo (segundos)")]
    public float minInterval = 4f;
    public float maxInterval = 12f;

    public Transform skyCenter;
    [Tooltip("Raio")]
    public float spawnRadius = 300f;

    [Header("Movimento")]
    public float minSpeed = 80f;
    public float maxSpeed = 150f;
    public float lifetime = 1.2f;
    public float size = 0.12f;

    private ParticleSystem ps;

    void Awake()
    {
        ps = GetComponent<ParticleSystem>();
    }

    void Start()
    {
        StartCoroutine(SpawnLoop());
    }

    private IEnumerator SpawnLoop()
    {
        while (true)
        {
            float wait = Random.Range(minInterval, maxInterval);
            yield return new WaitForSeconds(wait);
            SpawnOne();
        }
    }

    private void SpawnOne()
    {
        Vector3 center = skyCenter != null ? skyCenter.position : Vector3.zero;

        // Nasce em um ponto aleatório na superfície da ""esfera"" do céu
        Vector3 startPoint = center + Random.onUnitSphere * spawnRadius;

        Vector3 outward = (startPoint - center).normalized;
        Vector3 randomTangent = Vector3.Cross(outward, Random.onUnitSphere).normalized;

        float speed = Random.Range(minSpeed, maxSpeed);

        var emitParams = new ParticleSystem.EmitParams
        {
            position = startPoint,
            velocity = randomTangent * speed,
            startLifetime = lifetime,
            startSize = size,
            applyShapeToPosition = false
        };

        ps.Emit(emitParams, 1);
    }
}   