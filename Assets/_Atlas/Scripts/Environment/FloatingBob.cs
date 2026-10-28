using UnityEngine;

/// <summary>Faz um objeto boiar na água (sobe, desce e balança devagar), usado nos barcos</summary>
public class FloatingBob : MonoBehaviour
{
    [SerializeField] private float amplitude = 0.05f;
    [SerializeField] private float frequency = 0.35f;
    [SerializeField] private float rollDegrees = 2.5f;

    private Vector3 basePosition;
    private Quaternion baseRotation;
    private float seed;

    private void Start()
    {
        basePosition = transform.localPosition;
        baseRotation = transform.localRotation;
        seed = Random.value * 100f;
    }

    private void Update()
    {
        float t = Time.time * frequency * Mathf.PI * 2f + seed;
        transform.localPosition = basePosition + Vector3.up * (Mathf.Sin(t) * amplitude);
        transform.localRotation = baseRotation * Quaternion.Euler(Mathf.Sin(t * 0.8f + 1f) * rollDegrees, 0f, Mathf.Cos(t * 0.6f) * rollDegrees);
    }
}
