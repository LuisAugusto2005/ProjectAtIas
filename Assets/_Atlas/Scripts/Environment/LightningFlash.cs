using System.Collections;
using UnityEngine;

/// <summary>
/// Random lightning (the storm over Susanoo's island): the light flashes one to three times every few seconds and an
/// optional bolt shows at a random spot around this object. Runs on scaled time, so nothing flashes while paused.
/// </summary>
[RequireComponent(typeof(Light))]
public class LightningFlash : MonoBehaviour
{
    [SerializeField] private Vector2 interval = new Vector2(4f, 10f);
    [SerializeField] private float peakIntensity = 8f;
    [SerializeField] private float flashDuration = 0.16f;
    [Tooltip("Optional visible bolt, enabled only during a flash and moved to a random spot around this object.")]
    [SerializeField] private Renderer bolt;
    [SerializeField] private float boltRadius = 40f;

    private Light flash;

    private void Start()
    {
        flash = GetComponent<Light>();
        flash.intensity = 0f;
        if (bolt != null) bolt.enabled = false;
        StartCoroutine(Storm());
    }

    private IEnumerator Storm()
    {
        while (true)
        {
            yield return new WaitForSeconds(Random.Range(interval.x, interval.y));
            if (bolt != null)
            {
                float a = Random.value * Mathf.PI * 2f, r = Random.Range(0.3f, 1f) * boltRadius;
                bolt.transform.position = transform.position + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                bolt.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            }
            int flashes = Random.Range(1, 4);
            for (int i = 0; i < flashes; i++)
            {
                float peak = peakIntensity * Random.Range(0.6f, 1f);
                if (bolt != null) bolt.enabled = true;
                for (float t = 0f; t < flashDuration; t += Time.deltaTime)
                {
                    flash.intensity = peak * Mathf.Exp(-t / (flashDuration * 0.35f));
                    yield return null;
                }
                flash.intensity = 0f;
                if (bolt != null) bolt.enabled = false;
                yield return new WaitForSeconds(Random.Range(0.06f, 0.2f));
            }
        }
    }
}
