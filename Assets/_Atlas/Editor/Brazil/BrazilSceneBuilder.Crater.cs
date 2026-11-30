using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using A = Atlas.EditorTools.Brazil.BrazilArchitecture;
using MeshBuilder = Atlas.EditorTools.Greece.MeshBuilder;

namespace Atlas.EditorTools.Brazil
{
    /// <summary>
    /// The crater of Tupã (boss arena, disarmed): crystal-studded walls, the spiral ramp, the glowing pools and the
    /// mossy mound, the gate and fight wiring, and its own night: a local post-processing volume, the moon, stars,
    /// fireflies, clouds and lightning.
    /// </summary>
    public static partial class BrazilSceneBuilder
    {
        private static Vector3 CraterPoint(float angle, float radius, float heightRel)
        {
            var d = Dir(angle);
            return new Vector3(CraterCenter.x + d.x * radius, GroundY + heightRel, CraterCenter.y + d.y * radius);
        }

        private static void BuildCrater(Transform parent)
        {
            var group = Group("Cratera de Tupã", parent);
            var rng = new System.Random(1549);

            // Rock facing over the steep terrain walls (it hides the stretched terrain texture), following the ramp.
            var walls = new MeshBuilder();
            const int segments = 90;
            for (int i = 0; i < segments; i++)
            {
                float a = (i + 0.5f) * 360f / segments, cw = RampCw(a);
                float width = 2f * Mathf.PI * RimRadius / segments * 1.1f;
                if (cw <= RampSweep)
                {
                    float ramp = RampHeight(cw);
                    if (RimHeight - ramp > 0.3f) WallSlab(walls, a, width, RampOuter, ramp, RimRadius, RimHeight, BSlot.CraterRock);
                    if (ramp + CraterDepth > 0.3f) WallSlab(walls, a, width, FloorRadius, -CraterDepth, RampInner, ramp, BSlot.CraterRock);
                }
                else WallSlab(walls, a, width, FloorRadius, -CraterDepth, RimRadius, RimHeight, BSlot.CraterRock);
            }
            // The ramp: stone slabs along it and a low rail of blocks on its inner edge (open at the bottom).
            const float step = 2.5f;
            float rampMid = (RampInner + RampOuter) * 0.5f, chord = 2f * Mathf.PI * rampMid * step / 360f;
            float pitch = Mathf.Atan2(RimHeight + CraterDepth, 2f * Mathf.PI * rampMid * RampSweep / 360f) * Mathf.Rad2Deg;
            for (float cw = 0f; cw < RampSweep; cw += step)
            {
                float mid = cw + step * 0.5f, a = RampStart - mid;
                var rot = Quaternion.Euler(0f, -a, 0f) * Quaternion.Euler(-pitch, 0f, 0f);
                walls.Box(CraterPoint(a, rampMid, RampHeight(mid) - 0.2f), new Vector3(RampOuter - RampInner + 0.3f, 0.45f, chord + 0.12f), rot, BSlot.Stone);
                if (mid < GateCw)
                    walls.Box(CraterPoint(a, RampInner + 0.25f, RampHeight(mid) + 0.3f), new Vector3(0.5f, 0.8f, chord * 0.82f), rot, BSlot.CraterRock);
            }
            Emit(walls, "Paredes e Rampa", "CraterWalls", group, Vector3.zero, Quaternion.identity);

            // Crystals: on the walls, round the floor, a few great ones by the pools, some on the lip.
            var crystals = new MeshBuilder();
            for (int i = 0; i < 170; i++)
            {
                float a = A.Range(rng, 0f, 360f), cw = RampCw(a);
                float r0, y0, r1, y1, scale = A.Range(rng, 0.8f, 1.8f);
                if (cw <= RampSweep)
                {
                    float ramp = RampHeight(cw);
                    if (rng.NextDouble() < 0.6 && ramp + CraterDepth > 3f) { r0 = FloorRadius; y0 = -CraterDepth; r1 = RampInner; y1 = ramp - 1f; }
                    else if (RimHeight - ramp > 3f) { r0 = RampOuter; y0 = ramp + 1.6f; r1 = RimRadius; y1 = RimHeight; scale *= 0.6f; }
                    else continue;
                }
                else { r0 = FloorRadius; y0 = -CraterDepth; r1 = RimRadius; y1 = RimHeight; }
                float t = A.Range(rng, 0.05f, 0.95f);
                Vector3 lo = CraterPoint(a, r0, y0), hi = CraterPoint(a, r1, y1), at = Vector3.Lerp(lo, hi, t);
                var inward = new Vector3(-Dir(a).x, 0f, -Dir(a).y);
                crystals.Push(at + inward * 0.2f, Quaternion.FromToRotation(Vector3.up, (inward + Vector3.up * 0.7f).normalized));
                A.CrystalCluster(crystals, rng, scale);
                crystals.Pop();
            }
            for (int i = 0; i < 40; i++)
            {
                float a = A.Range(rng, 0f, 360f);
                var p = CraterCenter + Dir(a) * A.Range(rng, 25f, FloorRadius - 0.5f);
                if (Mathf.Abs(Mathf.DeltaAngle(a, RampStart - RampSweep)) < 14f) continue; // the way off the ramp
                crystals.Push(Ground(p), Quaternion.FromToRotation(Vector3.up, (new Vector3(-Dir(a).x, 0f, -Dir(a).y) * 0.5f + Vector3.up).normalized));
                A.CrystalCluster(crystals, rng, A.Range(rng, 0.7f, 1.6f));
                crystals.Pop();
            }
            foreach (float a in PoolAngles)
            {
                var p = CraterCenter + Dir(a) * (PoolRing + PoolRadius + 2.2f);
                crystals.Push(Ground(p), Quaternion.Euler(A.Range(rng, -8f, 8f), A.Range(rng, 0f, 360f), A.Range(rng, -8f, 8f)));
                A.CrystalCluster(crystals, rng, 2.4f);
                crystals.Pop();
            }
            for (int i = 0; i < 18; i++)
            {
                float a = i * 20f + A.Range(rng, -6f, 6f);
                if (RampCw(a) < 22f || RampCw(a) > 350f) continue;
                crystals.Push(CraterPoint(a, A.Range(rng, RimRadius + 1.5f, RimRadius + 5f), RimHeight - 0.2f), Quaternion.Euler(A.Range(rng, -15f, 15f), A.Range(rng, 0f, 360f), A.Range(rng, -15f, 15f)));
                A.CrystalCluster(crystals, rng, A.Range(rng, 0.8f, 1.4f));
                crystals.Pop();
            }
            // A fringe of crystals hanging under the rim all round, like the purple band in the concept drawing.
            for (float a = 0f; a < 360f; a += 2.2f)
            {
                float cw = RampCw(a), top = RimHeight;
                if (cw < 20f) continue;
                if (cw <= RampSweep && RimHeight - RampHeight(cw) < 3f) continue;
                float jitter = A.Range(rng, -0.8f, 0.8f);
                var inward = new Vector3(-Dir(a + jitter).x, 0f, -Dir(a + jitter).y);
                crystals.Push(CraterPoint(a + jitter, RimRadius - 0.4f, top - A.Range(rng, 0.4f, 1.2f)), Quaternion.FromToRotation(Vector3.up, (Vector3.down + inward * 0.35f).normalized));
                A.CrystalCluster(crystals, rng, A.Range(rng, 0.9f, 1.6f));
                crystals.Pop();
            }
            Emit(crystals, "Cristais", "CraterCrystals", group, Vector3.zero, Quaternion.identity, false);

            // The floor: three pools of light, stones round the mound, boulders at the foot of the walls.
            var floor = new MeshBuilder();
            float floorY = GroundY - CraterDepth;
            foreach (float a in PoolAngles)
            {
                var p = CraterCenter + Dir(a) * PoolRing;
                floor.Push(new Vector3(p.x, floorY, p.y), Quaternion.identity);
                A.GlowPool(floor, PoolRadius);
                floor.Pop();
            }
            for (int i = 0; i < 24; i++)
            {
                var p = CraterCenter + Dir(i * 15f) * (MoundRadius + 0.6f);
                floor.Blob(Ground(p) + Vector3.up * 0.1f, new Vector3(0.5f, 0.32f, 0.45f), 0.25f, i + 200, BSlot.CraterRock, 3, 6);
            }
            for (int i = 0; i < 30; i++)
            {
                float a = A.Range(rng, 0f, 360f);
                if (Mathf.Abs(Mathf.DeltaAngle(a, RampStart - RampSweep)) < 14f) continue;
                var p = CraterCenter + Dir(a) * A.Range(rng, FloorRadius - 3f, FloorRadius - 0.6f);
                floor.Blob(Ground(p) + Vector3.up * 0.3f, new Vector3(A.Range(rng, 0.8f, 1.6f), A.Range(rng, 0.6f, 1.2f), A.Range(rng, 0.8f, 1.6f)), 0.3f, i + 300, BSlot.CraterRock, 3, 6);
            }
            // Boulders and roots along the lip, leaving the way onto the ramp clear.
            for (int i = 0; i < 52; i++)
            {
                float a = i * 360f / 52f + A.Range(rng, -2f, 2f);
                if (RampCw(a) < 20f || RampCw(a) > 352f) continue;
                var p = CraterCenter + Dir(a) * A.Range(rng, RimRadius + 0.8f, RimRadius + 3f);
                floor.Blob(Ground(p) + Vector3.up * 0.2f, new Vector3(A.Range(rng, 0.6f, 1.2f), A.Range(rng, 0.4f, 0.8f), A.Range(rng, 0.6f, 1.2f)), 0.3f, i + 400, i % 3 == 0 ? BSlot.Moss : BSlot.Stone, 3, 6);
            }
            Emit(floor, "Fundo da Cratera", "CraterFloor", group, Vector3.zero, Quaternion.identity);

            // Lianas hanging into the crater from the forest on its rim.
            var lianas = new MeshBuilder();
            for (int i = 0; i < 46; i++)
            {
                float a = A.Range(rng, 0f, 360f);
                if (RampCw(a) < 25f || RampCw(a) > 350f) continue;
                float length = A.Range(rng, 5f, 16f);
                var top = CraterPoint(a, RimRadius - 0.2f, RimHeight + 0.3f);
                var inward = new Vector3(-Dir(a).x, 0f, -Dir(a).y);
                lianas.color = new Color(0.28f, 0.32f, 0.16f, 0.3f);
                lianas.Box(top + inward * 0.5f + Vector3.down * (length * 0.5f), new Vector3(0.08f, length, 0.08f), 0);
                for (int k = 0; k < 3; k++)
                {
                    lianas.color = new Color(0.22f, 0.42f, 0.16f, 0.5f);
                    lianas.Blob(top + inward * 0.6f + Vector3.down * (length * A.Range(rng, 0.2f, 0.95f)), new Vector3(0.3f, 0.45f, 0.3f), 0.3f, i * 5 + k, 0, 3, 5);
                }
            }
            EmitVegetation(lianas, "Cipós", "CraterLianas", group);

            BuildCraterFight(group, floorY);
            BuildCraterNight(group, floorY);
        }

        /// <summary>A slab of rock laid over the wall from (r0, y0) up to (r1, y1) at one angle, its face on the terrain surface.</summary>
        private static void WallSlab(MeshBuilder b, float angle, float width, float r0, float y0, float r1, float y1, int slot)
        {
            const float thickness = 1.4f;
            Vector3 lo = CraterPoint(angle, r0, y0), hi = CraterPoint(angle, r1, y1);
            var tangent = new Vector3(-Dir(angle).y, 0f, Dir(angle).x);
            Vector3 along = (hi - lo).normalized, inward = Vector3.Cross(tangent, along).normalized;
            b.Box((lo + hi) * 0.5f - inward * (thickness * 0.5f - 0.15f), new Vector3(width, thickness, (hi - lo).magnitude + 0.4f), Quaternion.LookRotation(along, inward), slot);
        }

        /// <summary>
        /// BossArena wiring like the other levels: trigger, the arena's own slab that rises across the ramp when
        /// the fight starts, fight blockers, spawn points. There is no QUEST gate here: the crater is open from the
        /// first minute and the duel can be attempted at any time (BrazilNarrative, node `battle`).
        /// </summary>
        private static void BuildCraterFight(Transform group, float floorY)
        {
            float gateAngle = RampStart - GateCw, gateY = GroundY + RampHeight(GateCw);
            var at = CraterCenter + Dir(gateAngle) * ((RampInner + RampOuter) * 0.5f);
            var slab = new MeshBuilder();
            slab.Block(Vector3.zero, new Vector3(RampOuter - RampInner + 1f, 4.2f, 0.7f), BSlot.Amethyst);
            var gate = Emit(slab, "Portão de Cristal", "CraterGate", group, new Vector3(at.x, gateY - 4.25f, at.y), Quaternion.Euler(0f, -gateAngle, 0f), false);
            GameObjectUtility.SetStaticEditorFlags(gate, (StaticEditorFlags)0); // it moves
            var gateCollider = gate.AddComponent<BoxCollider>();
            gateCollider.center = new Vector3(0f, 2.1f, 0f);
            gateCollider.size = new Vector3(RampOuter - RampInner + 1f, 4.2f, 0.7f);

            var blockers = new GameObject("Barreiras da Luta");
            blockers.transform.SetParent(group, false);
            for (int i = 0; i < 24; i++)
            {
                float a = i * 15f;
                var p = CraterCenter + Dir(a) * (FloorRadius - 0.4f);
                Barrier(blockers.transform, new Vector3(p.x, floorY + 3f, p.y), new Vector3(1f, 8f, 8.2f), Quaternion.Euler(0f, -a, 0f));
            }

            var bossPoint = new GameObject("Ponto do Chefe").transform;
            bossPoint.SetParent(group, false);
            var playerAt = CraterCenter + Dir(RampStart - RampSweep + 20f) * (PoolRing + 1f);
            bossPoint.SetPositionAndRotation(new Vector3(CraterCenter.x, floorY + MoundHeight, CraterCenter.y),
                Quaternion.LookRotation(new Vector3(playerAt.x - CraterCenter.x, 0f, playerAt.y - CraterCenter.y)));
            var playerPoint = new GameObject("Ponto do Jogador").transform;
            playerPoint.SetParent(group, false);
            playerPoint.SetPositionAndRotation(new Vector3(playerAt.x, floorY, playerAt.y),
                Quaternion.LookRotation(new Vector3(CraterCenter.x - playerAt.x, 0f, CraterCenter.y - playerAt.y)));

            var trigger = new GameObject("Gatilho da Luta");
            trigger.transform.SetParent(group, false);
            trigger.transform.position = new Vector3(CraterCenter.x, floorY + 3f, CraterCenter.y);
            var box = trigger.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(36f, 6f, 36f);
            var arena = trigger.AddComponent<BossArena>();
            var serialized = new SerializedObject(arena);
            serialized.FindProperty("armed").boolValue = false; // arm it once the battle exists
            var gates = serialized.FindProperty("gates");
            gates.arraySize = 1;
            gates.GetArrayElementAtIndex(0).objectReferenceValue = gate.transform;
            serialized.FindProperty("gateTravel").floatValue = 4.2f;
            serialized.FindProperty("fightBlockers").objectReferenceValue = blockers;
            serialized.FindProperty("bossSpawnPoint").objectReferenceValue = bossPoint;
            serialized.FindProperty("playerStartPoint").objectReferenceValue = playerPoint;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>The crater's own night: lights, a local volume, the moon, stars, fireflies, clouds and lightning.</summary>
        private static void BuildCraterNight(Transform group, float floorY)
        {
            var night = Group("Noite da Cratera", group);
            foreach (float a in PoolAngles)
            {
                var p = CraterCenter + Dir(a) * PoolRing;
                PointLight(night, "Luz do Poço", new Vector3(p.x, floorY + 1.2f, p.y), new Color(0.62f, 0.86f, 1f), 12f, 4f);
            }
            PointLight(night, "Luz dos Cristais", new Vector3(CraterCenter.x, floorY + 12f, CraterCenter.y), new Color(0.62f, 0.42f, 1f), 46f, 3f);
            PointLight(night, "Luar", new Vector3(CraterCenter.x + 6f, floorY + 20f, CraterCenter.y + 8f), new Color(0.62f, 0.68f, 1f), 70f, 3.5f);

            var volumeObject = new GameObject("Noite de Tupã (Volume Local)");
            volumeObject.transform.SetParent(night, false);
            volumeObject.transform.position = new Vector3(CraterCenter.x, floorY + 18f, CraterCenter.y);
            var box = volumeObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(100f, 76f, 100f);
            var volume = volumeObject.AddComponent<Volume>();
            volume.isGlobal = false;
            volume.blendDistance = 30f;
            volume.priority = 20f;
            volume.sharedProfile = NightProfile();

            // The moon stands where the sun is, so from the crater it hides the sun's disc (darkened by the night volume
            // it would read as a second moon). From the rest of the forest it is a pale disc in the day sky.
            var moonDir = -(SunRotation * Vector3.forward);
            var moonPos = new Vector3(CraterCenter.x, floorY, CraterCenter.y) + moonDir * 430f;
            // An unlit sphere reads as a flat disc from wherever it is seen.
            var ball = new MeshBuilder();
            ball.Blob(Vector3.zero, Vector3.one, 0f, 1, 0, 10, 20);
            var moonMesh = SaveMesh(ball.ToMesh("Moon", out _), "Moon");
            var moon = new GameObject("Lua");
            moon.transform.SetParent(night, false);
            moon.transform.SetPositionAndRotation(moonPos, Quaternion.identity);
            moon.transform.localScale = Vector3.one * 20f;
            moon.AddComponent<MeshFilter>().sharedMesh = moonMesh;
            var moonRenderer = moon.AddComponent<MeshRenderer>();
            moonRenderer.sharedMaterial = LoadOrCreateMaterial("Moon", Shader.Find("Universal Render Pipeline/Unlit"), m => m.SetColor("_BaseColor", new Color(2.2f, 2.15f, 1.95f)));
            moonRenderer.shadowCastingMode = ShadowCastingMode.Off;
            NightParticles(night, moonPos, floorY);

            // Lightning: Tupã's thunder, a point light high over the crater and a jagged bolt shown during the flashes.
            var lightObject = new GameObject("Relâmpago");
            lightObject.transform.SetParent(night, false);
            lightObject.transform.position = new Vector3(CraterCenter.x + 6f, GroundY + 48f, CraterCenter.y - 4f);
            var flash = lightObject.AddComponent<Light>();
            flash.type = LightType.Point;
            flash.range = 160f;
            flash.color = new Color(0.82f, 0.86f, 1f);
            flash.intensity = 0f;
            flash.shadows = LightShadows.None;
            var bolt = new MeshBuilder();
            var rng = new System.Random(9);
            Vector3 q = Vector3.zero;
            for (int i = 0; i < 9; i++)
            {
                Vector3 next = q + new Vector3(A.Range(rng, -2.5f, 2.5f), -3.6f, A.Range(rng, -2.5f, 2.5f));
                Vector3 d = next - q;
                bolt.Box((q + next) * 0.5f, new Vector3(0.22f, d.magnitude + 0.1f, 0.22f), Quaternion.FromToRotation(Vector3.up, d), 0);
                q = next;
            }
            var boltMesh = SaveMesh(bolt.ToMesh("LightningBolt", out _), "LightningBolt");
            var boltObject = new GameObject("Raio");
            boltObject.transform.SetParent(lightObject.transform, false);
            boltObject.AddComponent<MeshFilter>().sharedMesh = boltMesh;
            var boltRenderer = boltObject.AddComponent<MeshRenderer>();
            boltRenderer.sharedMaterial = LoadOrCreateMaterial("Lightning", Shader.Find("Universal Render Pipeline/Unlit"), m => m.SetColor("_BaseColor", new Color(3f, 3.2f, 4f)));
            boltRenderer.shadowCastingMode = ShadowCastingMode.Off;
            var lightning = lightObject.AddComponent<LightningFlash>();
            var so = new SerializedObject(lightning);
            so.FindProperty("bolt").objectReferenceValue = boltRenderer;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void PointLight(Transform parent, string name, Vector3 position, Color color, float range, float intensity)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.range = range;
            light.intensity = intensity;
            light.shadows = LightShadows.None;
        }

        private static VolumeProfile NightProfile()
        {
            string path = Root + "/Brazil Crater Night Post Processing.asset";
            var existing = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (existing != null) return existing;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            var color = profile.Add<ColorAdjustments>();
            color.postExposure.Override(-1.05f);
            color.contrast.Override(16f);
            color.saturation.Override(4f);
            color.colorFilter.Override(new Color(0.62f, 0.6f, 1f));
            var bloom = profile.Add<Bloom>();
            bloom.threshold.Override(0.8f);
            bloom.intensity.Override(1.2f);
            bloom.scatter.Override(0.7f);
            profile.Add<Vignette>().intensity.Override(0.38f);
            foreach (var component in profile.components)
            {
                component.name = component.GetType().Name;
                AssetDatabase.AddObjectToAsset(component, profile);
            }
            EditorUtility.SetDirty(profile);
            return profile;
        }
    }
}
