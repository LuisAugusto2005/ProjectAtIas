using System;
using Atlas.EditorTools.Mesopotamia;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Atlas.EditorTools.Brazil
{
    /// <summary>
    /// Particles that bring the forest to life (macaws and parakeets over the canopy, blue butterflies, smoke and
    /// flames, the spray of the waterfall, falling leaves, specks of light) and the crater's night sky (stars, the
    /// moon's halo, fireflies, clouds). Uses the soft particle shader and textures of the Mesopotamia level.
    /// </summary>
    public static partial class BrazilSceneBuilder
    {
        private static Material birdMaterial, dotMaterial, glowMaterial, smokeMaterial;

        private static void BuildVisuals(Transform parent)
        {
            var root = Group("Partículas", parent);
            if (Shader.Find("Atlas/Mesopotamia/Soft Particle") == null)
            {
                Debug.LogWarning("[Brazil] Soft particle shader not found; particles skipped.");
                return;
            }
            EnsureParticleMaterials();
            var butterfly = ParticleMaterial("Particle Butterfly", MesopotamiaTextures.GetOrCreate($"{TextureFolder}/Particle Butterfly.png", ButterflyTexture, particle: true), false);
            var leaf = ParticleMaterial("Particle Leaf", MesopotamiaTextures.GetOrCreate($"{TextureFolder}/Particle Leaf.png", LeafTexture, particle: true), false);

            Birds(root);
            Butterflies(root, butterfly);
            Smoke(root);
            Flames(root);
            Spray(root);
            FallingLeaves(root, leaf);
            Motes(root);
        }

        private static void EnsureParticleMaterials()
        {
            if (birdMaterial != null && dotMaterial != null) return;
            var dot = AssetDatabase.LoadAssetAtPath<Texture2D>($"{SharedTextureFolder}/Particle Dot.png");
            birdMaterial = ParticleMaterial("Particle Bird", AssetDatabase.LoadAssetAtPath<Texture2D>($"{SharedTextureFolder}/Particle Bird.png"), false);
            smokeMaterial = ParticleMaterial("Particle Smoke", AssetDatabase.LoadAssetAtPath<Texture2D>($"{SharedTextureFolder}/Particle Smoke.png"), false);
            dotMaterial = ParticleMaterial("Particle Mist", dot, false);
            glowMaterial = ParticleMaterial("Particle Glow", dot, true);
        }

        // ---------------------------------------------------------------- textures (white with alpha; colour comes from the particle)

        /// <summary>Two frames side by side: wings open and wings half closed.</summary>
        private static Texture2D ButterflyTexture() => PaintAlpha(128, 64, (u, v) =>
        {
            float frame = u < 0.5f ? 0f : 1f, x = (u - frame * 0.5f) * 4f - 1f, y = v * 2f - 1f;
            float open = frame < 0.5f ? 1f : 0.45f;
            float ax = Mathf.Abs(x) / open;
            float upper = 1f - Mathf.Clamp01(((ax - 0.45f) * (ax - 0.45f) / 0.2f + (y - 0.25f) * (y - 0.25f) / 0.35f - 0.6f) * 3f);
            float lower = 1f - Mathf.Clamp01(((ax - 0.3f) * (ax - 0.3f) / 0.1f + (y + 0.35f) * (y + 0.35f) / 0.18f - 0.6f) * 3f);
            float body = Mathf.Abs(x) < 0.05f && Mathf.Abs(y) < 0.6f ? 1f : 0f;
            return Mathf.Clamp01(Mathf.Max(Mathf.Max(upper, lower) * (ax > 0.06f ? 1f : 0f), body));
        });

        private static Texture2D LeafTexture() => PaintAlpha(64, 64, (u, v) =>
        {
            float x = (u - 0.5f) * 2f, y = (v - 0.5f) * 2f;
            float body = 1f - Mathf.Clamp01((x * x / 0.18f + y * y / 0.8f - 0.55f) * 4f);
            return Mathf.Clamp01(body);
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

        private static void Shape(ParticleSystem ps, ParticleSystemShapeType type, Vector3 scale, float radius = 1f)
        {
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = type;
            shape.scale = scale;
            shape.radius = radius;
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

        private static void Flock(Transform group, string name, Vector2 center, float height, float radius, Color a, Color b, float size, int count)
        {
            var ps = Particles(name, group, new Vector3(center.x, GroundY + height, center.y), birdMaterial, count, 30f);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(22f, 30f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.8f, size * 1.2f);
            main.startRotation = new ParticleSystem.MinMaxCurve(-0.15f, 0.15f);
            main.startColor = new ParticleSystem.MinMaxGradient(a, b);
            var emission = ps.emission;
            emission.rateOverTime = count / 30f;
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = radius;
            shape.rotation = new Vector3(90f, 0f, 0f);
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-3.5f, 3.5f);
            vel.y = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f);
            vel.z = new ParticleSystem.MinMaxCurve(-3.5f, 3.5f);
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 4f;
            noise.frequency = 0.03f;
            noise.scrollSpeed = 0.05f;
            var sheet = ps.textureSheetAnimation;
            sheet.enabled = true;
            sheet.numTilesX = 2;
            sheet.numTilesY = 1;
            sheet.cycleCount = 60;
            var color = ps.colorOverLifetime;
            color.enabled = true;
            color.color = Fade(Color.white, Color.white, 0.05f, 0.95f);
        }

        // ---------------------------------------------------------------- effects

        /// <summary>Red and blue-and-yellow macaws over the canopy, green parakeets round the village and the field.</summary>
        private static void Birds(Transform root)
        {
            var group = Group("Araras e Periquitos", root);
            Flock(group, "Araras-Vermelhas", V(-40f, 40f), 34f, 60f, new Color(0.85f, 0.12f, 0.08f), new Color(0.95f, 0.3f, 0.1f), 1.4f, 14);
            Flock(group, "Araras-Canindé", V(60f, -20f), 36f, 55f, new Color(0.15f, 0.4f, 0.9f), new Color(0.95f, 0.78f, 0.15f), 1.4f, 12);
            Flock(group, "Araras-Vermelhas", V(-110f, 170f), 40f, 50f, new Color(0.85f, 0.12f, 0.08f), new Color(0.2f, 0.4f, 0.9f), 1.4f, 10);
            Flock(group, "Periquitos", VillageCenter + V(30f, 0f), 22f, 45f, new Color(0.3f, 0.75f, 0.2f), new Color(0.55f, 0.9f, 0.25f), 0.8f, 26);
            Flock(group, "Periquitos", RocaCenter, 18f, 30f, new Color(0.3f, 0.75f, 0.2f), new Color(0.55f, 0.9f, 0.25f), 0.8f, 18);
        }

        /// <summary>Blue butterflies flitting low in the clearings and by the water.</summary>
        private static void Butterflies(Transform root, Material material)
        {
            var group = Group("Borboletas", root);
            foreach (var (center, size) in new[]
                     {
                         (V(Spawn.x, Spawn.z), new Vector3(30f, 2f, 30f)), (VillageCenter + V(0f, -32f), new Vector3(40f, 2f, 18f)), (RocaCenter, new Vector3(50f, 2f, 50f)),
                         (FallsPool + V(6f, -12f), new Vector3(24f, 2f, 18f)), (FishingCamp, new Vector3(20f, 2f, 20f)), (GroveCenter, new Vector3(28f, 2f, 28f)),
                     })
            {
                var ps = Particles("Borboletas", group, Ground(center) + Vector3.up * 1.6f, material, 30, 14f);
                var main = ps.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(10f, 14f);
                main.startSpeed = 0f;
                main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.22f);
                main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.2f, 0.5f, 1f), new Color(0.35f, 0.75f, 1f));
                var emission = ps.emission;
                emission.rateOverTime = 2f;
                Shape(ps, ParticleSystemShapeType.Box, size);
                Drift(ps, new Vector3(0.2f, 0f, 0.1f), 1.2f, 0.4f);
                var sheet = ps.textureSheetAnimation;
                sheet.enabled = true;
                sheet.numTilesX = 2;
                sheet.numTilesY = 1;
                sheet.cycleCount = 90;
                var color = ps.colorOverLifetime;
                color.enabled = true;
                color.color = Fade(Color.white, Color.white, 0.1f, 0.85f);
            }
        }

        /// <summary>Smoke from the plaza fire, from the malocas (their fires smoke out through the thatch), the flour oven and the moquéms.</summary>
        private static void Smoke(Transform root)
        {
            var group = Group("Fumaça", root);
            var sources = new System.Collections.Generic.List<(Vector3 position, float size, float opacity)>
            {
                (Ground(VillageCenter) + Vector3.up * 0.8f, 1f, 0.55f),
                (Ground(AroundPlaza(232f, 11f)) + Vector3.up * 0.9f, 0.7f, 0.45f),
                (Ground(FlourHouseSpot) + Vector3.up * 3.2f, 1f, 0.5f),
                (Ground(FishingCamp + V(4f, -4f)) + Vector3.up * 0.9f, 0.7f, 0.45f),
                (Ground(ElderSpot) + Vector3.up * 0.5f, 0.5f, 0.4f),
            };
            foreach (float a in MalocaAngles) sources.Add((Ground(AroundPlaza(a, MalocaRing)) + Vector3.up * (MalocaHeight + 0.2f), 1.1f, 0.3f));
            foreach (var (position, size, opacity) in sources)
            {
                var ps = Particles("Fumaça", group, position, smokeMaterial, 70, 12f);
                var main = ps.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(7f, 11f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1f);
                main.startSize = new ParticleSystem.MinMaxCurve(size * 0.7f, size * 1.2f);
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.startColor = new Color(0.86f, 0.86f, 0.84f);
                var emission = ps.emission;
                emission.rateOverTime = 2.5f;
                var shape = ps.shape;
                shape.enabled = true;
                shape.shapeType = ParticleSystemShapeType.Cone;
                shape.radius = 0.3f;
                shape.angle = 6f;
                shape.rotation = new Vector3(-90f, 0f, 0f);
                var grow = ps.sizeOverLifetime;
                grow.enabled = true;
                grow.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 5f));
                Drift(ps, new Vector3(0.4f, 0f, -0.25f), 0.3f, 0.15f);
                var color = ps.colorOverLifetime;
                color.enabled = true;
                color.color = Fade(Color.white, new Color(0.95f, 0.94f, 0.92f), 0.1f, 0.45f, opacity);
            }
        }

        private static void Flames(Transform root)
        {
            var group = Group("Fogo", root);
            foreach (var (p, size) in new[] { (VillageCenter, 1.2f), (ElderSpot, 0.5f), (ShamanSpot + V(0f, -1.6f), 0.45f), (FishingCamp + V(1f, -6.5f), 0.55f) })
            {
                var ps = Particles("Chamas", group, Ground(p) + Vector3.up * 0.15f, glowMaterial, 50, 1.2f);
                var main = ps.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.1f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.3f);
                main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size * 1.1f);
                main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.55f, 0.15f), new Color(1f, 0.8f, 0.3f));
                var emission = ps.emission;
                emission.rateOverTime = 30f * size;
                var shape = ps.shape;
                shape.enabled = true;
                shape.shapeType = ParticleSystemShapeType.Cone;
                shape.radius = size * 0.5f;
                shape.angle = 8f;
                shape.rotation = new Vector3(-90f, 0f, 0f);
                var grow = ps.sizeOverLifetime;
                grow.enabled = true;
                grow.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));
                var color = ps.colorOverLifetime;
                color.enabled = true;
                color.color = Fade(Color.white, new Color(1f, 0.35f, 0.1f), 0.1f, 0.5f, 0.9f);
            }
        }

        /// <summary>Spray rising where the waterfall hits the pool.</summary>
        private static void Spray(Transform root)
        {
            var group = Group("Névoa da Cachoeira", root);
            var ps = Particles("Névoa", group, new Vector3(FallsPool.x - 2f, WaterLevel + 0.3f, FallsCliffZ0 - 1.5f), dotMaterial, 200, 4f);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.5f, 4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 2.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(2f, 5f);
            main.startColor = new Color(0.92f, 0.95f, 0.97f, 0.6f);
            var emission = ps.emission;
            emission.rateOverTime = 45f;
            Shape(ps, ParticleSystemShapeType.Box, new Vector3(9f, 0.5f, 3f));
            Drift(ps, new Vector3(0f, 0.8f, -0.4f), 0.8f, 0.4f);
            var color = ps.colorOverLifetime;
            color.enabled = true;
            color.color = Fade(Color.white, Color.white, 0.1f, 0.4f, 0.7f);
        }

        private static void FallingLeaves(Transform root, Material material)
        {
            var group = Group("Folhas Caindo", root);
            foreach (var center in new[] { V(-30f, 30f), V(40f, 20f), V(40f, -60f), V(-60f, -20f), V(-100f, 140f), V(90f, -110f), V(-40f, 190f), V(150f, 60f) })
            {
                var ps = Particles("Folhas", group, Ground(center) + Vector3.up * 14f, material, 80, 14f);
                var main = ps.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(10f, 14f);
                main.startSpeed = 0f;
                main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.22f);
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.45f, 0.6f, 0.2f), new Color(0.8f, 0.65f, 0.25f));
                var emission = ps.emission;
                emission.rateOverTime = 5f;
                Shape(ps, ParticleSystemShapeType.Box, new Vector3(50f, 4f, 50f));
                Drift(ps, new Vector3(0.3f, -1f, 0.15f), 0.6f, 0.5f);
                var rotation = ps.rotationOverLifetime;
                rotation.enabled = true;
                rotation.z = new ParticleSystem.MinMaxCurve(-2f, 2f);
                var color = ps.colorOverLifetime;
                color.enabled = true;
                color.color = Fade(Color.white, Color.white, 0.05f, 0.9f);
            }
        }

        /// <summary>Specks of light drifting in the humid air of the clearings.</summary>
        private static void Motes(Transform root)
        {
            var group = Group("Luz no Ar", root);
            foreach (var (center, size) in new[] { (V(Spawn.x, Spawn.z), new Vector3(34f, 6f, 34f)), (VillageCenter, new Vector3(80f, 6f, 80f)), (RocaCenter, new Vector3(60f, 6f, 60f)), (GroveCenter, new Vector3(32f, 6f, 32f)) })
            {
                var ps = Particles("Luz", group, Ground(center) + Vector3.up * 3f, glowMaterial, 120, 10f);
                var main = ps.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(7f, 10f);
                main.startSpeed = 0f;
                main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.1f);
                main.startColor = new Color(1f, 0.96f, 0.8f, 0.6f);
                var emission = ps.emission;
                emission.rateOverTime = 12f;
                Shape(ps, ParticleSystemShapeType.Box, size);
                Drift(ps, new Vector3(0.15f, 0.05f, 0.1f), 0.5f, 0.4f);
                var color = ps.colorOverLifetime;
                color.enabled = true;
                color.color = Fade(Color.white, Color.white, 0.2f, 0.75f, 0.7f);
            }
        }

        /// <summary>The crater's night sky: stars over it, the moon's halo, fireflies and slow clouds.</summary>
        private static void NightParticles(Transform night, Vector3 moonPos, float floorY)
        {
            if (Shader.Find("Atlas/Mesopotamia/Soft Particle") == null) return;
            EnsureParticleMaterials();
            var center = new Vector3(CraterCenter.x, floorY, CraterCenter.y);

            var stars = Particles("Estrelas", night, center + Vector3.up * 120f, glowMaterial, 450, 40f);
            var main = stars.main;
            main.startLifetime = 40f;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.9f, 2f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 1f, 1f, 0.9f), new Color(0.8f, 0.85f, 1f, 0.9f));
            var emission = stars.emission;
            emission.rateOverTime = 450f / 40f;
            var shape = stars.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 110f;
            shape.radiusThickness = 0f;
            var color = stars.colorOverLifetime;
            color.enabled = true;
            color.color = Fade(Color.white, Color.white, 0.05f, 0.95f);

            var halo = Particles("Halo da Lua", night, moonPos, glowMaterial, 2, 60f);
            main = halo.main;
            main.startLifetime = 60f;
            main.startSpeed = 0f;
            main.startSize = 95f;
            main.startColor = new Color(0.75f, 0.78f, 1f, 0.35f);
            emission = halo.emission;
            emission.rateOverTime = 2f / 60f;
            var haloShape = halo.shape;
            haloShape.enabled = false;

            var flies = Particles("Vaga-lumes", night, center + Vector3.up * 5f, glowMaterial, 160, 8f);
            main = flies.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 9f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.24f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.75f, 1f, 0.35f), new Color(1f, 0.95f, 0.45f));
            emission = flies.emission;
            emission.rateOverTime = 20f;
            Shape(flies, ParticleSystemShapeType.Box, new Vector3(54f, 10f, 54f));
            Drift(flies, Vector3.zero, 1.4f, 0.35f);
            color = flies.colorOverLifetime;
            color.enabled = true;
            color.color = Fade(Color.white, Color.white, 0.25f, 0.6f, 1f);

            var clouds = Particles("Nuvens", night, center + Vector3.up * 70f, dotMaterial, 120, 24f);
            main = clouds.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(18f, 24f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(24f, 40f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.32f, 0.3f, 0.42f), new Color(0.45f, 0.42f, 0.56f));
            emission = clouds.emission;
            emission.rateOverTime = 5f;
            var cloudShape = clouds.shape;
            cloudShape.enabled = true;
            cloudShape.shapeType = ParticleSystemShapeType.Circle;
            cloudShape.radius = 55f;
            cloudShape.radiusThickness = 0.4f;
            cloudShape.rotation = new Vector3(90f, 0f, 0f);
            var orbit = clouds.velocityOverLifetime;
            orbit.enabled = true;
            orbit.space = ParticleSystemSimulationSpace.Local;
            orbit.orbitalY = 0.04f;
            // The three velocity curves must share one mode (here: random between two constants).
            orbit.x = new ParticleSystem.MinMaxCurve(0f, 0f);
            orbit.y = new ParticleSystem.MinMaxCurve(-0.2f, 0.3f);
            orbit.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            color = clouds.colorOverLifetime;
            color.enabled = true;
            color.color = Fade(Color.white, Color.white, 0.2f, 0.75f, 0.55f);
        }
    }
}
