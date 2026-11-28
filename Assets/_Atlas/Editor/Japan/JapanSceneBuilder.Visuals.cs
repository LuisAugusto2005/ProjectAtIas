using System;
using Atlas.EditorTools.Mesopotamia;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using MeshBuilder = Atlas.EditorTools.Greece.MeshBuilder;

namespace Atlas.EditorTools.Japan
{
    /// <summary>
    /// Particles that bring the level to life: drifting cherry petals, birds, chimney and incense smoke, and the
    /// storm over Susanoo's island (dark clouds, rain, sea spray, lightning). Uses the soft particle shader and the
    /// particle textures of the Mesopotamia level.
    /// </summary>
    public static partial class JapanSceneBuilder
    {
        private const string SharedParticleFolder = "Assets/_Atlas/Environment/Mesopotamia/Textures";

        private static void BuildVisuals(Transform parent)
        {
            var root = Group("Partículas", parent);
            if (Shader.Find("Atlas/Mesopotamia/Soft Particle") == null)
            {
                Debug.LogWarning("[Japan] Soft particle shader not found; particles skipped.");
                return;
            }
            var dot = AssetDatabase.LoadAssetAtPath<Texture2D>($"{SharedParticleFolder}/Particle Dot.png");
            var smoke = AssetDatabase.LoadAssetAtPath<Texture2D>($"{SharedParticleFolder}/Particle Smoke.png");
            var bird = AssetDatabase.LoadAssetAtPath<Texture2D>($"{SharedParticleFolder}/Particle Bird.png");
            var petal = MesopotamiaTextures.GetOrCreate($"{TextureFolder}/Particle Petal.png", PetalTexture, particle: true);
            var streak = MesopotamiaTextures.GetOrCreate($"{TextureFolder}/Particle Rain.png", RainTexture, particle: true);

            var petalMat = ParticleMaterial("Particle Petal", petal, false);
            var smokeMat = ParticleMaterial("Particle Smoke", smoke, false);
            var birdMat = ParticleMaterial("Particle Bird", bird, false);
            var rainMat = ParticleMaterial("Particle Rain", streak, false);
            var sprayMat = ParticleMaterial("Particle Spray", dot, false);

            Petals(root, petalMat);
            Birds(root, birdMat);
            Smoke(root, smokeMat);
            Storm(root, ParticleMaterial("Particle Storm Cloud", dot, false), rainMat, sprayMat);
        }

        // ---------------------------------------------------------------- textures (white with alpha; colour comes from the particle)

        private static Texture2D PetalTexture() => PaintAlpha(64, 64, (u, v) =>
        {
            // Rounded petal with the little notch at its tip.
            float x = (u - 0.5f) * 2f, y = (v - 0.5f) * 2f;
            float body = 1f - Mathf.Clamp01((x * x / 0.42f + (y + 0.15f) * (y + 0.15f) / 0.75f - 0.6f) * 4f);
            float notch = Mathf.Clamp01((Mathf.Abs(x) * 2.2f - (y - 0.62f)) * 6f);
            return Mathf.Clamp01(body) * (y > 0.45f ? notch : 1f);
        });

        private static Texture2D RainTexture() => PaintAlpha(16, 64, (u, v) =>
        {
            float across = 1f - Mathf.Abs(u - 0.5f) * 2f;
            return Mathf.Pow(Mathf.Clamp01(across), 3f) * Mathf.Sin(v * Mathf.PI);
        });

        private static Texture2D PaintAlpha(int width, int height, Func<float, float, float> alpha)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, true, false);
            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                pixels[y * width + x] = new Color(1f, 1f, 1f, alpha((x + 0.5f) / width, (y + 0.5f) / height));
            texture.SetPixels(pixels);
            texture.Apply();
            return texture;
        }

        // ---------------------------------------------------------------- helpers

        private static Material ParticleMaterial(string name, Texture2D texture, bool additive) =>
            LoadOrCreateMaterial(name, Shader.Find("Atlas/Mesopotamia/Soft Particle"), m =>
            {
                m.SetTexture("_BaseMap", texture);
                m.SetFloat("_Additive", additive ? 1f : 0f);
                m.SetFloat("_SrcBlend", (float)(additive ? BlendMode.One : BlendMode.SrcAlpha));
                m.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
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

        private static void BoxShape(ParticleSystem ps, Vector3 size)
        {
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = size;
        }

        private static void Drift(ParticleSystem ps, Vector3 velocity, float noise, float frequency)
        {
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = velocity.x;
            vel.y = velocity.y;
            vel.z = velocity.z;
            if (noise <= 0f) return;
            var n = ps.noise;
            n.enabled = true;
            n.strength = noise;
            n.frequency = frequency;
            n.scrollSpeed = 0.3f;
        }

        // ---------------------------------------------------------------- effects

        /// <summary>Cherry petals drifting down over the places with the most cherry trees.</summary>
        private static void Petals(Transform root, Material material)
        {
            var group = Group("Pétalas de Cerejeira", root);
            var wind = new Vector3(0.7f, -0.45f, 0.3f);
            foreach (var (center, size, rate) in new[]
                     {
                         (V(Spawn.x, Spawn.z), new Vector3(48f, 4f, 48f), 26f), (V(0f, 24f), new Vector3(20f, 4f, 30f), 10f),
                         (V(-35f, 5f), new Vector3(36f, 4f, 22f), 12f), (ShrineCenter, new Vector3(46f, 4f, 46f), 14f),
                         (TempleCenter, new Vector3(76f, 4f, 60f), 12f), (TeaGarden.center, new Vector3(44f, 4f, 38f), 10f),
                         (CastleCenter + V(0f, -42f), new Vector3(70f, 4f, 16f), 10f),
                     })
            {
                var ps = Particles("Pétalas", group, Ground(center) + Vector3.up * 6.5f, material, 400, 12f);
                var main = ps.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(9f, 12f);
                main.startSpeed = 0f;
                main.startSize = new ParticleSystem.MinMaxCurve(0.09f, 0.16f);
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.8f, 0.87f), new Color(1f, 0.9f, 0.94f));
                var emission = ps.emission;
                emission.rateOverTime = rate;
                BoxShape(ps, size);
                Drift(ps, wind, 0.6f, 0.5f);
                var rotation = ps.rotationOverLifetime;
                rotation.enabled = true;
                rotation.z = new ParticleSystem.MinMaxCurve(-2.5f, 2.5f);
                var color = ps.colorOverLifetime;
                color.enabled = true;
                color.color = Fade(Color.white, Color.white, 0.08f, 0.85f);
            }
        }

        private static void Birds(Transform root, Material material)
        {
            var group = Group("Pássaros", root);
            foreach (var (center, height, radius) in new[] { (CastleCenter, 48f, 60f), (V(115f, -110f), 30f, 55f), (V(-140f, -90f), 26f, 50f) })
            {
                var ps = Particles("Bando", group, new Vector3(center.x, GroundY + height, center.y), material, 40, 32f);
                var main = ps.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(24f, 32f);
                main.startSpeed = 0f;
                main.startSize = new ParticleSystem.MinMaxCurve(0.9f, 1.4f);
                main.startRotation = new ParticleSystem.MinMaxCurve(-0.15f, 0.15f);
                main.startColor = new Color(0.14f, 0.12f, 0.11f, 0.95f);
                var emission = ps.emission;
                emission.rateOverTime = 0.8f;
                var shape = ps.shape;
                shape.enabled = true;
                shape.shapeType = ParticleSystemShapeType.Circle;
                shape.radius = radius;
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
                sheet.cycleCount = 56;
                var color = ps.colorOverLifetime;
                color.enabled = true;
                color.color = Fade(Color.white, Color.white, 0.05f, 0.95f);
            }
        }

        /// <summary>Smoke from the forge chimney, a few farmhouse and fishermen's hearths, and the temple incense.</summary>
        private static void Smoke(Transform root, Material material)
        {
            var group = Group("Fumaça", root);
            var wind = new Vector3(0.8f, 0f, 0.35f);
            var sources = new[]
            {
                (Ground(V(StreetX(ForgeZ) + 12.5f, ForgeZ + 2.3f)) + Vector3.up * 5.2f, 1.2f, 0.75f),     // forge chimney
                (Ground(VillageCenter + V(-17f, 15f)) + Vector3.up * 7f, 1f, 0.45f),
                (Ground(VillageCenter + V(15f, -15f)) + Vector3.up * 7f, 1f, 0.45f),
                (Ground(VillageCenter + V(20f, -1f)) + Vector3.up * 7f, 1f, 0.45f),
                (Ground(HarborCenter + V(-6f, 14f)) + Vector3.up * 4f, 0.8f, 0.4f),
                (Ground(TempleCenter + V(1f, 0f)) + Vector3.up * 1.4f, 0.35f, 0.3f),            // incense
            };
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
                Drift(ps, wind * 0.6f, 0.3f, 0.15f);
                var color = ps.colorOverLifetime;
                color.enabled = true;
                color.color = Fade(Color.white, new Color(0.95f, 0.93f, 0.9f), 0.1f, 0.45f, opacity);
            }
        }

        /// <summary>The never-ending storm over Susanoo's island.</summary>
        private static void Storm(Transform root, Material cloud, Material rain, Material spray)
        {
            var group = Group("Tempestade de Susanoo", root);
            float top = GroundY + IslandTop;
            var center = new Vector3(IslandCenter.x, top, IslandCenter.y);

            // Soft round puffs (the dot texture fades to nothing at its edges), many and translucent, so the mass
            // reads as a storm cloud instead of a stack of squares.
            var clouds = Particles("Nuvens de Tempestade", group, center + Vector3.up * 36f, cloud, 260, 24f);
            var main = clouds.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(18f, 24f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(30f, 52f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.3f, 0.32f, 0.38f), new Color(0.44f, 0.46f, 0.52f));
            var emission = clouds.emission;
            emission.rateOverTime = 11f;
            var shape = clouds.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 55f;
            shape.rotation = new Vector3(90f, 0f, 0f);
            var orbit = clouds.velocityOverLifetime;
            orbit.enabled = true;
            orbit.space = ParticleSystemSimulationSpace.Local;
            orbit.orbitalY = 0.05f; // slow swirl around the island
            // x, y and z must share one curve mode, or Unity logs "Particle Velocity curves must all be in the same mode"
            // every few seconds: y is a range, so x and z are zero ranges.
            orbit.x = new ParticleSystem.MinMaxCurve(0f, 0f);
            orbit.y = new ParticleSystem.MinMaxCurve(-0.2f, 0.4f);
            orbit.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            var color = clouds.colorOverLifetime;
            color.enabled = true;
            color.color = Fade(Color.white, Color.white, 0.2f, 0.75f, 0.6f);

            var drops = Particles("Chuva", group, center + Vector3.up * 30f, rain, 1400, 2.5f);
            main = drops.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.8f, 2.4f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.1f);
            main.startColor = new Color(0.78f, 0.84f, 0.92f, 0.55f);
            emission = drops.emission;
            emission.rateOverTime = 520f;
            BoxShape(drops, new Vector3(80f, 1f, 80f));
            Drift(drops, new Vector3(3f, -19f, 1f), 0f, 0f);
            var renderer = drops.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = 0.06f;
            renderer.lengthScale = 2f;

            var foam = Particles("Espuma do Mar", group, new Vector3(IslandCenter.x, SeaLevel + 0.4f, IslandCenter.y), spray, 160, 4f);
            main = foam.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.5f, 4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 2f);
            main.startSize = new ParticleSystem.MinMaxCurve(2.5f, 6f);
            main.startColor = new Color(0.92f, 0.95f, 0.97f, 0.7f);
            emission = foam.emission;
            emission.rateOverTime = 30f;
            shape = foam.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = IslandFoot - 2f;
            shape.radiusThickness = 0.05f;
            shape.rotation = new Vector3(90f, 0f, 0f);
            Drift(foam, new Vector3(0f, 0.6f, 0f), 0.8f, 0.4f);
            color = foam.colorOverLifetime;
            color.enabled = true;
            color.color = Fade(Color.white, Color.white, 0.1f, 0.4f, 0.75f);

            // Lightning: a point light high over the island plus a jagged bolt shown during the flashes.
            var lightObject = new GameObject("Relâmpago");
            lightObject.transform.SetParent(group, false);
            lightObject.transform.position = center + Vector3.up * 30f;
            var flash = lightObject.AddComponent<Light>();
            flash.type = LightType.Point;
            flash.range = 220f;
            flash.color = new Color(0.82f, 0.88f, 1f);
            flash.intensity = 0f;
            flash.shadows = LightShadows.None;
            var bolt = new MeshBuilder();
            var rng = new System.Random(9);
            Vector3 p = Vector3.zero;
            for (int i = 0; i < 9; i++)
            {
                Vector3 next = p + new Vector3(JapanArchitecture.Range(rng, -2.5f, 2.5f), -3.6f, JapanArchitecture.Range(rng, -2.5f, 2.5f));
                Vector3 d = next - p;
                bolt.Box((p + next) * 0.5f, new Vector3(0.22f, d.magnitude + 0.1f, 0.22f), Quaternion.FromToRotation(Vector3.up, d), 0);
                p = next;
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

            // Local post-processing: darker, colder and greyer as the camera nears the island (the sky stays global).
            var volumeObject = new GameObject("Clima da Tempestade (Volume Local)");
            volumeObject.transform.SetParent(group, false);
            volumeObject.transform.position = new Vector3(IslandCenter.x - 10f, top - 6f, IslandCenter.y);
            var box = volumeObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(120f, 90f, 110f);
            var volume = volumeObject.AddComponent<UnityEngine.Rendering.Volume>();
            volume.isGlobal = false;
            volume.blendDistance = 55f;
            volume.priority = 20f;
            volume.sharedProfile = StormProfile();
        }

        private static VolumeProfile StormProfile()
        {
            string path = Root + "/Japan Storm Post Processing.asset";
            var existing = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (existing != null) return existing;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            var color = profile.Add<UnityEngine.Rendering.Universal.ColorAdjustments>();
            color.postExposure.Override(-0.9f);
            color.contrast.Override(14f);
            color.saturation.Override(-38f);
            color.colorFilter.Override(new Color(0.78f, 0.84f, 0.96f));
            profile.Add<UnityEngine.Rendering.Universal.Vignette>().intensity.Override(0.32f);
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
