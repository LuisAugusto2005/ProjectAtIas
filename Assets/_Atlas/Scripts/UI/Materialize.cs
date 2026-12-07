using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Atlas.UI
{
    /// <summary>
    /// A hologram switching on: when the object is enabled it grows from nothing with a small overshoot, its renderers
    /// stutter on and off for the first part of the effect, its lights come up with it, and an optional ring
    /// (<see cref="burst"/>) sweeps outwards once. The cutscenes enable it as a shot's cue
    /// (<see cref="CutsceneDirector.Shot.cues"/>); it runs on unscaled time.
    /// </summary>
    public sealed class Materialize : MonoBehaviour
    {
        [Min(0.1f)] public float seconds = 1.4f;
        [Tooltip("Por quanto do efeito a imagem pisca, de 0 a 1.")]
        [Range(0f, 1f)] public float flickerPart = 0.55f;
        [Tooltip("Anel que se abre uma vez quando o objeto surge. Opcional; começa invisível.")]
        public Transform burst;
        [Min(0f)] public float burstScale = 3f;

        private Vector3 scale;
        private readonly List<Renderer> renderers = new List<Renderer>();
        private Light[] lights;
        private float[] intensities;

        private void Awake()
        {
            scale = transform.localScale;
            foreach (var r in GetComponentsInChildren<Renderer>(true))
                if (burst == null || !r.transform.IsChildOf(burst)) renderers.Add(r);
            // A flickering light keeps its own intensity (LightFlicker reads it in Start, mid-effect): leave those alone.
            lights = System.Array.FindAll(GetComponentsInChildren<Light>(true), l => l.GetComponent("LightFlicker") == null);
            intensities = new float[lights.Length];
            for (int i = 0; i < lights.Length; i++) intensities[i] = lights[i].intensity;
        }

        private void OnEnable() => StartCoroutine(Play());

        private IEnumerator Play()
        {
            if (burst != null) burst.gameObject.SetActive(true);
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                float k = t / seconds;
                transform.localScale = scale * Overshoot(Mathf.Clamp01(k / 0.7f));
                bool lit = k > flickerPart || Mathf.PerlinNoise(t * 22f, 0.37f) > 0.42f;
                foreach (var r in renderers) r.enabled = lit;
                for (int i = 0; i < lights.Length; i++) lights[i].intensity = intensities[i] * k * (lit ? 1f : 0.25f);
                if (burst != null)
                {
                    float b = Mathf.Clamp01(k / 0.6f);
                    burst.localScale = Vector3.one * (burstScale * b);
                    if (b >= 1f) burst.gameObject.SetActive(false);
                }
                yield return null;
            }
            transform.localScale = scale;
            foreach (var r in renderers) r.enabled = true;
            for (int i = 0; i < lights.Length; i++) lights[i].intensity = intensities[i];
            if (burst != null) burst.gameObject.SetActive(false);
        }

        /// <summary>0 to 1 with a soft overshoot past 1 before settling (an ease-out-back).</summary>
        private static float Overshoot(float x)
        {
            const float c = 1.6f;
            float u = x - 1f;
            return 1f + (c + 1f) * u * u * u + c * u * u;
        }
    }
}
