using System;
using System.Collections;
using System.Collections.Generic;
using Atlas.Core;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Atlas.Battle
{
    /// <summary>Where the duel happens: what an attack needs to aim, frame the shot and hit.</summary>
    public sealed class DuelStage
    {
        /// <summary>forward points from the player to the boss; right is the player's right.</summary>
        public Vector3 bossHome, duelSpot, forward, right;
        public float distance;
        public BossPuppet boss;
        public BattleCamera cam;
        public Color aura;
        public Func<Vector3, Vector3> ground;

        public Vector3 Chest => duelSpot + Vector3.up * 1.3f;
        public Vector3 BossFront => ground(bossHome - forward * 1.5f);
        public Vector3 At(Vector3 origin, float along, float side, float up) => origin + forward * along + right * side + Vector3.up * up;
        /// <summary>From the boss's front (0) to the player's feet (1).</summary>
        public Vector3 Path(float t) => Vector3.LerpUnclamped(BossFront, duelSpot, t);
    }

    /// <summary>
    /// The boss attacks as small choreographies: the boss gathers power while the move is announced
    /// (<see cref="BeginCharge"/>), then <see cref="Perform"/> releases it, makes it travel, lands it and lets it die out.
    /// <c>hit</c> is called exactly when the blow reaches the player: the number, the recoil and the shield belong there.
    /// The boss keeps the timing of its own Attack and Cast (release at 0.55 s), so an animated model fits without changes.
    /// </summary>
    public sealed class BossSpectacle
    {
        private readonly BattleVfx vfx;
        private DuelStage s;
        private bool charging, casting;

        public BossSpectacle(BattleVfx vfx) => this.vfx = vfx;

        private static Color Hdr(Color c, float intensity) => BattleVfx.Hdr(c, intensity);
        private static Color White(Color c, float k) => Color.Lerp(c, Color.white, k);
        private static float EaseOut(float t) => 1f - (1f - t) * (1f - t) * (1f - t);
        private static float Smooth(float a, float b, float x) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((x - a) / (b - a)));

        private static Color Tone(BossMoveVisual visual, Color aura)
        {
            switch (visual)
            {
                case BossMoveVisual.Wall: return new Color(1f, 0.66f, 0.26f);
                case BossMoveVisual.Lament: return new Color(0.3f, 0.46f, 1f);
                case BossMoveVisual.Flood: return new Color(0.22f, 0.72f, 1f);
                case BossMoveVisual.Storm: return new Color(0.55f, 0.74f, 1f);
                case BossMoveVisual.Gale: return new Color(0.72f, 0.9f, 0.86f);
                case BossMoveVisual.Serpent: return new Color(1f, 0.1f, 0.12f);
                case BossMoveVisual.Bolt: return new Color(0.5f, 0.68f, 1f);
                case BossMoveVisual.Thunder: return new Color(0.48f, 0.56f, 1f);
                case BossMoveVisual.Judgement: return new Color(1f, 0.72f, 0.24f);
                case BossMoveVisual.Night: return new Color(0.62f, 0.34f, 1f);
                case BossMoveVisual.ClearThunder: return new Color(0.74f, 0.48f, 1f);
                default: return aura;
            }
        }

        /// <summary>How much of its light the world keeps: night and storms take it, a blow barely touches it.</summary>
        private static float Light(BossMoveVisual visual)
        {
            switch (visual)
            {
                case BossMoveVisual.Strike: return 0.75f;
                case BossMoveVisual.Wall:
                case BossMoveVisual.Gale: return 0.7f;
                case BossMoveVisual.Flood: return 0.65f;
                case BossMoveVisual.Night: return 0.9f; // the dome is the darkness
                default: return 0.5f;
            }
        }

        // ---------- charge ----------

        /// <summary>Low shot of the boss while power runs to it from the ground and the air. Goes on until <see cref="Perform"/>.</summary>
        public void BeginCharge(BossMoveVisual visual, DuelStage stage)
        {
            s = stage;
            vfx.Cam = s.cam;
            charging = true;
            vfx.Screen.Darken(Light(visual), 0.7f, s.cam.Camera);
            s.cam.Move(s.At(s.bossHome, -5.6f, 2.1f, 0.95f), s.boss.Chest + Vector3.up * 0.25f, 0.75f, 46f);
            vfx.StartCoroutine(Charge(Tone(visual, s.aura)));
        }

        private IEnumerator Charge(Color color)
        {
            float h = s.boss.Height;
            vfx.GroundMark(BattleFx.Mark.Shock, s.bossHome, h * 0.9f, color, 1.6f, 0.3f, 0.5f, 0f, 0.15f);
            vfx.DustRing(s.bossHome, vfx.Dust, 12, 3f, 1f, 0.8f);
            float next = 0f, ring = 0.55f;
            for (float t = 0f; charging; t += Time.deltaTime)
            {
                float k = Mathf.Clamp01(t / 0.8f);
                s.boss.SetCharge(color, k * (0.75f + 0.25f * Mathf.Sin(t * 14f)));
                for (; next < t; next += 0.018f)
                {
                    // In from a ring around the boss, curving up into the chest.
                    Vector3 core = s.boss.Chest, dir = Random.onUnitSphere;
                    dir.y = Mathf.Abs(dir.y) * 0.5f;
                    Vector3 from = core + dir.normalized * h * Random.Range(0.8f, 1.25f);
                    float life = Random.Range(0.28f, 0.5f);
                    vfx.Streak(from, (core - from) / life + Vector3.up * 4.4f * life, Hdr(White(color, 0.3f), 3.2f * k + 0.5f), 0.07f, life);
                }
                if (t > ring)
                {
                    ring += 0.5f;
                    vfx.GroundMark(BattleFx.Mark.Shock, s.bossHome, h * 0.8f, color, 1.4f, 0.2f, 0.45f, 0f, 0.12f);
                    vfx.FlareAt(s.boss.Chest, Hdr(color, 1.6f), h * 0.9f, 0.4f);
                }
                yield return null;
            }
            s.boss.SetCharge(color, 0f);
        }

        // ---------- release ----------

        public IEnumerator Perform(BossMoveVisual visual, DuelStage stage, Action hit)
        {
            s = stage;
            vfx.Cam = s.cam;
            Color color = Tone(visual, s.aura);
            bool landed = false;
            void Land()
            {
                if (landed) return;
                landed = true;
                hit?.Invoke();
            }

            switch (visual)
            {
                case BossMoveVisual.Wall: yield return Wall(color, Land); break;
                case BossMoveVisual.Lament: yield return Lament(color, Land); break;
                case BossMoveVisual.Flood: yield return Flood(color, Land); break;
                case BossMoveVisual.Storm: yield return Storm(color, Land); break;
                case BossMoveVisual.Gale: yield return Gale(color, Land); break;
                case BossMoveVisual.Serpent: yield return Serpents(color, Land); break;
                case BossMoveVisual.Bolt: yield return Bolt(color, Land); break;
                case BossMoveVisual.Thunder: yield return Thunder(color, Land); break;
                case BossMoveVisual.Judgement: yield return Judgement(color, Land); break;
                case BossMoveVisual.Night: yield return Night(color, Land); break;
                case BossMoveVisual.ClearThunder: yield return ClearThunder(color, Land); break;
                default: yield return Strike(color, Land); break;
            }
            Land();
            charging = false;
            vfx.Screen.Release(0.9f);
            while (casting) yield return null;
        }

        /// <summary>Starts the boss's cast and returns at its release. The rest of the gesture plays on by itself.</summary>
        private IEnumerator Cast(float rise)
        {
            bool released = false;
            casting = true;
            vfx.StartCoroutine(CastRoutine(rise, () => released = true));
            while (!released) yield return null;
            charging = false;
            vfx.FlareAt(s.boss.Chest, Hdr(Color.white, 2f), s.boss.Height * 1.1f, 0.2f);
        }

        private IEnumerator CastRoutine(float rise, Action release)
        {
            yield return s.boss.Cast(rise, release);
            casting = false;
        }

        private static IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime) yield return null;
        }

        private static IEnumerator Animate(float seconds, Action<float> step)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                step(Mathf.Clamp01(t / seconds));
                yield return null;
            }
            step(1f);
        }

        // Shots. Side: both fighters, the attack crosses the screen. Shoulder: from behind the player, the attack comes at us.
        private void Side(float seconds, float back = 7.5f, float up = 2f, float look = 1.6f, float fov = 50f)
        {
            Vector3 mid = Vector3.Lerp(s.duelSpot, s.bossHome, 0.5f);
            s.cam.Move(s.At(mid, -0.7f, -back, up), mid + Vector3.up * look, seconds, fov);
        }

        private void Shoulder(float seconds, float back = 4.6f, float side = 2.1f, float up = 1.35f, float look = 2.1f, float fov = 54f) =>
            s.cam.Move(s.At(s.duelSpot, -back, side, up), s.At(s.duelSpot, 5f, -0.3f, look), seconds, fov);

        private Material Energy(Color color, float intensity, float cut = 0.3f, float opacity = 0f) =>
            BattleFx.Energy(BattleFx.Linear(White(color, 0.6f), intensity), BattleFx.Linear(color, intensity * 0.55f), cut, opacity);

        // ---------- everyone: the dash and the cutting wave ----------

        private IEnumerator Strike(Color color, Action hit)
        {
            Side(0.35f, 7.3f, 1.5f, 1.6f);
            vfx.GroundMark(BattleFx.Mark.Cracks, s.bossHome, 2.4f, color, 4f, 0.6f, 0.3f, 1.4f, 0.8f);
            bool swung = false;
            casting = true;
            vfx.StartCoroutine(LungeRoutine(() => swung = true));
            for (float next = 0f, t = 0f; !swung; t += Time.deltaTime)
            {
                if (t > 0.3f && t > next)
                {
                    next = t + 0.025f;
                    Vector3 feet = s.ground(s.boss.transform.position);
                    vfx.Smoke(feet, vfx.Dust, 2, 0.5f, s.forward * 2f, 1.5f, 0.8f);
                    vfx.Streak(feet + Vector3.up * Random.Range(0.4f, s.boss.Height) + s.right * Random.Range(-0.9f, 0.9f), s.forward * 9f, Hdr(color, 2.5f), 0.09f, 0.25f);
                }
                yield return null;
            }
            charging = false;

            // The swing lets go of a blade of air that runs the rest of the way.
            Vector3 start = s.boss.transform.position - s.forward * 0.8f;
            start.y = s.duelSpot.y;
            vfx.Slash(start + Vector3.up * s.boss.Height * 0.5f, s.cam.Camera, -35f, Hdr(White(color, 0.5f), 3f), s.boss.Height * 1.2f);
            vfx.ShockBubble(start + Vector3.up * 1.6f, 2.6f, 0.3f, color, 0.05f);
            s.cam.Shake(0.16f, 0.25f);
            s.cam.Punch(2f, 0.25f);
            var blade = Energy(color, 5f, 0.12f);
            blade.SetVector("_Tiling", new Vector4(1.5f, 0.6f, 3f, 0.8f));
            blade.SetVector("_Scroll", new Vector4(0.4f, -2.4f, -0.5f, -3f));
            blade.SetVector("_FadeV", new Vector4(0.75f, 0.03f, 0f, 0f));
            blade.SetFloat("_FadeU", 0.22f);
            blade.SetFloat("_Soft", 0.05f);
            Quaternion lean = Quaternion.LookRotation(-s.forward, Vector3.up) * Quaternion.Euler(0f, 0f, 62f);
            var wave = vfx.Fx("Cutting Wave", BattleFx.Arc, blade, start, lean, Vector3.one * 1.7f);
            int scars = 0;
            yield return Animate(0.22f, t =>
            {
                Vector3 p = Vector3.Lerp(start, s.duelSpot, t);
                wave.transform.position = p + Vector3.up * 1.35f;
                wave.transform.localScale = Vector3.one * Mathf.Lerp(1.5f, 2.3f, t);
                vfx.Sparks(p + Vector3.up * 0.15f, s.forward * 0.6f + Vector3.up * 0.6f, Hdr(color, 4f), 3, 6f);
                if (t * 4f > scars)
                {
                    scars++;
                    vfx.GroundMark(BattleFx.Mark.Cracks, s.ground(p), 1.1f, color, 6f, 0.7f, 0.1f, 1.2f, 0.7f);
                    vfx.Debris(s.ground(p), vfx.Stone, 4, 3.5f, 0.18f);
                }
            });
            vfx.Over(wave, 0.14f, t =>
            {
                wave.transform.position -= s.forward * 12f * Time.deltaTime;
                blade.SetFloat("_Alpha", 1f - t);
            });
            hit();
            vfx.Slash(s.Chest, s.cam.Camera, 28f, Hdr(White(color, 0.6f), 4f), 4.2f);
            vfx.Impact(s.Chest, s.duelSpot, -s.forward, color, 0.85f);
            yield return Wait(0.55f);
        }

        private IEnumerator LungeRoutine(Action swing)
        {
            yield return s.boss.Lunge(s.duelSpot, s.distance * 0.45f, swing);
            casting = false;
        }

        // ---------- Gilgamesh ----------

        /// <summary>The walls of Uruk break out of the ground, one stretch after another, and the last rises under the player.</summary>
        private IEnumerator Wall(Color color, Action hit)
        {
            Color brick = new Color(0.86f, 0.62f, 0.42f);
            Side(0.6f, 7.8f, 2.4f, 1.6f, 52f);
            yield return Cast(0.35f);
            s.cam.Shake(0.28f, 0.5f);
            vfx.GroundMark(BattleFx.Mark.Cracks, s.BossFront, 2.6f, color, 7f, 0.7f, 0.15f, 2.4f, 1f);
            vfx.DustRing(s.BossFront, vfx.Dust, 22, 6f);

            const int count = 6;
            for (int i = 0; i < count; i++)
            {
                float t = (i + 0.4f) / count;
                bool last = i == count - 1;
                Vector3 p = s.ground(last ? s.duelSpot + s.forward * 0.75f : s.Path(t) + s.right * (i % 2 == 0 ? 0.3f : -0.3f));
                Rampart(p, 6 + i / 2 + (last ? 1 : 0), 1.25f + 0.35f * t, brick, color, Random.Range(-14f, 14f), last ? 0.7f : 0.5f, last ? -16f : -8f);
                vfx.GroundMark(BattleFx.Mark.Cracks, p, 1.5f, color, 6f, 0.7f, 0.1f, 2f, 0.9f);
                if (!last)
                {
                    s.cam.Shake(0.1f + 0.03f * i, 0.18f);
                    yield return Wait(0.11f);
                }
            }
            yield return Wait(0.07f);
            hit();
            vfx.Impact(s.Chest, s.duelSpot, -s.forward + Vector3.up * 0.6f, color, 0.9f);
            vfx.Debris(s.duelSpot + s.forward, brick, 26, 6.5f, 0.34f);
            yield return Wait(0.3f);

            // He keeps one for himself: a golden rampart around him, the guard that weakens the next blow.
            for (int i = -2; i <= 2; i++)
            {
                float a = i * 0.42f;
                Vector3 dir = -s.forward * Mathf.Cos(a) + s.right * Mathf.Sin(a);
                Rampart(s.ground(s.bossHome + dir * 2.7f), 7, 1.35f, brick, White(color, 0.15f), a * -Mathf.Rad2Deg, 1.1f, 0f, 5f);
            }
            vfx.GroundMark(BattleFx.Mark.Shock, s.bossHome, 3.6f, color, 2.5f, 0.2f, 0.5f, 0f, 0.2f);
            vfx.Rise(s.bossHome, Hdr(color, 3f), 40, 2.4f);
            yield return Wait(0.75f);
        }

        private void Rampart(Vector3 ground, int rows, float scale, Color brick, Color color, float yaw, float stay, float tilt, float veins = 1f)
        {
            var mesh = BattleFx.Rampart(rows, Random.Range(0, 1000));
            var material = BattleFx.Spectre(brick, BattleFx.Linear(color, veins), Vector4.zero);
            Quaternion face = Quaternion.LookRotation(-s.forward, Vector3.up) * Quaternion.Euler(tilt, yaw, 0f);
            float height = rows * 0.24f * scale;
            var go = vfx.Fx("Rampart", mesh, material, ground, face, Vector3.one * scale);
            vfx.Smoke(ground, vfx.Dust, 5, 0.8f, Vector3.up * 2f, 1.5f, 1f);
            vfx.Debris(ground, brick, 7, 4.5f, 0.22f);
            vfx.Sparks(ground, Vector3.up, Hdr(color, 4f), 8, 5f);
            float total = 0.16f + stay + 0.45f;
            vfx.Over(go, total, k =>
            {
                float t = k * total;
                float up = t < 0.16f ? EaseOut(t / 0.16f) * 1.1f : Mathf.Lerp(1.1f, 1f, (t - 0.16f) * 12f);
                go.transform.position = ground + Vector3.up * height * (up - 1f);
                material.SetVector("_RimColor", BattleFx.Linear(color, 0.12f * veins + 2.4f * Mathf.Exp(-t * 6f)));
                material.SetFloat("_RimPower", 1.4f + 2.2f * Mathf.Clamp01(t * 3f));
                material.SetFloat("_Dissolve", Mathf.Clamp01((t - 0.16f - stay) / 0.45f));
            }, mesh);
            vfx.After(0.16f + stay, () =>
            {
                vfx.Smoke(ground + Vector3.up * height * 0.4f, vfx.Dust, 5, 0.7f, Vector3.up * 0.4f, 1.4f, 1f);
                vfx.Debris(ground + Vector3.up * height * 0.5f, brick, 6, 1.6f, 0.2f);
            });
        }

        /// <summary>Enkidu's shade stands up behind the king; the wail opens in domes and the grief flies to the player.</summary>
        private IEnumerator Lament(Color color, Action hit)
        {
            Shoulder(0.8f, 5f, 2.3f, 1.5f, 2.6f);
            var shade = Shade(color);
            vfx.GroundMark(BattleFx.Mark.Pool, s.bossHome, 5f, color, 1.2f, 0.75f, 0.8f, 1.6f, 0.9f);
            yield return Cast(0.5f);

            vfx.DarkGlow(White(color, 0.25f), 0.09f);
            vfx.Smoke(s.bossHome, new Color(0.2f, 0.22f, 0.36f, 0.85f), 16, 2.6f, -s.forward, 2.4f, 2f, true);
            for (int i = 0; i < 3; i++)
                vfx.After(i * 0.16f, () =>
                {
                    vfx.DomeWave(s.bossHome, 9.5f, 0.95f, color, 1.3f, 0.38f);
                    vfx.ShockBubble(s.boss.Head, 4.5f, 0.6f, color, 0.06f);
                    s.cam.Shake(0.12f, 0.3f);
                });
            vfx.GroundMark(BattleFx.Mark.Pool, s.duelSpot, 3f, color, 1.6f, 0.8f, 0.9f, 0.9f, 0.8f);

            const int count = 11;
            for (int i = 0; i < count; i++)
            {
                bool last = i == count - 1;
                vfx.StartCoroutine(Spirit(color, i, last, () =>
                {
                    if (last)
                    {
                        hit();
                        vfx.Impact(s.Chest, s.duelSpot, -s.forward, color, 0.75f, false);
                        vfx.DomeWave(s.duelSpot, 4f, 0.6f, color, 3.5f);
                        vfx.Smoke(s.duelSpot, new Color(0.22f, 0.25f, 0.42f, 0.85f), 12, 0.8f, Vector3.up, 1.9f, 1.5f, true);
                    }
                    else
                    {
                        vfx.Sparks(s.Chest, -s.forward, Hdr(color, 4f), 8, 4f, 0.07f);
                        vfx.FlareAt(s.Chest, Hdr(color, 2.5f), 1.5f, 0.2f);
                        s.cam.Shake(0.07f, 0.12f);
                    }
                }));
                yield return Wait(0.075f);
            }
            yield return Wait(1f);
            if (shade != null) yield return Wait(0.2f);
        }

        /// <summary>A light copy of the boss's own body, half again as tall, rising behind him.</summary>
        private GameObject Shade(Color color)
        {
            var root = new GameObject("Shade");
            root.transform.SetParent(vfx.transform, true);
            var material = BattleFx.Energy(BattleFx.Linear(White(color, 0.3f), 0.8f), BattleFx.Linear(color, 0.75f), 0.2f);
            material.SetVector("_Tiling", new Vector4(1.2f, 0.8f, 2f, 1.4f));
            material.SetVector("_Scroll", new Vector4(0.03f, -0.25f, -0.04f, -0.4f));
            material.SetVector("_FadeV", Vector4.zero);
            material.SetFloat("_Rim", 0.9f);
            material.SetFloat("_RimPower", 1.5f);
            material.SetFloat("_Alpha", 0f);
            var baked = new List<Mesh>();
            void Copy(Transform from, Mesh mesh, Vector3 scale)
            {
                var copy = new GameObject("Body");
                copy.transform.SetPositionAndRotation(from.position, from.rotation);
                copy.transform.localScale = scale;
                copy.transform.SetParent(root.transform, true);
                copy.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = copy.AddComponent<MeshRenderer>();
                var shared = new Material[mesh.subMeshCount];
                for (int i = 0; i < shared.Length; i++) shared[i] = material;
                r.sharedMaterials = shared;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            foreach (var filter in s.boss.GetComponentsInChildren<MeshFilter>())
                if (filter.sharedMesh != null) Copy(filter.transform, filter.sharedMesh, filter.transform.lossyScale);
            foreach (var skin in s.boss.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                // An animated body: freeze the pose he has right now, scale and all.
                var mesh = new Mesh { name = "Shade" };
                skin.BakeMesh(mesh, true);
                baked.Add(mesh);
                Copy(skin.transform, mesh, Vector3.one);
            }
            Vector3 pivot = s.bossHome;
            foreach (Transform t in root.transform) t.position -= pivot;
            root.transform.localScale = Vector3.one * 1.5f;
            vfx.Over(root, 3.4f, k =>
            {
                float t = k * 3.4f;
                root.transform.position = pivot + s.forward * 1.9f + s.right * 0.9f + Vector3.up * Mathf.Lerp(-2.5f, 0.15f, Smooth(0f, 1.1f, t));
                material.SetFloat("_Alpha", Smooth(0f, 0.7f, t) * (1f - Smooth(2.3f, 3.3f, t)));
                if (k < 1f) return;
                UnityEngine.Object.Destroy(material);
                foreach (var mesh in baked) UnityEngine.Object.Destroy(mesh);
            });
            return root;
        }

        private IEnumerator Spirit(Color color, int index, bool last, Action arrive)
        {
            var go = new GameObject("Spirit");
            go.transform.SetParent(vfx.transform, true);
            var trail = go.AddComponent<TrailRenderer>();
            var material = BattleFx.Glow(BattleFx.Beam);
            trail.sharedMaterial = material;
            trail.time = 0.45f;
            trail.minVertexDistance = 0.08f;
            trail.widthCurve = new AnimationCurve(new Keyframe(0f, 0.15f), new Keyframe(0.15f, last ? 0.75f : 0.42f), new Keyframe(1f, 0f));
            trail.startColor = BattleFx.Pack(Hdr(White(color, 0.35f), 2.8f));
            trail.endColor = BattleFx.Pack(Hdr(color, 0.8f));
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            float side = (index % 2 == 0 ? 1f : -1f) * Random.Range(1.6f, 4.2f);
            Vector3 from = s.boss.Head + s.forward * 1.2f + Vector3.up * Random.Range(-0.5f, 1.5f);
            Vector3 a = from + s.right * side + Vector3.up * Random.Range(1.5f, 3.5f);
            Vector3 b = s.Chest + s.forward * 2.5f + s.right * -side * 0.8f + Vector3.up * Random.Range(0.8f, 2.8f);
            float phase = Random.value * 6f;
            go.transform.position = from;
            trail.Clear();
            yield return Animate(last ? 0.95f : Random.Range(0.75f, 0.95f), t =>
            {
                float e = t * t * (1.6f - 0.6f * t), i = 1f - e;
                Vector3 p = i * i * i * from + 3f * i * i * e * a + 3f * i * e * e * b + e * e * e * s.Chest;
                float curl = 0.4f * Mathf.Sin(t * Mathf.PI);
                go.transform.position = p + (s.right * Mathf.Cos(t * 15f + phase) + Vector3.up * Mathf.Sin(t * 15f + phase)) * curl;
                vfx.FlareAt(go.transform.position, Hdr(White(color, 0.5f), 1.3f), last ? 0.9f : 0.5f, 0.07f);
                if (Random.value < 0.4f) vfx.Streak(go.transform.position, Vector3.up * 0.4f, Hdr(color, 1.8f), 0.05f, 0.6f);
            });
            arrive();
            trail.emitting = false;
            UnityEngine.Object.Destroy(go, 0.5f);
            UnityEngine.Object.Destroy(material, 0.5f);
        }

        /// <summary>The water gathers around the king, stands up as a wall and breaks over the player.</summary>
        private IEnumerator Flood(Color color, Action hit)
        {
            Color water = new Color(0.45f, 0.85f, 1f), mist = new Color(0.85f, 0.95f, 1f, 0.6f);
            Shoulder(0.8f, 5.4f, 2.6f, 1.9f, 1.9f, 56f);
            vfx.GroundMark(BattleFx.Mark.Ripples, s.bossHome, 5f, color, 0.9f, 0.6f, 0.9f, 1.6f, 0.9f);
            vfx.StartCoroutine(Animate(0.6f, t =>
            {
                // Drops climb in a spiral around him.
                for (int i = 0; i < 5; i++)
                {
                    float a = t * 9f + i * Mathf.PI * 0.4f, r = 2.6f - t * 1.1f;
                    Vector3 out_ = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    vfx.Drops(s.bossHome + out_ * r + Vector3.up * 0.2f, Vector3.up * (4f + t * 4.5f) + Vector3.Cross(Vector3.up, out_) * 3f, 0.5f, 2, water);
                }
            }));
            yield return Cast(0.45f);

            var mesh = BattleFx.WaveWall();
            var material = BattleFx.Wave(new Color(0.05f, 0.24f, 0.38f), new Color(0.22f, 0.72f, 0.85f));
            Vector3 start = s.BossFront + s.forward * 0.8f, travel = s.duelSpot - start;
            Quaternion face = Quaternion.LookRotation(-s.forward, Vector3.up);
            var wave = vfx.Fx("Flood", mesh, material, start, face, Vector3.one);
            float marks = 0f;
            void Roll(float along, float height, float depth)
            {
                Vector3 p = start + travel * along;
                wave.transform.position = p - Vector3.up * 0.08f;
                wave.transform.localScale = new Vector3(8.5f, height, depth);
                Vector3 crest = p + Vector3.up * height * 0.9f - s.forward * 0.2f * depth;
                for (int i = 0; i < 4; i++)
                {
                    float x = Random.Range(-0.46f, 0.46f);
                    Vector3 at = crest + s.right * x * 8.5f - Vector3.up * height * 1.3f * x * x + s.forward * depth * x * x * 1.1f;
                    vfx.Drops(at, -s.forward * 5f + Vector3.up * 2.4f, 1.3f, 2, water);
                    if (i < 2) vfx.Smoke(at, mist, 1, 0.2f, -s.forward * 2.5f, 1f, 0.55f);
                }
                vfx.Smoke(s.ground(p - s.forward * depth * 0.3f + s.right * Random.Range(-3.2f, 3.2f)), mist, 1, 0.4f, -s.forward * 3f, 1.2f, 0.5f);
                if (along > marks)
                {
                    marks += 0.24f;
                    vfx.GroundMark(BattleFx.Mark.Ripples, s.ground(p), 3.4f, color, 0.5f, 0.55f, 0.3f, 1f, 0.9f);
                }
            }

            s.cam.Shake(0.12f, 1f);
            yield return Animate(0.95f, t => Roll(t * t * 0.5f + t * 0.5f, Mathf.Lerp(0.4f, 3.5f, Smooth(0f, 0.55f, t)), Mathf.Lerp(1.4f, 2.9f, t)));
            hit();
            vfx.Impact(s.Chest, s.duelSpot, -s.forward + Vector3.up * 0.5f, water, 0.85f, false);
            vfx.Drops(s.Chest, Vector3.up * 8.5f, 4f, 130, water, 0.17f);
            vfx.Drops(s.duelSpot, -s.forward * 7f + Vector3.up * 3f, 4.5f, 80, water);
            vfx.Smoke(s.duelSpot, mist, 26, 1.8f, -s.forward * 2.5f + Vector3.up * 2.5f, 2.3f, 1.2f);
            vfx.DustRing(s.duelSpot, mist, 24, 8f, 1.3f, 0.8f);
            vfx.GroundMark(BattleFx.Mark.Ripples, s.duelSpot, 5.5f, White(color, 0.4f), 1.4f, 0.5f, 0.6f, 0.9f, 1f);
            yield return Animate(0.45f, t =>
            {
                wave.transform.position = s.duelSpot - s.forward * 3.4f * EaseOut(t);
                wave.transform.localScale = new Vector3(8.5f + t, Mathf.Lerp(3.5f, 0.35f, t * t), Mathf.Lerp(2.9f, 4.4f, t));
                material.SetFloat("_Dissolve", t * t);
            });
            vfx.Over(wave, 0.01f, _ => { }, mesh);
            yield return Wait(0.5f);
        }

        // ---------- Susanoo ----------

        /// <summary>A lid of cloud closes over the arena, rain falls, bolts search the ground and the last one finds the player.</summary>
        private IEnumerator Storm(Color color, Action hit)
        {
            Vector3 mid = Vector3.Lerp(s.duelSpot, s.bossHome, 0.3f), sky = mid + Vector3.up * 8.5f;
            s.cam.Move(s.At(s.duelSpot, -6.4f, 2.6f, 1f), s.At(s.duelSpot, 3.2f, -0.3f, 3.2f), 0.8f, 62f);
            vfx.DarkGlow(color, 0.12f);
            for (int i = 0; i < 46; i++)
            {
                Vector2 disc = Random.insideUnitCircle * 9f;
                vfx.Smoke(sky + new Vector3(disc.x, Random.Range(-0.6f, 0.9f), disc.y), new Color(0.2f, 0.23f, 0.3f, 1f), 1, 0.4f,
                    new Vector3(-disc.y, 0f, disc.x) * 0.16f, 5.2f, 3.6f, true);
            }
            bool raining = true;
            vfx.StartCoroutine(Rain(mid, () => raining));
            yield return Cast(0.6f);

            Vector3[] spots =
            {
                s.At(s.duelSpot, 3.6f, 2.2f, 0f), s.At(s.duelSpot, 1.6f, -2.6f, 0f), s.At(s.duelSpot, 2.6f, -0.6f, 0f), s.At(s.duelSpot, 0.4f, 2.4f, 0f),
            };
            foreach (var spot in spots)
            {
                Vector3 g = s.ground(spot);
                vfx.GroundMark(BattleFx.Mark.Shock, g, 1.1f, color, 2.4f, 0.2f, 0.16f, 0f, 0.1f);
                yield return Wait(0.13f);
                SkyBolt(g, sky, color, 0.085f, 0.28f, 4);
                vfx.Sparks(g, Vector3.up, Hdr(color, 5f), 16, 6f);
                vfx.GroundMark(BattleFx.Mark.Cracks, g, 1.4f, color, 8f, 0.8f, 0.08f, 1.6f, 0.9f);
                vfx.Smoke(g, vfx.Dust, 3, 0.4f, Vector3.up * 1.5f, 1.1f, 0.9f);
                vfx.FlashLight(g + Vector3.up, color, 10f, 9f, 0.2f);
                s.cam.Shake(0.13f, 0.18f);
            }

            // A held breath: the ring closes on the player, the cloud lights up, then the big one.
            var closing = BattleFx.GroundMark(BattleFx.Mark.Shock, BattleFx.Linear(color, 3f), 0.3f);
            var ring = vfx.Fx("Closing Ring", BattleFx.Cube, closing, s.duelSpot, Quaternion.identity, new Vector3(6f, 1.6f, 6f));
            vfx.Over(ring, 0.36f, t => closing.SetFloat("_Grow", 1f - 0.85f * t));
            vfx.DarkGlow(color, 1.3f);
            vfx.FlareAt(sky, Hdr(color, 1.4f), 8f, 0.35f);
            yield return Wait(0.36f);
            hit();
            for (int i = 0; i < 3; i++) SkyBolt(s.duelSpot, sky + Random.insideUnitSphere * 1.5f, color, 0.2f - 0.04f * i, 0.5f, 6);
            vfx.Impact(s.Chest, s.duelSpot, Vector3.up, color, 1.1f);
            vfx.Crackle(s.duelSpot, 2.6f, color, 0.9f);
            yield return Wait(0.2f);
            vfx.DarkGlow(color, 0.12f);
            yield return Wait(0.6f);
            raining = false;
        }

        private void SkyBolt(Vector3 ground, Vector3 sky, Color color, float width, float seconds, int branches)
        {
            Vector3 top = new Vector3(Mathf.Lerp(sky.x, ground.x, 0.6f), sky.y, Mathf.Lerp(sky.z, ground.z, 0.6f));
            vfx.Lightning(top, ground, color, width, seconds, branches);
            vfx.FlareAt(ground + Vector3.up * 0.2f, Hdr(color, 3f), 2.4f, 0.16f);
        }

        private IEnumerator Rain(Vector3 around, Func<bool> falling)
        {
            while (falling())
            {
                for (int i = 0; i < 7; i++)
                {
                    Vector2 disc = Random.insideUnitCircle * 9f;
                    vfx.Streak(around + new Vector3(disc.x, 7.6f, disc.y), Vector3.down * 17f + s.right * 2.5f, new Color(0.35f, 0.45f, 0.6f), 0.03f, 0.42f);
                }
                yield return null;
            }
        }

        /// <summary>The wind that threw him out of heaven: a twister is born at his feet, walks to the player and bursts.</summary>
        private IEnumerator Gale(Color color, Action hit)
        {
            Side(0.7f, 8f, 1.5f, 2.3f, 56f);
            bool blowing = true;
            vfx.StartCoroutine(WindLines(color, () => blowing));
            yield return Cast(0.5f);

            var root = new GameObject("Twister");
            root.transform.SetParent(vfx.transform, true);
            var layers = new List<(Transform t, Material m, Mesh mesh, float spin, float alpha)>();
            (float bottom, float top, float power, float height, float spin, float alpha, float opacity)[] shapes =
            {
                (0.22f, 1.15f, 1.5f, 5.4f, 420f, 1f, 0.95f), (0.36f, 1.6f, 1.7f, 5f, 310f, 0.85f, 0.8f), (0.62f, 2.3f, 1.9f, 4.4f, 220f, 0.6f, 0.6f),
            };
            foreach (var shape in shapes)
            {
                var m = BattleFx.Energy(BattleFx.Linear(White(color, 0.5f), 0.62f), BattleFx.Linear(color, 0.26f), 0.42f, shape.opacity);
                m.SetVector("_Tiling", new Vector4(1f, 1.5f, 2f, 3.4f));
                m.SetVector("_Scroll", new Vector4(0.4f, -0.55f, 0.7f, -0.9f));
                m.SetFloat("_Shear", shape.spin > 0f ? 1.3f : 0.9f);
                m.SetVector("_FadeV", new Vector4(0.06f, 0.35f, 0f, 0f));
                m.SetFloat("_Displace", 0.4f);
                var mesh = BattleFx.Funnel(shape.bottom, shape.top, shape.power);
                var go = vfx.Fx("Wind", mesh, m, Vector3.zero, Quaternion.identity, new Vector3(1f, shape.height, 1f));
                go.transform.SetParent(root.transform, false);
                go.transform.localPosition = Vector3.zero;
                layers.Add((go.transform, m, mesh, shape.spin, shape.alpha));
            }
            float age = 0f;
            void Spin(Vector3 feet, float size, float alpha)
            {
                age += Time.deltaTime;
                root.transform.position = feet;
                root.transform.localScale = Vector3.one * size;
                root.transform.rotation = Quaternion.Euler(Mathf.Sin(age * 5f) * 5f, 0f, Mathf.Cos(age * 4.2f) * 5f);
                foreach (var l in layers)
                {
                    l.t.localRotation = Quaternion.Euler(0f, age * l.spin, 0f);
                    l.m.SetFloat("_Alpha", l.alpha * alpha);
                }
                for (int i = 0; i < 4; i++)
                {
                    float a = Random.value * Mathf.PI * 2f, h = Random.value;
                    Vector3 out_ = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)), around = Vector3.Cross(Vector3.up, out_);
                    float r = (0.5f + h * 1.6f) * size;
                    Vector3 at = feet + out_ * r + Vector3.up * h * 4.5f * size;
                    if (i < 2) vfx.LeafAt(at, around * 8f + Vector3.up * 2.5f - out_ * 3f, Random.value < 0.5f ? new Color(0.36f, 0.5f, 0.24f) : new Color(0.72f, 0.5f, 0.28f), Random.Range(0.16f, 0.32f), 0.6f);
                    else vfx.Streak(at, around * 11f + Vector3.up * 1.5f, Hdr(color, 1.2f), 0.06f, 0.22f);
                }
                vfx.Smoke(feet, vfx.Dust, 1, 0.8f * size, Vector3.up, 1.5f, 0.7f);
            }

            float scar = 0f;
            yield return Animate(1.15f, t =>
            {
                float along = t * t * (3f - 2f * t);
                Vector3 p = s.ground(s.Path(along) + s.right * Mathf.Sin(t * Mathf.PI * 2f) * 1.7f);
                Spin(p, Mathf.Lerp(0.3f, 1.15f, EaseOut(t)), Smooth(0f, 0.2f, t));
                if (t > scar)
                {
                    scar += 0.2f;
                    vfx.GroundMark(BattleFx.Mark.Pool, p, 1.7f, color, 0.35f, 0.4f, 0.2f, 0.7f, 0.6f);
                    s.cam.Shake(0.1f, 0.35f);
                }
            });
            hit();
            vfx.Impact(s.Chest, s.duelSpot, Vector3.up * 0.8f, color, 0.7f);
            yield return Animate(0.32f, t => Spin(s.duelSpot, Mathf.Lerp(1.15f, 1.35f, t), 1f));
            vfx.ShockBubble(s.Chest, 6f, 0.5f, color, 0.08f);
            vfx.DomeWave(s.duelSpot, 6f, 0.55f, color, 1.3f, 0.4f);
            vfx.DustRing(s.duelSpot, vfx.Dust, 30, 9f);
            yield return Animate(0.35f, t => Spin(s.duelSpot, Mathf.Lerp(1.35f, 2.5f, EaseOut(t)), 1f - t));
            blowing = false;
            foreach (var l in layers)
            {
                UnityEngine.Object.Destroy(l.m);
                UnityEngine.Object.Destroy(l.mesh);
            }
            UnityEngine.Object.Destroy(root);
            yield return Wait(0.35f);
        }

        private IEnumerator WindLines(Color color, Func<bool> blowing)
        {
            Vector3 mid = Vector3.Lerp(s.duelSpot, s.bossHome, 0.5f);
            while (blowing())
            {
                Vector3 at = mid + s.forward * Random.Range(1f, 7f) + s.right * Random.Range(-4.5f, 4.5f) + Vector3.up * Random.Range(0.3f, 4.5f);
                Vector3 wind = -s.forward * Random.Range(14f, 20f);
                vfx.Streak(at, wind, Hdr(White(color, 0.4f), 0.7f), 0.05f, 0.35f);
                if (Random.value < 0.35f) vfx.LeafAt(at, wind * 0.6f, new Color(0.4f, 0.5f, 0.26f), Random.Range(0.12f, 0.26f), 0.9f);
                yield return null;
            }
        }

        /// <summary>Yamata no Orochi: eight necks climb out of a dark pool behind him, sway, and bite one after another.</summary>
        private IEnumerator Serpents(Color color, Action hit)
        {
            Shoulder(0.9f, 3.4f, 2f, 1f, 2.7f, 58f);
            Vector3 nest = s.ground(s.bossHome + s.forward * 1.4f);
            vfx.DarkGlow(color, 0.25f);
            vfx.GroundMark(BattleFx.Mark.Pool, nest, 6f, color, 1.6f, 0.9f, 0.7f, 2.4f, 0.8f);
            vfx.Smoke(nest, new Color(0.13f, 0.03f, 0.05f, 0.95f), 26, 3.6f, Vector3.up * 0.5f, 2.6f, 2.6f, true);

            var heads = new List<SerpentNeck>();
            for (int i = 0; i < 8; i++)
            {
                float a = (i - 3.5f) / 3.5f;
                var neck = new GameObject("Orochi " + (i + 1)).AddComponent<SerpentNeck>();
                neck.transform.SetParent(vfx.transform, true);
                neck.Build(s, nest, a, color, i);
                heads.Add(neck);
            }
            vfx.StartCoroutine(Animate(0.85f, t => { foreach (var h in heads) if (h != null) h.Rise = t; }));
            yield return Cast(0.5f);
            s.cam.Shake(0.2f, 0.5f);
            vfx.DustRing(nest, vfx.Dust, 18, 5f);
            yield return Wait(0.5f);

            int[] order = { 1, 6, 3, 0, 5, 7, 2, 4 };
            for (int i = 0; i < order.Length; i++)
            {
                bool last = i == order.Length - 1;
                var head = heads[order[i]];
                vfx.StartCoroutine(head.Bite(() =>
                {
                    Vector3 at = head.HeadPosition;
                    if (last)
                    {
                        hit();
                        vfx.Impact(s.Chest, s.duelSpot, -s.forward, color, 1f);
                        return;
                    }
                    vfx.Sparks(at, -s.forward, Hdr(color, 5f), 14, 6f);
                    vfx.FlareAt(at, Hdr(color, 3f), 1.8f, 0.14f);
                    vfx.Debris(s.ground(at), vfx.Stone, 4, 3.5f, 0.16f);
                    s.cam.Shake(0.12f, 0.15f);
                }));
                yield return Wait(last ? 0.3f : 0.1f);
            }
            yield return Wait(0.35f);
            yield return Animate(0.6f, t => { foreach (var h in heads) if (h != null) h.Dissolve = t; });
            foreach (var h in heads)
            {
                vfx.Sparks(h.HeadPosition, Vector3.up, Hdr(color, 3f), 6, 3f);
                UnityEngine.Object.Destroy(h.gameObject);
            }
            yield return Wait(0.2f);
        }

        // ---------- Zeus ----------

        /// <summary>The thunderbolt takes shape over his hand, he throws it at the player's feet, and the sky answers it.</summary>
        private IEnumerator Bolt(Color color, Action hit)
        {
            Side(0.7f, 7.8f, 1.5f, 2.5f, 56f);
            var material = Energy(color, 1.7f, -0.4f);
            material.SetVector("_FadeV", Vector4.zero);
            material.SetFloat("_Soft", 0.02f);
            var spear = vfx.Fx("Keraunos", BattleFx.Spear, material, s.boss.Head, Quaternion.identity, Vector3.zero);
            Vector3 Hand() => s.boss.Head + Vector3.up * 0.75f - s.right * 1.1f;
            bool held = true;
            vfx.StartCoroutine(HoldSpear(spear.transform, Hand, color, () => held));
            yield return Cast(0.5f);

            held = false;
            Vector3 from = Hand(), to = s.ground(s.duelSpot + s.forward * 0.7f);
            s.cam.Shake(0.15f, 0.2f);
            vfx.ShockBubble(from, 2.2f, 0.3f, color, 0.05f);
            spear.transform.rotation = Quaternion.LookRotation(to - from);
            yield return Animate(0.15f, t =>
            {
                spear.transform.position = Vector3.Lerp(from, to + Vector3.up * 0.8f, t);
                vfx.Sparks(spear.transform.position, (from - to).normalized, Hdr(color, 5f), 4, 5f);
            });
            vfx.Lightning(from, to, color, 0.06f, 0.3f, 3, 0.05f);
            vfx.GroundMark(BattleFx.Mark.Cracks, to, 1.8f, color, 9f, 0.8f, 0.08f, 2f, 0.8f);
            vfx.Sparks(to, Vector3.up, Hdr(color, 5f), 26, 7f);
            vfx.Debris(to, vfx.Stone, 8, 4f, 0.2f);
            vfx.FlashLight(to + Vector3.up, color, 12f, 9f, 0.3f);
            s.cam.Shake(0.2f, 0.25f);

            // It stands there calling. Then the column.
            Shoulder(0.4f, 5.6f, 2.6f, 1f, 3f, 62f);
            vfx.Crackle(to, 1.6f, color, 0.42f, 1.4f);
            yield return Animate(0.42f, t =>
            {
                spear.transform.localScale = Vector3.one * (1.6f + 0.2f * Random.value);
                vfx.FlareAt(to + Vector3.up * 1f, Hdr(color, 1f + t), 2f + 1.5f * t, 0.06f);
            });
            hit();
            Vector3 sky = s.duelSpot + Vector3.up * 13f;
            for (int i = 0; i < 4; i++) vfx.Lightning(sky + Random.insideUnitSphere * 1.6f, s.duelSpot, color, 0.26f - 0.045f * i, 0.55f, 5, 0.07f);
            Pillar(s.duelSpot, 0.75f, 13f, color, 2.4f, 0.35f);
            vfx.Impact(s.Chest, s.duelSpot, Vector3.up, color, 1.2f);
            vfx.Crackle(s.duelSpot, 3f, color, 1f);
            vfx.Over(spear, 0.2f, t => spear.transform.localScale = Vector3.one * 1.7f * (1f - t));
            yield return Wait(0.8f);
        }

        private IEnumerator HoldSpear(Transform spear, Func<Vector3> hand, Color color, Func<bool> held)
        {
            for (float t = 0f, arc = 0f; held(); t += Time.deltaTime)
            {
                spear.position = hand();
                spear.rotation = Quaternion.LookRotation(s.Chest - spear.position) * Quaternion.Euler(0f, 0f, t * 90f);
                spear.localScale = Vector3.one * EaseOut(Mathf.Clamp01(t / 0.5f)) * (1.9f + 0.12f * Mathf.Sin(t * 40f));
                if (t > arc)
                {
                    arc = t + 0.05f;
                    vfx.Lightning(spear.position, spear.position + Random.onUnitSphere * 1.3f, color, 0.025f, 0.1f, 1, 0.2f);
                    vfx.FlareAt(spear.position, Hdr(color, 1.2f), 2.6f, 0.09f);
                }
                yield return null;
            }
        }

        /// <summary>A shaft of light standing on the ground, grooved like a column.</summary>
        private void Pillar(Vector3 ground, float radius, float height, Color color, float intensity, float seconds, float drop = 0f)
        {
            var material = BattleFx.Energy(BattleFx.Linear(White(color, 0.45f), intensity), BattleFx.Linear(color, intensity * 0.5f), 0.26f);
            material.SetFloat("_Rim", -1f); // brightest through the middle, soft at the sides
            material.SetFloat("_RimPower", 1.6f);
            material.SetVector("_Tiling", new Vector4(6f, 0.12f, 9f, 0.25f));
            material.SetVector("_Scroll", new Vector4(0.05f, 1.6f, -0.08f, 2.4f));
            material.SetVector("_FadeV", new Vector4(0f, 0.6f, 0f, 0f));
            material.SetFloat("_Soft", 0.4f);
            var go = vfx.Fx("Pillar", BattleFx.Cylinder, material, ground, Quaternion.identity, new Vector3(radius, height, radius));
            float total = drop + seconds;
            vfx.Over(go, total, k =>
            {
                float t = k * total;
                float fall = drop > 0f ? Mathf.Clamp01(t / drop) : 1f, gone = Mathf.Clamp01((t - drop) / seconds);
                go.transform.position = ground + Vector3.up * height * (1f - fall * fall);
                go.transform.localScale = new Vector3(radius * (1f - gone * gone), height, radius * (1f - gone * gone));
                material.SetFloat("_Alpha", 1f - gone * gone);
            });
        }

        /// <summary>The ground shakes loose, he brings the thunder down, and it rolls out along the floor in crackling rings.</summary>
        private IEnumerator Thunder(Color color, Action hit)
        {
            Side(0.8f, 8.4f, 2.8f, 1.5f, 56f);
            var stones = new List<(Transform t, Vector3 home, float lift)>();
            var rock = BattleFx.Spectre(vfx.Stone, BattleFx.Linear(color, 0.7f), BattleFx.Linear(color, 1.2f));
            for (int i = 0; i < 14; i++)
            {
                float a = i / 14f * Mathf.PI * 2f;
                Vector3 home = s.ground(s.bossHome + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * Random.Range(1.8f, 3.6f));
                var go = vfx.Fx("Loose Stone", BattleFx.Rock, rock, home, Random.rotation, Vector3.one * Random.Range(0.25f, 0.7f));
                stones.Add((go.transform, home, Random.Range(0.8f, 2.6f)));
            }
            vfx.StartCoroutine(Animate(0.53f, t =>
            {
                foreach (var st in stones)
                {
                    st.t.position = st.home + Vector3.up * (st.lift * t * t) + Random.insideUnitSphere * 0.03f;
                    st.t.Rotate(new Vector3(60f, 90f, 30f) * Time.deltaTime);
                }
                s.cam.Shake(0.05f + 0.06f * t, 0.1f);
            }));
            yield return Cast(0.7f);

            foreach (var st in stones)
            {
                vfx.Debris(st.t.position, vfx.Stone, 3, 2f, st.t.localScale.x * 0.6f);
                UnityEngine.Object.Destroy(st.t.gameObject);
            }
            UnityEngine.Object.Destroy(rock);
            vfx.Screen.Pulse(0.4f);
            s.cam.Shake(0.4f, 0.6f);
            vfx.FlashLight(s.bossHome + Vector3.up * 1.5f, color, 24f, 14f, 0.5f);
            vfx.GroundMark(BattleFx.Mark.Cracks, s.bossHome, 5f, color, 8f, 0.8f, 0.2f, 2.2f, 1f);
            vfx.DustRing(s.bossHome, vfx.Dust, 34, 9f, 1.6f);
            vfx.Debris(s.BossFront, vfx.Stone, 16, 5.5f);
            vfx.DomeWave(s.bossHome, 10f, 0.9f, color, 1.5f, 0.36f);
            vfx.ShockBubble(s.boss.Chest, 7f, 0.6f, color, 0.08f);

            const float reach = 12f, roll = 0.75f;
            for (int i = 0; i < 3; i++) vfx.After(i * 0.2f, () => vfx.StartCoroutine(ThunderRing(color, reach, roll)));
            vfx.StartCoroutine(Animate(0.6f, t =>
            {
                Vector3 p = s.Path(t);
                if (Random.value < 0.5f) vfx.Debris(s.ground(p + s.right * Random.Range(-1f, 1f)), vfx.Stone, 2, 4f, 0.2f);
            }));
            yield return Wait(roll * 0.62f);
            hit();
            vfx.Impact(s.Chest, s.duelSpot, -s.forward + Vector3.up * 0.3f, color, 1f);
            for (int i = 0; i < 3; i++) vfx.Lightning(s.boss.Chest, s.Chest + Random.insideUnitSphere * 0.5f, color, 0.07f, 0.35f, 3, 0.09f);
            vfx.Crackle(s.duelSpot, 2.4f, color, 0.8f);
            yield return Wait(0.85f);
        }

        private IEnumerator ThunderRing(Color color, float reach, float seconds)
        {
            var material = BattleFx.GroundMark(BattleFx.Mark.Shock, BattleFx.Linear(color, 2.6f), 0.35f);
            var go = vfx.Fx("Thunder Ring", BattleFx.Cube, material, s.bossHome, Quaternion.identity, new Vector3(reach * 2f, 4f, reach * 2f));
            float arc = 0f;
            yield return Animate(seconds, t =>
            {
                float e = t * (1.7f - 0.7f * t);
                material.SetFloat("_Grow", e);
                material.SetFloat("_Alpha", 1f - t * t);
                if (t < arc) return;
                arc = t + 0.08f;
                // Arcs jump along the front, mostly on the side that faces the player.
                for (int i = 0; i < 5; i++)
                {
                    float a = Random.Range(-1.3f, 1.3f), b = a + Random.Range(0.12f, 0.3f), r = e * reach;
                    Vector3 P(float angle) => s.bossHome + (-s.forward * Mathf.Cos(angle) + s.right * Mathf.Sin(angle)) * r + Vector3.up * Random.Range(0.1f, 1.1f);
                    vfx.Lightning(P(a), P(b), color, 0.035f, 0.13f, 1, 0.22f);
                }
            });
            UnityEngine.Object.Destroy(go);
            UnityEngine.Object.Destroy(material);
        }

        /// <summary>The gods draw the circle, six shafts close it like the columns of a temple, and the sentence falls inside.</summary>
        private IEnumerator Judgement(Color color, Action hit)
        {
            s.cam.Move(s.At(s.duelSpot, -7.4f, 3f, 3.1f), s.At(s.duelSpot, 1.6f, 0f, 1.9f), 0.8f, 58f);
            vfx.GroundMark(BattleFx.Mark.Rune, s.duelSpot, 3.9f, color, 2.6f, 0.75f, 0.7f, 2.3f, 0.5f, 0.35f);
            bool rising = true;
            vfx.StartCoroutine(Motes(color, () => rising));
            yield return Cast(0.7f);

            for (int i = 0; i < 6; i++)
            {
                Vector3 p = s.ground(s.duelSpot + Quaternion.Euler(0f, i * 60f + 30f, 0f) * s.forward * 2.9f);
                Pillar(p, 0.55f, 12f, color, 2f, 1.25f, 0.13f);
                vfx.After(0.13f, () =>
                {
                    vfx.FlareAt(p + Vector3.up * 0.2f, Hdr(color, 3f), 2.2f, 0.2f);
                    vfx.Sparks(p, Vector3.up, Hdr(color, 4f), 12, 5f);
                    vfx.GroundMark(BattleFx.Mark.Shock, p, 1.3f, color, 3f, 0.2f, 0.3f, 0f, 0.1f);
                    vfx.DustRing(p, vfx.Dust, 6, 3f, 0.9f, 0.6f);
                    s.cam.Shake(0.11f, 0.14f);
                });
                yield return Wait(0.11f);
            }
            yield return Wait(0.32f);
            Pillar(s.duelSpot, 2.3f, 14f, color, 1.5f, 0.75f, 0.1f);
            Pillar(s.duelSpot, 0.9f, 14f, color, 2.4f, 0.5f, 0.1f);
            yield return Wait(0.1f);
            hit();
            vfx.Impact(s.Chest, s.duelSpot, Vector3.up, color, 1.15f);
            vfx.DomeWave(s.duelSpot, 7f, 0.8f, color, 2.4f);
            for (int i = 0; i < 46; i++)
            {
                Vector3 at = s.duelSpot + Vector3.up * Random.Range(0.3f, 5f) + Random.insideUnitSphere * 1.8f;
                vfx.Twinkle(at, Hdr(White(color, 0.3f), 2.4f), Random.Range(0.15f, 0.4f), Random.Range(0.8f, 1.7f), Vector3.up * Random.Range(0.2f, 1.6f));
            }
            rising = false;
            yield return Wait(0.95f);
        }

        private IEnumerator Motes(Color color, Func<bool> rising)
        {
            while (rising())
            {
                for (int i = 0; i < 2; i++)
                {
                    float a = Random.value * Mathf.PI * 2f, r = Random.Range(0.6f, 3.7f);
                    vfx.Streak(s.duelSpot + new Vector3(Mathf.Cos(a) * r, 0.1f, Mathf.Sin(a) * r), Vector3.up * Random.Range(5f, 9f), Hdr(color, 2.2f), 0.045f, 0.6f);
                }
                yield return null;
            }
        }

        // ---------- Tupã (the machine that took the thunder's name) ----------

        /// <summary>Thunder with no cloud: the clear air tears open in violet rings, and the sound is the blow.</summary>
        private IEnumerator ClearThunder(Color color, Action hit)
        {
            s.cam.Move(s.At(s.duelSpot, -6.4f, 2.6f, 1f), s.At(s.duelSpot, 3.2f, -0.3f, 3f), 0.8f, 62f);
            yield return Cast(0.6f);

            var tears = new List<Vector3>();
            for (int i = 0; i < 5; i++)
            {
                float a = (i / 5f + 0.1f) * Mathf.PI * 2f;
                Vector3 tear = s.duelSpot + new Vector3(Mathf.Cos(a) * 3.4f, 4.6f + 0.5f * (i % 2), Mathf.Sin(a) * 3.4f);
                tears.Add(tear);
                vfx.ShockBubble(tear, 2.2f, 0.5f, color, 0.07f);
                vfx.FlareAt(tear, Hdr(color, 3f), 2.4f, 0.9f);
                vfx.Sparks(tear, Vector3.zero, Hdr(color, 4f), 10, 4f, 0.07f);
                s.cam.Shake(0.08f, 0.12f);
                if (i > 0) vfx.Lightning(tears[i - 1], tear, color, 0.04f, 0.7f - i * 0.08f, 2, 0.12f);
                yield return Wait(0.1f);
            }
            vfx.Lightning(tears[4], tears[0], color, 0.04f, 0.3f, 2, 0.12f);
            vfx.GroundMark(BattleFx.Mark.Machine, s.duelSpot, 3.8f, color, 2.4f, 0.7f, 0.25f, 0.5f, 0.4f, 1.8f);
            yield return Wait(0.28f);
            hit();
            foreach (var tear in tears) vfx.Lightning(tear, s.duelSpot + Vector3.up * 0.3f, color, 0.13f, 0.5f, 4, 0.09f);
            vfx.Impact(s.Chest, s.duelSpot, Vector3.up, color, 1.1f);
            for (int i = 0; i < 4; i++)
                vfx.After(i * 0.15f, () =>
                {
                    vfx.DomeWave(s.duelSpot, 10f, 0.85f, color, 1.2f, 0.38f);
                    vfx.ShockBubble(s.Chest, 6f, 0.5f, color, 0.06f);
                    s.cam.Shake(0.16f, 0.25f);
                });
            vfx.Crackle(s.duelSpot, 3f, color, 0.9f);
            yield return Wait(1.1f);
        }

        /// <summary>A dome of night swallows the arena, stars come out inside it, and it all falls in on the player.</summary>
        private IEnumerator Night(Color color, Action hit)
        {
            s.cam.Move(s.At(s.duelSpot, -6f, 2.9f, 1.7f), s.At(s.duelSpot, 4f, -0.4f, 2.3f), 0.8f, 60f);
            vfx.DarkGlow(color, 0.25f);
            var material = BattleFx.Energy(BattleFx.Linear(new Color(0.09f, 0.05f, 0.2f)), BattleFx.Linear(color, 0.5f), 0.02f, 1f);
            material.SetVector("_Tiling", new Vector4(3f, 1f, 5f, 2f));
            material.SetVector("_Scroll", new Vector4(0.03f, 0.05f, -0.04f, 0.07f));
            material.SetVector("_FadeV", Vector4.zero);
            material.SetFloat("_Sharp", 0.34f);
            material.SetFloat("_Alpha", 0.95f);
            material.SetFloat("_Soft", 0.6f);
            material.renderQueue = 3009; // behind the stars and everything that shines in it
            var dome = vfx.Fx("Night", BattleFx.Dome, material, s.bossHome, Quaternion.identity, Vector3.one * 0.1f);
            vfx.GroundMark(BattleFx.Mark.Machine, s.bossHome, 6f, color, 1.2f, 0.6f, 0.7f, 1.2f, 0.5f, 0.8f);
            vfx.StartCoroutine(Animate(0.55f, t => dome.transform.localScale = Vector3.one * Mathf.Lerp(0.2f, 4f, EaseOut(t))));
            yield return Cast(0.5f);

            Vector3 centre = Vector3.Lerp(s.duelSpot, s.bossHome, 0.4f);
            s.cam.Shake(0.18f, 0.6f);
            vfx.Smoke(s.bossHome, new Color(0.07f, 0.05f, 0.14f, 1f), 24, 3f, -s.forward * 3f, 3f, 2f, true);
            yield return Animate(0.5f, t =>
            {
                dome.transform.position = Vector3.Lerp(s.bossHome, centre, t);
                dome.transform.localScale = Vector3.one * Mathf.Lerp(4f, 17f, EaseOut(t));
            });
            var stars = new List<Vector3>();
            for (int i = 0; i < 130; i++)
            {
                Vector3 dir = Random.onUnitSphere;
                dir.y = Mathf.Abs(dir.y) * 0.8f + 0.06f;
                Vector3 at = centre + dir.normalized * Random.Range(8f, 14f);
                stars.Add(at);
                vfx.Twinkle(at, Hdr(White(color, 0.6f), 2.5f), Random.Range(0.35f, 1f), 0.75f);
            }
            yield return Wait(0.65f);

            foreach (var star in stars) vfx.Streak(star, (s.Chest - star) / 0.42f + Vector3.up * 1.8f, Hdr(White(color, 0.4f), 3f), 0.09f, 0.42f);
            yield return Animate(0.42f, t =>
            {
                float e = t * t * t;
                dome.transform.position = Vector3.Lerp(centre, s.duelSpot, e);
                dome.transform.localScale = Vector3.one * Mathf.Lerp(17f, 0.9f, e);
            });
            vfx.Over(dome, 0.08f, t => dome.transform.localScale = Vector3.one * 0.9f * (1f - t));
            hit();
            vfx.Impact(s.Chest, s.duelSpot, Vector3.zero, color, 1.1f);
            vfx.DomeWave(s.duelSpot, 7f, 0.8f, color, 3f);
            vfx.Smoke(s.duelSpot, new Color(0.08f, 0.05f, 0.16f, 1f), 18, 1f, Vector3.up * 1.4f, 2.4f, 1.6f, true);

            // The crater's crystals stab up around the player.
            for (int i = 0; i < 11; i++)
            {
                float a = i / 11f * Mathf.PI * 2f + Random.Range(-0.15f, 0.15f);
                Vector3 out_ = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Crystal(s.ground(s.duelSpot + out_ * Random.Range(1.2f, 1.7f)), (Vector3.up + out_ * Random.Range(0.35f, 0.8f)).normalized, Random.Range(1.2f, 2.5f), color);
            }
            yield return Wait(1.1f);
        }

        private void Crystal(Vector3 root, Vector3 up, float length, Color color)
        {
            var material = BattleFx.Spectre(White(color, 0.25f), BattleFx.Linear(White(color, 0.15f), 1.5f), Vector4.zero);
            material.SetFloat("_RimPower", 0.7f);
            var go = vfx.Fx("Crystal", BattleFx.Crystal, material, root, Quaternion.FromToRotation(Vector3.up, up) * Quaternion.Euler(0f, Random.value * 360f, 0f), Vector3.zero);
            float delay = Random.Range(0f, 0.08f);
            vfx.Over(go, 1.35f, k =>
            {
                float t = Mathf.Max(0f, k * 1.35f - delay);
                float grow = t < 0.1f ? EaseOut(t / 0.1f) * 1.12f : Mathf.Lerp(1.12f, 1f, (t - 0.1f) * 10f);
                go.transform.localScale = new Vector3(length * 0.85f, length * grow, length * 0.85f);
                material.SetFloat("_Dissolve", Mathf.Clamp01((t - 0.75f) / 0.5f));
            });
        }

        // ---------- the counter-blow of a memory ----------

        /// <summary>What a weakened memory costs: a quick lash of the boss's own colour.</summary>
        public IEnumerator Counter(DuelStage stage, Action hit)
        {
            s = stage;
            vfx.Cam = s.cam;
            Color color = new Color(1f, 0.25f, 0.2f);
            yield return Cast(0.3f);
            for (int i = 0; i < 3; i++) vfx.Lightning(s.boss.Chest, s.Chest, color, 0.07f, 0.32f, 3, 0.07f);
            hit?.Invoke();
            vfx.Impact(s.Chest, s.duelSpot, -s.forward, color, 0.45f, false);
            while (casting) yield return null;
        }
    }

    /// <summary>One of Orochi's necks: a scaled tube along a curve from the ground to a horned head, rebuilt every frame.</summary>
    public sealed class SerpentNeck : MonoBehaviour
    {
        private const int Rings = 26, Sides = 9;
        private DuelStage stage;
        private Vector3 root, over, rest, target, aim;
        private float spread, phase, strike, open;
        private Mesh mesh;
        private Material skin, eye;
        private Transform head, jaw;
        private readonly Vector3[] vertices = new Vector3[Rings * (Sides + 1)], normals = new Vector3[Rings * (Sides + 1)];

        public float Rise { get; set; }
        public float Dissolve
        {
            set
            {
                skin.SetFloat("_Dissolve", value);
                eye.SetFloat("_Alpha", 1f - value);
            }
        }
        public Vector3 HeadPosition { get; private set; }

        public void Build(DuelStage stage, Vector3 nest, float spread, Color color, int index)
        {
            this.stage = stage;
            this.spread = spread;
            phase = index * 1.7f;
            float tall = index % 2 == 0 ? 1f : 0.82f;
            root = stage.ground(nest + stage.right * spread * 2.7f + stage.forward * (index % 2) * 0.8f) - Vector3.up * 0.5f;
            over = root + Vector3.up * (7f * tall - Mathf.Abs(spread) * 0.9f) + stage.right * spread * 1.7f + stage.forward * 0.5f;
            rest = root + Vector3.up * (5.3f * tall - Mathf.Abs(spread) * 0.8f) + stage.right * spread * 1.7f - stage.forward * 2.3f;
            target = stage.Chest + stage.right * spread * 0.75f + Vector3.up * Random.Range(-0.5f, 0.35f) + stage.forward * 0.9f;

            skin = BattleFx.Spectre(Color.Lerp(new Color(0.3f, 0.36f, 0.22f), new Color(0.24f, 0.25f, 0.28f), index % 3 * 0.4f), BattleFx.Linear(color, 0.75f), Vector4.zero, 36f, false);
            skin.SetFloat("_RimPower", 3.6f);
            mesh = new Mesh { name = "Orochi Neck" };
            mesh.MarkDynamic();
            var uv = new Vector2[vertices.Length];
            var colors = new Color[vertices.Length];
            var triangles = new int[(Rings - 1) * Sides * 6];
            for (int r = 0, k = 0; r < Rings; r++)
            for (int i = 0; i <= Sides; i++)
            {
                int v = r * (Sides + 1) + i;
                uv[v] = new Vector2(i / (float)Sides, r / (Rings - 1f));
                colors[v] = Color.white;
                if (r == Rings - 1 || i == Sides) continue;
                triangles[k++] = v; triangles[k++] = v + Sides + 1; triangles[k++] = v + 1;
                triangles[k++] = v + 1; triangles[k++] = v + Sides + 1; triangles[k++] = v + Sides + 2;
            }
            Shape();
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.uv = uv;
            mesh.colors = colors;
            mesh.triangles = triangles;
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            gameObject.AddComponent<MeshRenderer>().sharedMaterial = skin;

            head = Part("Head", transform, BattleFx.SerpentSkull, skin);
            jaw = Part("Jaw", head, BattleFx.SerpentJaw, skin);
            jaw.localPosition = new Vector3(0f, -0.07f, -0.18f);
            eye = BattleFx.Energy(BattleFx.Linear(new Color(1f, 0.3f, 0.12f), 4f), BattleFx.Linear(new Color(1f, 0.2f, 0.08f), 4f), -1f);
            eye.SetVector("_FadeV", Vector4.zero);
            eye.SetFloat("_Soft", 0.01f);
            foreach (int side in new[] { -1, 1 })
            {
                var e = Part("Eye", head, BattleFx.Sphere, eye);
                e.localPosition = new Vector3(0.205f * side, 0.13f, 0.17f);
                e.localScale = new Vector3(0.035f, 0.04f, 0.075f);
            }
            LateUpdate();
        }

        private static Transform Part(string name, Transform parent, Mesh mesh, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.transform;
        }

        /// <summary>Draws back with the mouth open, shoots forward, closes on the target, and hangs there a moment.</summary>
        public IEnumerator Bite(Action landed)
        {
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.16f)
            {
                strike = -0.16f * Mathf.Sin(t * Mathf.PI * 0.5f);
                open = t;
                yield return null;
            }
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.12f)
            {
                strike = Mathf.Lerp(-0.16f, 1f, t * t);
                yield return null;
            }
            strike = 1f;
            open = 0f;
            landed();
            yield return new WaitForSeconds(0.14f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.5f)
            {
                strike = Mathf.Lerp(1f, 0.25f, t * t * (3f - 2f * t));
                open = 0.35f * t;
                yield return null;
            }
        }

        private void LateUpdate()
        {
            if (stage == null) return;
            Shape();
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.RecalculateBounds();
            head.SetPositionAndRotation(HeadPosition, Quaternion.LookRotation(aim, Vector3.up));
            head.localScale = Vector3.one * 1.6f * Mathf.Clamp01(Rise * 3f);
            jaw.localRotation = Quaternion.Euler(6f + 34f * open, 0f, 0f);
        }

        private void Shape()
        {
            float t = Time.time, up = 1f - Mathf.Pow(1f - Mathf.Clamp01(Rise), 3f);
            Vector3 sway = stage.right * Mathf.Sin(t * 2.1f + phase) * 0.35f + Vector3.up * Mathf.Sin(t * 2.7f + phase * 1.3f) * 0.22f;
            Vector3 end = Vector3.LerpUnclamped(rest + sway * (1f - Mathf.Clamp01(strike)), target, strike);
            Vector3 peak = over + sway * 0.6f - stage.forward * Mathf.Max(0f, strike) * 2.2f - Vector3.up * Mathf.Max(0f, strike) * 1.1f;
            Vector3 a = Vector3.Lerp(root, root + (over - root) * 0.55f + stage.forward * 0.9f, up);
            Vector3 b = Vector3.Lerp(root, peak, up);
            end = Vector3.Lerp(root, end, up);
            HeadPosition = end;
            Vector3 look = Vector3.Lerp((end - b).normalized, (stage.Chest - end).normalized, 0.6f * (1f - Mathf.Clamp01(strike)));
            aim = look.sqrMagnitude > 1e-4f ? look.normalized : -stage.forward;

            Vector3 side = stage.right;
            for (int r = 0; r < Rings; r++)
            {
                float k = r / (Rings - 1f), i = 1f - k;
                Vector3 p = i * i * i * root + 3f * i * i * k * a + 3f * i * k * k * b + k * k * k * end;
                Vector3 d = 3f * i * i * (a - root) + 6f * i * k * (b - a) + 3f * k * k * (end - b);
                d = d.sqrMagnitude > 1e-6f ? d.normalized : Vector3.up;
                side = Vector3.ProjectOnPlane(side, d).normalized;
                Vector3 lift = Vector3.Cross(d, side);
                float radius = Mathf.Lerp(0.62f, 0.27f, Mathf.Pow(k, 0.7f)) * (0.35f + 0.65f * up);
                for (int s = 0; s <= Sides; s++)
                {
                    float angle = s / (float)Sides * Mathf.PI * 2f;
                    Vector3 n = side * Mathf.Cos(angle) + lift * Mathf.Sin(angle);
                    int v = r * (Sides + 1) + s;
                    vertices[v] = p + n * radius;
                    normals[v] = n;
                }
            }
        }

        private void OnDestroy()
        {
            Destroy(mesh);
            Destroy(skin);
            Destroy(eye);
        }
    }
}
