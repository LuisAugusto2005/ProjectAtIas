using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Atlas.Battle
{
    /// <summary>
    /// What the whole picture does during a boss attack.
    /// <list type="bullet">
    /// <item><b>Mood</b>: the world goes dark and the attack does not. The storm and night looks of the levels use
    /// negative exposure and a colour filter, which would turn every white flash grey; so during an attack the
    /// "Battle Mood" profile brings the grading back to neutral and a curtain drawn between the world and the effects
    /// takes over the darkness (the level's own exposure and filter, times how dark the attack wants it).</item>
    /// <item><b>Pulse</b>: a blow bends and lights the picture for an instant ("Battle Impact").</item>
    /// <item><b>Hit stop</b>: time holds for a few frames.</item>
    /// </list>
    /// The profiles live in <c>Resources/BattleFx</c>, made by Atlas > Battle > Create Attack Look Profiles and free to
    /// tune by hand. Being assets also keeps their post-processing variants in a build.
    /// </summary>
    public sealed class BattleScreenFx : MonoBehaviour
    {
        private static readonly int CurtainId = Shader.PropertyToID("_AtlasCurtain");

        private Volume mood, impact;
        private GameObject curtain;
        private Material curtainMaterial;
        private float moodTarget, moodSpeed = 2f, dark = 1f, darkTarget = 1f;
        private Color levelLight = Color.white; // linear: what the level's own grading multiplies the world by
        private Coroutine hold;

        private void Awake()
        {
            mood = MakeVolume("Battle Mood", 200f);
            impact = MakeVolume("Battle Impact", 210f);
            curtainMaterial = BattleFx.Curtain();
            curtain = new GameObject("Curtain");
            curtain.transform.SetParent(transform, false);
            var mesh = Instantiate(BattleFx.Quad);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 10000f); // never culled
            curtain.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = curtain.AddComponent<MeshRenderer>();
            r.sharedMaterial = curtainMaterial;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            curtain.SetActive(false);
            Shader.SetGlobalVector(CurtainId, Vector4.one);
        }

        private Volume MakeVolume(string profileName, float priority)
        {
            var profile = Resources.Load<VolumeProfile>("BattleFx/" + profileName);
            if (profile == null) Debug.LogWarning($"[Battle] Resources/BattleFx/{profileName}.asset is missing: run Atlas > Battle > Create Attack Look Profiles.");
            var go = new GameObject(profileName) { layer = 0 }; // the cameras read volumes on Default
            go.transform.SetParent(transform, false);
            var volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = priority;
            volume.weight = 0f;
            volume.sharedProfile = profile;
            return volume;
        }

        /// <summary>The world fades to <paramref name="light"/> of its brightness (1 = as it is) over about <paramref name="seconds"/>.</summary>
        public void Darken(float light, float seconds, Camera view)
        {
            if (mood.weight <= 0.001f)
            {
                // Nothing of ours is blended in yet, so the stack says what the level does to the picture, once it is
                // worked out for the fight's camera (whichever camera drew last may stand elsewhere).
                if (view != null && view.TryGetComponent(out UniversalAdditionalCameraData data))
                    VolumeManager.instance.Update(data.volumeTrigger != null ? data.volumeTrigger : view.transform, data.volumeLayerMask);
                var grade = VolumeManager.instance.stack != null ? VolumeManager.instance.stack.GetComponent<ColorAdjustments>() : null;
                levelLight = grade != null ? grade.colorFilter.value.linear * Mathf.Pow(2f, grade.postExposure.value) : Color.white;
                dark = 1f;
            }
            darkTarget = light;
            moodTarget = 1f;
            moodSpeed = 1f / Mathf.Max(seconds, 0.01f);
        }

        /// <summary>Back to the level's own light.</summary>
        public void Release(float seconds)
        {
            moodTarget = 0f;
            moodSpeed = 1f / Mathf.Max(seconds, 0.01f);
        }

        /// <summary>One soft pulse of the picture. Never a strobe: a weaker pulse does not restart a stronger one.</summary>
        public void Pulse(float strength) => impact.weight = Mathf.Max(impact.weight, Mathf.Clamp01(strength));

        /// <summary>Holds time for a few frames so the blow weighs. Time always comes back, even if the fight is torn down.</summary>
        public void HitStop(float seconds)
        {
            if (Time.timeScale <= 0f) return; // paused
            if (hold != null) StopCoroutine(hold);
            hold = StartCoroutine(Hold(seconds));
        }

        private IEnumerator Hold(float seconds)
        {
            Time.timeScale = 0.05f;
            yield return new WaitForSecondsRealtime(seconds);
            Time.timeScale = 1f;
            hold = null;
        }

        public void Clear()
        {
            Release(0.5f);
            ReleaseTime();
        }

        private void ReleaseTime()
        {
            if (hold == null) return;
            StopCoroutine(hold);
            hold = null;
            Time.timeScale = 1f;
        }

        private void OnDisable()
        {
            ReleaseTime();
            mood.weight = impact.weight = moodTarget = 0f;
            curtain.SetActive(false);
            Shader.SetGlobalVector(CurtainId, Vector4.one);
        }

        private void OnDestroy()
        {
            Destroy(curtainMaterial);
            if (curtain != null) Destroy(curtain.GetComponent<MeshFilter>().sharedMesh);
        }

        private void Update()
        {
            impact.weight = Mathf.MoveTowards(impact.weight, 0f, Time.unscaledDeltaTime * 2.8f);
            float w = mood.weight = Mathf.MoveTowards(mood.weight, moodTarget, moodSpeed * Time.deltaTime);
            dark = Mathf.MoveTowards(dark, darkTarget, moodSpeed * Time.deltaTime);
            bool on = w > 0.001f;
            if (curtain.activeSelf != on) curtain.SetActive(on);
            if (!on)
            {
                Shader.SetGlobalVector(CurtainId, Vector4.one);
                return;
            }
            // The volume has already taken w of the level's grading away; the curtain puts exactly that much back.
            // A level that is already dark is not taken further than the fighters can be read.
            float level = levelLight.grayscale, floor = Mathf.Min(level, 0.36f);
            float more = Mathf.Max(dark, floor / Mathf.Max(level, 0.01f));
            Color c = new Color(Share(levelLight.r, w), Share(levelLight.g, w), Share(levelLight.b, w)) * Mathf.Lerp(1f, more, w);
            Shader.SetGlobalVector(CurtainId, new Vector4(c.r, c.g, c.b, 1f));
        }

        private static float Share(float level, float w) => Mathf.Pow(Mathf.Max(level, 0.01f), w);
    }
}
