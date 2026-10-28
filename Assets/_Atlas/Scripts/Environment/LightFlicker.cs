using UnityEngine;

/// <summary>Faz a luz tremer como fogo (braseiros, tochas)</summary>
[RequireComponent(typeof(Light))]
public class LightFlicker : MonoBehaviour
{
    [SerializeField, Range(0f, 1f)] private float amount = 0.25f;
    [SerializeField] private float speed = 6f;

    private Light fireLight;
    private float baseIntensity;
    private float seed;

    private void Start()
    {
        fireLight = GetComponent<Light>();
        baseIntensity = fireLight.intensity;
        seed = Random.value * 100f;
    }

    private void Update()
    {
        float noise = Mathf.PerlinNoise(seed, Time.time * speed) - 0.5f;
        fireLight.intensity = baseIntensity * (1f + noise * 2f * amount);
    }
}
