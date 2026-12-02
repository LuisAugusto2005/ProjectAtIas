using UnityEngine;

namespace Atlas.Battle
{
    /// <summary>
    /// Drives the main camera during a fight: eased moves between shots, a slow handheld drift and shakes.
    /// The exploration camera script is disabled meanwhile (BattleController does that).
    /// </summary>
    public sealed class BattleCamera
    {
        private readonly Transform transform;
        private readonly Camera camera;
        private Vector3 fromPosition, toPosition, fromLook, toLook;
        private float elapsed, duration;
        private float shakeAmplitude, shakeTime, shakeDuration;
        private float fovFrom, fovTo;
        private float punch, punchTime, punchDuration;
        private float time;

        public BattleCamera(Camera camera)
        {
            this.camera = camera;
            transform = camera.transform;
            toPosition = fromPosition = transform.position;
            toLook = fromLook = transform.position + transform.forward * 10f;
            fovFrom = fovTo = camera.fieldOfView;
        }

        public Camera Camera => camera;
        public bool Moving => elapsed < duration;
        /// <summary>Handheld sway, in degrees. 0 = locked-off.</summary>
        public float Drift { get; set; } = 0.35f;

        public void Cut(Vector3 position, Vector3 lookAt, float fov = -1f)
        {
            fromPosition = toPosition = position;
            fromLook = toLook = lookAt;
            elapsed = duration = 0f;
            if (fov > 0f) fovFrom = fovTo = fov;
            Apply();
        }

        public void Move(Vector3 position, Vector3 lookAt, float seconds, float fov = -1f)
        {
            fromPosition = CurrentPosition;
            fromLook = CurrentLook;
            fovFrom = Mathf.Lerp(fovFrom, fovTo, Blend); // not the camera's own: a punch may be on it
            toPosition = position;
            toLook = lookAt;
            if (fov > 0f) fovTo = fov;
            elapsed = 0f;
            duration = Mathf.Max(0.01f, seconds);
        }

        public void Shake(float amplitude, float seconds)
        {
            if (amplitude < shakeAmplitude * Mathf.Clamp01(1f - shakeTime / Mathf.Max(shakeDuration, 0.01f))) return;
            shakeAmplitude = amplitude;
            shakeDuration = seconds;
            shakeTime = 0f;
        }

        /// <summary>The lens kicks in by some degrees and eases back (a blow landing).</summary>
        public void Punch(float degrees, float seconds)
        {
            punch = degrees;
            punchTime = 0f;
            punchDuration = Mathf.Max(0.01f, seconds);
        }

        private float Blend => duration <= 0f ? 1f : Ease(Mathf.Clamp01(elapsed / duration));
        private Vector3 CurrentPosition => Vector3.Lerp(fromPosition, toPosition, Blend);
        private Vector3 CurrentLook => Vector3.Lerp(fromLook, toLook, Blend);

        // Ease in-out with a soft landing (quintic smootherstep).
        private static float Ease(float t) => t * t * t * (t * (t * 6f - 15f) + 10f);

        public void Tick(float dt)
        {
            time += dt;
            elapsed += dt;
            shakeTime += dt;
            punchTime += dt;
            Apply();
        }

        private void Apply()
        {
            Vector3 position = CurrentPosition;
            Vector3 look = CurrentLook;
            Quaternion rotation = Quaternion.LookRotation(look - position, Vector3.up);
            float sway = Drift;
            rotation *= Quaternion.Euler(
                (Mathf.PerlinNoise(time * 0.23f, 1.7f) - 0.5f) * 2f * sway,
                (Mathf.PerlinNoise(4.2f, time * 0.19f) - 0.5f) * 2f * sway,
                0f);
            if (shakeTime < shakeDuration)
            {
                float k = shakeAmplitude * (1f - shakeTime / shakeDuration);
                position += rotation * new Vector3(
                    (Mathf.PerlinNoise(time * 31f, 0.3f) - 0.5f) * 2f * k,
                    (Mathf.PerlinNoise(0.8f, time * 29f) - 0.5f) * 2f * k, 0f);
                rotation *= Quaternion.Euler(0f, 0f, (Mathf.PerlinNoise(time * 23f, 5.1f) - 0.5f) * 6f * k);
            }
            transform.SetPositionAndRotation(position, rotation);
            float kick = punchTime < punchDuration ? punch * Mathf.Pow(1f - punchTime / punchDuration, 2f) : 0f;
            camera.fieldOfView = Mathf.Lerp(fovFrom, fovTo, Blend) - kick;
        }
    }
}
