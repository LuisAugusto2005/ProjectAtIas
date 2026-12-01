using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using A = Atlas.EditorTools.Greece.GreeceArchitecture;

namespace Atlas.EditorTools.Greece
{
    /// <summary>
    /// Particles that bring the level to life (birds, gulls over the harbour, an eagle over the Taygetus, smoke from
    /// kilns, altars and hearths, specks of pollen drifting over the fields) and the procedural limestone texture.
    /// Uses the soft particle shader and the particle textures of the Mesopotamia level.
    /// </summary>
    public static partial class GreeceSceneBuilder
    {
        private static void BuildVisuals(Transform parent)
        {
            var root = Group("Partículas", parent);
            if (Shader.Find("Atlas/Mesopotamia/Soft Particle") == null)
            {
                Debug.LogWarning("[Greece] Soft particle shader not found; particles skipped.");
                return;
            }
            var dot = AssetDatabase.LoadAssetAtPath<Texture2D>($"{SharedTextureFolder}/Particle Dot.png");
            var smoke = AssetDatabase.LoadAssetAtPath<Texture2D>($"{SharedTextureFolder}/Particle Smoke.png");
            var bird = AssetDatabase.LoadAssetAtPath<Texture2D>($"{SharedTextureFolder}/Particle Bird.png");
            var birdMat = ParticleMaterial("Particle Bird", bird);
            Birds(root, birdMat);
            Smoke(root, ParticleMaterial("Particle Smoke", smoke));
            Pollen(root, ParticleMaterial("Particle Pollen", dot));
            ZeusStorm(root, ParticleMaterial("Particle Storm Cloud", dot));
        }

        // ---------------------------------------------------------------- Zeus's storm

        /// <summary>
        /// The storm Zeus keeps over the mountain of the ruined temple: a slow wheel of dark cloud, lightning that flashes
        /// and strikes around the mesa, and a local grade that darkens the air as the player climbs. It is the level's
        /// landmark (seen from the crossroads, it says where the end is) and the narrative turns it off with the duel.
        /// </summary>
        private static void ZeusStorm(Transform root, Material cloud)
        {
            var group = Group("Tempestade de Zeus", root);
            float top = GroundY + ArenaHeight;
            var center = new Vector3(ArenaCenter.x, top, ArenaCenter.y);

            var clouds = Particles("Nuvens de Tempestade", group, center + Vector3.up * 34f, cloud, 220, 22f);
            var main = clouds.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(16f, 22f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(26f, 46f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.32f, 0.34f, 0.42f), new Color(0.48f, 0.5f, 0.58f));
            var emission = clouds.emission;
            emission.rateOverTime = 10f;
            var shape = clouds.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 48f;
            shape.rotation = new Vector3(90f, 0f, 0f);
            var orbit = clouds.velocityOverLifetime;
            orbit.enabled = true;
            orbit.space = ParticleSystemSimulationSpace.Local;
            orbit.orbitalY = 0.05f; // a slow wheel around the temple
            // x, y and z must share one curve mode (Unity logs "Particle Velocity curves must all be in the same mode").
            orbit.x = new ParticleSystem.MinMaxCurve(0f, 0f);
            orbit.y = new ParticleSystem.MinMaxCurve(-0.2f, 0.4f);
            orbit.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            var color = clouds.colorOverLifetime;
            color.enabled = true;
            color.color = Fade(Color.white, Color.white, 0.2f, 0.75f, 0.6f);

            // Lightning: a point light high over the mesa and a jagged bolt shown during the flashes.
            var lightObject = new GameObject("Relâmpago");
            lightObject.transform.SetParent(group, false);
            lightObject.transform.position = center + Vector3.up * 28f;
            var flash = lightObject.AddComponent<Light>();
            flash.type = LightType.Point;
            flash.range = 200f;
            flash.color = new Color(0.82f, 0.88f, 1f);
            flash.intensity = 0f;
            flash.shadows = LightShadows.None;
            var bolt = new MeshBuilder();
            var rng = new System.Random(9);
            Vector3 p = Vector3.zero;
            for (int i = 0; i < 9; i++)
            {
                Vector3 next = p + new Vector3(A.Range(rng, -2.5f, 2.5f), -3.4f, A.Range(rng, -2.5f, 2.5f));
                Vector3 d = next - p;
                bolt.Box((p + next) * 0.5f, new Vector3(0.22f, d.magnitude + 0.1f, 0.22f), Quaternion.FromToRotation(Vector3.up, d), 0);
                p = next;
            }
            var boltObject = new GameObject("Raio");
            boltObject.transform.SetParent(lightObject.transform, false);
            boltObject.AddComponent<MeshFilter>().sharedMesh = SaveMesh(bolt.ToMesh("ZeusLightningBolt", out _), "ZeusLightningBolt");
            var boltRenderer = boltObject.AddComponent<MeshRenderer>();
            boltRenderer.sharedMaterial = LoadOrCreateMaterial("Lightning", Shader.Find("Universal Render Pipeline/Unlit"),
                m => m.SetColor("_BaseColor", new Color(3f, 3.2f, 4f)));
            boltRenderer.shadowCastingMode = ShadowCastingMode.Off;
            var lightning = lightObject.AddComponent<LightningFlash>();
            var so = new SerializedObject(lightning);
            so.FindProperty("bolt").objectReferenceValue = boltRenderer;
            so.FindProperty("boltRadius").floatValue = 36f;
            so.ApplyModifiedPropertiesWithoutUndo();

            // Local grade: darker, colder and greyer as the camera nears the mountain (the sky stays global).
            var volumeObject = new GameObject("Clima da Tempestade (Volume Local)");
            volumeObject.transform.SetParent(group, false);
            volumeObject.transform.position = center + Vector3.up * 6f;
            var box = volumeObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(110f, 70f, 80f);
            var volume = volumeObject.AddComponent<Volume>();
            volume.isGlobal = false;
            volume.blendDistance = 45f;
            volume.priority = 20f;
            volume.sharedProfile = StormProfile();
        }

        private static VolumeProfile StormProfile()
        {
            string path = Root + "/Greece Storm Post Processing.asset";
            var existing = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (existing != null) return existing;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            var grade = profile.Add<UnityEngine.Rendering.Universal.ColorAdjustments>();
            grade.postExposure.Override(-0.7f);
            grade.contrast.Override(12f);
            grade.saturation.Override(-32f);
            grade.colorFilter.Override(new Color(0.8f, 0.85f, 0.98f));
            profile.Add<UnityEngine.Rendering.Universal.Vignette>().intensity.Override(0.28f);
            foreach (var component in profile.components)
            {
                component.name = component.GetType().Name;
                AssetDatabase.AddObjectToAsset(component, profile);
            }
            EditorUtility.SetDirty(profile);
            return profile;
        }

        // ---------------------------------------------------------------- helpers

        private static Material ParticleMaterial(string name, Texture2D texture) =>
            LoadOrCreateMaterial(name, Shader.Find("Atlas/Mesopotamia/Soft Particle"), m =>
            {
                m.SetTexture("_BaseMap", texture);
                m.SetFloat("_Additive", 0f);
                m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                m.renderQueue = (int)RenderQueue.Transparent;
            });

        private static ParticleSystem Particles(string name, Transform parent, Vector3 position, Material material, int maxParticles, float duration)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            var main = ps.main;
            main.duration = duration; // prewarm simulates one cycle: with duration = lifetime it starts full
            main.loop = true;
            main.prewarm = true;
            main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = maxParticles;
            main.gravityModifier = 0f;
            return ps;
        }

        private static Gradient Fade(Color start, Color end, float fadeIn = 0.15f, float fadeOut = 0.7f, float peak = 1f)
        {
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(start, 0f), new GradientColorKey(end, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(peak, fadeIn), new GradientAlphaKey(peak, fadeOut), new GradientAlphaKey(0f, 1f) });
            return g;
        }

        // ---------------------------------------------------------------- effects

        /// <summary>Flocks over the Acropolis and the plain, gulls over Piraeus, a big bird of prey over the Taygetus.</summary>
        private static void Birds(Transform root, Material material)
        {
            var group = Group("Pássaros", root);
            var flocks = new (Vector2 center, float height, float radius, float size, Color color, int count, string name)[]
            {
                (AcroCenter, 45f, 55f, 1.1f, new Color(0.14f, 0.12f, 0.11f, 0.95f), 40, "Bando"),
                (V(10f, -60f), 30f, 60f, 1f, new Color(0.14f, 0.12f, 0.11f, 0.95f), 40, "Bando"),
                (V(-130f, -12f), 14f, 32f, 1.2f, new Color(0.95f, 0.95f, 0.93f, 0.95f), 26, "Gaivotas"),
                (V(-190f, -160f), 75f, 45f, 2.6f, new Color(0.2f, 0.16f, 0.12f, 0.95f), 3, "Águia"),
            };
            foreach (var f in flocks)
            {
                var ps = Particles(f.name, group, new Vector3(f.center.x, GroundY + f.height, f.center.y), material, f.count, 32f);
                var main = ps.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(24f, 32f);
                main.startSpeed = 0f;
                main.startSize = new ParticleSystem.MinMaxCurve(f.size * 0.8f, f.size * 1.25f);
                main.startRotation = new ParticleSystem.MinMaxCurve(-0.15f, 0.15f);
                main.startColor = f.color;
                var emission = ps.emission;
                emission.rateOverTime = f.count / 40f;
                var shape = ps.shape;
                shape.enabled = true;
                shape.shapeType = ParticleSystemShapeType.Circle;
                shape.radius = f.radius;
                shape.rotation = new Vector3(90f, 0f, 0f);
                var vel = ps.velocityOverLifetime;
                vel.enabled = true;
                vel.space = ParticleSystemSimulationSpace.World;
                vel.x = new ParticleSystem.MinMaxCurve(-3f, 3f);
                vel.y = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f);
                vel.z = new ParticleSystem.MinMaxCurve(-3f, 3f);
                var noise = ps.noise;
                noise.enabled = true;
                noise.strength = 4f;
                noise.frequency = 0.03f;
                noise.scrollSpeed = 0.05f;
                var sheet = ps.textureSheetAnimation;
                sheet.enabled = true;
                sheet.numTilesX = 2;
                sheet.numTilesY = 1;
                sheet.cycleCount = f.count < 5 ? 14 : 56; // the eagle glides, beating its wings slowly
                var color = ps.colorOverLifetime;
                color.enabled = true;
                color.color = Fade(Color.white, Color.white, 0.05f, 0.95f);
            }
        }

        /// <summary>Smoke from the potters' kilns, the altars, the mess hall and the farmhouses.</summary>
        private static void Smoke(Transform root, Material material)
        {
            var group = Group("Fumaça", root);
            var wind = new Vector3(0.8f, 0f, 0.35f);
            var sources = new System.Collections.Generic.List<(Vector3 position, float size, float opacity)>
            {
                (Ground(V(-50f, 239f)) + Vector3.up * 2.2f, 1f, 0.6f),                                 // kilns
                (Ground(V(-60f, 228f)) + Vector3.up * 2.2f, 1f, 0.6f),
                (new Vector3(52f, GroundY + AcroHeight + 1.5f, 181f), 0.5f, 0.35f),                     // altar of Athena
                (Ground(ArtemisCenter + V(17f, 0f)) + Vector3.up * 1.5f, 0.5f, 0.35f),                  // altar of Artemis
                (Ground(MessHallCenter + V(6f, 0f)) + Vector3.up * 5.6f, 1f, 0.45f),                    // mess hall hearth
            };
            foreach (var farm in Farmsteads) sources.Add((Ground(farm.p) + Vector3.up * 4.4f, 0.8f, 0.4f));
            foreach (var (position, size, opacity) in sources)
            {
                var ps = Particles("Fumaça", group, position, material, 70, 12f);
                var main = ps.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(7f, 11f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1f);
                main.startSize = new ParticleSystem.MinMaxCurve(size * 0.7f, size * 1.2f);
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.startColor = new Color(0.88f, 0.86f, 0.84f);
                var emission = ps.emission;
                emission.rateOverTime = 2.5f;
                var shape = ps.shape;
                shape.enabled = true;
                shape.shapeType = ParticleSystemShapeType.Cone;
                shape.radius = 0.25f;
                shape.angle = 5f;
                shape.rotation = new Vector3(-90f, 0f, 0f);
                var grow = ps.sizeOverLifetime;
                grow.enabled = true;
                grow.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 5f));
                var vel = ps.velocityOverLifetime;
                vel.enabled = true;
                vel.space = ParticleSystemSimulationSpace.World;
                vel.x = wind.x * 0.6f;
                vel.y = 0f;
                vel.z = wind.z * 0.6f;
                var noise = ps.noise;
                noise.enabled = true;
                noise.strength = 0.3f;
                noise.frequency = 0.15f;
                var color = ps.colorOverLifetime;
                color.enabled = true;
                color.color = Fade(Color.white, new Color(0.95f, 0.93f, 0.9f), 0.1f, 0.45f, opacity);
            }
        }

        /// <summary>Warm specks drifting in the sunlight over the olive groves and fields near the roads.</summary>
        private static void Pollen(Transform root, Material material)
        {
            var group = Group("Pólen", root);
            foreach (var r in new[] { OliveGroves[0], OliveGroves[1], OliveGroves[3], Vineyards[0], WheatFields[0], WheatFields[2] })
            {
                var ps = Particles("Pólen", group, Ground(r.center) + Vector3.up * 2f, material, 160, 10f);
                var main = ps.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(7f, 10f);
                main.startSpeed = 0f;
                main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.11f);
                main.startColor = new Color(1f, 0.95f, 0.75f, 0.8f);
                var emission = ps.emission;
                emission.rateOverTime = 14f;
                var shape = ps.shape;
                shape.enabled = true;
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = new Vector3(r.width, 3f, r.height);
                var vel = ps.velocityOverLifetime;
                vel.enabled = true;
                vel.space = ParticleSystemSimulationSpace.World;
                vel.x = 0.25f;
                vel.y = 0.05f;
                vel.z = 0.1f;
                var noise = ps.noise;
                noise.enabled = true;
                noise.strength = 0.5f;
                noise.frequency = 0.4f;
                noise.scrollSpeed = 0.2f;
                var color = ps.colorOverLifetime;
                color.enabled = true;
                color.color = Fade(Color.white, Color.white, 0.2f, 0.75f, 0.7f);
            }
        }

        // ---------------------------------------------------------------- limestone texture

        /// <summary>Pale grey limestone with darker cracks and warm stains; tiles seamlessly.</summary>
        private static Texture2D LimestoneTexture()
        {
            const int size = 512;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true, false);
            var pixels = new Color[size * size];
            var light = new Color(0.7f, 0.68f, 0.63f);
            var dark = new Color(0.47f, 0.45f, 0.42f);
            var stain = new Color(0.66f, 0.55f, 0.4f);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size, v = (y + 0.5f) / size;
                float n = Fbm(u, v, 4, 5, 11);
                float crack = Mathf.Abs(Fbm(u, v, 6, 3, 23) - 0.5f);
                float stains = Mathf.SmoothStep(0.55f, 0.75f, Fbm(u, v, 3, 3, 37));
                float grain = PeriodicNoise(u * 128f, v * 128f, 128, 51);
                Color c = Color.Lerp(dark, light, Mathf.SmoothStep(0.25f, 0.75f, n));
                c = Color.Lerp(c, stain, stains * 0.35f);
                if (crack < 0.012f) c *= 0.8f;
                else if (crack < 0.022f) c *= 0.92f;
                pixels[y * size + x] = c * (0.92f + 0.14f * grain);
            }
            texture.SetPixels(pixels);
            texture.Apply();
            return texture;
        }

        private static float Fbm(float u, float v, int basePeriod, int octaves, int seed)
        {
            float sum = 0f, amplitude = 0.5f, total = 0f;
            int period = basePeriod;
            for (int i = 0; i < octaves; i++)
            {
                sum += PeriodicNoise(u * period, v * period, period, seed + i * 17) * amplitude;
                total += amplitude;
                amplitude *= 0.5f;
                period *= 2;
            }
            return sum / total;
        }

        /// <summary>Smooth value noise that repeats every <paramref name="period"/> units.</summary>
        private static float PeriodicNoise(float x, float y, int period, int seed)
        {
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float fx = x - x0, fy = y - y0;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            float Corner(int cx, int cy) => Hash(((cx % period) + period) % period, ((cy % period) + period) % period, seed);
            float a = Mathf.Lerp(Corner(x0, y0), Corner(x0 + 1, y0), fx);
            float b = Mathf.Lerp(Corner(x0, y0 + 1), Corner(x0 + 1, y0 + 1), fx);
            return Mathf.Lerp(a, b, fy);
        }

        private static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 2147483647);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xFFFFFF) / 16777215f;
            }
        }
    }
}
