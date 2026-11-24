using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Atlas.EditorTools.Mesopotamia
{
    /// <summary>
    /// Visual estilizado da cena: pós-processamento (cor quente, bloom, vinheta, desfoque leve no horizonte),
    /// céu estilizado com nuvens, e partículas (fogo nos braseiros, fumaça nos telhados, pássaros, poeira no ar, areia ao vento).
    /// Fica num objeto raiz separado ("Mesopotamia - Visual (Gerado)"); rodar de novo substitui só ele.
    /// O perfil de pós-processamento só é criado uma vez: depois pode ajustar à vontade no Inspector.
    /// </summary>
    public static partial class MesopotamiaMapBuilder
    {
        private const string VisualRootName = "Mesopotamia - Visual (Gerado)";
        private static readonly Color HorizonColor = new Color(1f, 0.82f, 0.6f);
        private static readonly Vector3 Wind = new Vector3(0.9f, 0f, 0.35f); // mesma direção das nuvens e da areia

        /// <summary>
        /// Redesenha no lugar as duas texturas cujo gerador usava <c>Mathf.SmoothStep</c> como se
        /// fosse o smoothstep do GLSL: a grama do terreno (as manchas ficavam achatadas, nunca
        /// verde nem seca de verdade) e a fumaça (o alfa nunca chegava a zero, então a partícula
        /// era um quadrado). <see cref="MesopotamiaTextures.GetOrCreate"/> não regenera o que já
        /// existe, então o conserto no código não alcança os PNGs salvos sem passar por aqui.
        /// </summary>
        [MenuItem("Atlas/Mesopotamia/Redraw Ground Textures")]
        public static void RedrawGroundTextures()
        {
            MesopotamiaTextures.GetOrCreate($"{Folder}/Textures/Terrain Grass.png", MesopotamiaTextures.Grass, force: true);
            MesopotamiaTextures.GetOrCreate($"{Folder}/Textures/Particle Smoke.png", MesopotamiaTextures.SmokePuff, particle: true, force: true);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Mesopotamia] Terrain Grass.png e Particle Smoke.png redesenhadas em {Folder}/Textures.");
        }

        [MenuItem("Atlas/Mesopotamia/Apply Visual Style")]
        public static void ApplyVisualStyle()
        {
            Scene scene = SceneManager.GetActiveScene();
            terrain = Object.FindObjectsByType<Terrain>(FindObjectsSortMode.None).FirstOrDefault(t => t.gameObject.scene == scene);
            if (terrain == null)
            {
                EditorUtility.DisplayDialog("Mesopotamia", "A cena precisa de um Terrain.", "OK");
                return;
            }
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Apply Mesopotamia Visual Style");
            try
            {
                Reset();
                EnsureFolders();
                PlanWater();
                PlanWalls(); // só para saber onde fica a cidade
                BuildVisuals(scene);
                EditorSceneManager.MarkSceneDirty(scene);
                AssetDatabase.SaveAssets();
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                EditorUtility.DisplayDialog("Mesopotamia", "Erro ao aplicar o visual:\n" + ex.Message, "OK");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                Undo.CollapseUndoOperations(group);
            }
        }

        private static void BuildVisuals(Scene scene)
        {
            if (Shader.Find("Atlas/Mesopotamia/Soft Particle") == null || Shader.Find("Atlas/Mesopotamia/Stylized Sky") == null)
                throw new InvalidOperationException("Os shaders do visual ainda não foram importados. Espere a Unity compilar e tente de novo.");

            Progress("Visual: céu e pós-processamento", 0.985f);
            EnsureFolder(Folder, "Visual");
            foreach (var old in scene.GetRootGameObjects().Where(g => g.name == VisualRootName).ToArray())
                Undo.DestroyObjectImmediate(old);
            var root = new GameObject(VisualRootName).transform;

            ApplySky();
            var volume = new GameObject("Pós-processamento").AddComponent<Volume>();
            volume.transform.SetParent(root, false);
            volume.isGlobal = true;
            volume.priority = 10f;
            volume.sharedProfile = LookProfile();
            SetupCamera();
            BrightenWater();

            Progress("Visual: partículas", 0.99f);
            var dot = MesopotamiaTextures.GetOrCreate($"{Folder}/Textures/Particle Dot.png", MesopotamiaTextures.SoftDot, particle: true);
            var smoke = MesopotamiaTextures.GetOrCreate($"{Folder}/Textures/Particle Smoke.png", MesopotamiaTextures.SmokePuff, particle: true);
            var bird = MesopotamiaTextures.GetOrCreate($"{Folder}/Textures/Particle Bird.png", MesopotamiaTextures.BirdSheet, particle: true);
            var glow = ParticleMaterial("Particle Glow", dot, true);
            var smokeMat = ParticleMaterial("Particle Smoke", smoke, false);
            var birdMat = ParticleMaterial("Particle Bird", bird, false);
            var sand = ParticleMaterial("Particle Sand", smoke, false);

            BraziersFire(root, glow, smokeMat);
            RooftopSmoke(root, smokeMat);
            Birds(root, birdMat);
            AirDust(root, glow);
            BlowingSand(root, sand);

            Undo.RegisterCreatedObjectUndo(root.gameObject, "Apply Mesopotamia Visual Style");
        }

        // ---------------------------------------------------------------- Céu, luz ambiente e pós

        private static void ApplySky()
        {
            var sky = GetMaterial("Stylized Sky", () => new Material(Shader.Find("Atlas/Mesopotamia/Stylized Sky")));
            var renderSettings = typeof(RenderSettings).GetMethod("GetRenderSettings", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)?.Invoke(null, null) as Object;
            if (renderSettings != null) Undo.RecordObject(renderSettings, "Stylized sky");
            RenderSettings.skybox = sky;
            RenderSettings.ambientMode = AmbientMode.Skybox;
            RenderSettings.ambientIntensity = 1.1f;
            RenderSettings.fogColor = HorizonColor * 0.9f; // a névoa some no horizonte do céu
            DynamicGI.UpdateEnvironment();
        }

        private static VolumeProfile LookProfile()
        {
            string path = $"{Folder}/Visual/Mesopotamia Look.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile != null) return profile; // já existe: mantém os ajustes feitos no Inspector

            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            T Add<T>() where T : VolumeComponent
            {
                var component = profile.Add<T>();
                component.name = typeof(T).Name;
                AssetDatabase.AddObjectToAsset(component, profile);
                return component;
            }

            var tonemapping = Add<Tonemapping>();
            tonemapping.mode.Override(TonemappingMode.Neutral);

            var bloom = Add<Bloom>();
            bloom.threshold.Override(0.95f);
            bloom.intensity.Override(0.6f);
            bloom.scatter.Override(0.72f);
            bloom.tint.Override(new Color(1f, 0.9f, 0.78f));
            bloom.highQualityFiltering.Override(true);

            var color = Add<ColorAdjustments>();
            color.postExposure.Override(0.15f);
            color.contrast.Override(14f);
            color.saturation.Override(18f);
            color.colorFilter.Override(new Color(1f, 0.97f, 0.92f));

            var white = Add<WhiteBalance>();
            white.temperature.Override(10f);

            // Sombras puxando para o azul e luzes para o dourado: o "visual de pôster"
            var smh = Add<ShadowsMidtonesHighlights>();
            smh.shadows.Override(new Vector4(0.9f, 0.97f, 1.12f, 0f));
            smh.highlights.Override(new Vector4(1.06f, 1f, 0.9f, 0f));

            var vignette = Add<Vignette>();
            vignette.intensity.Override(0.24f);
            vignette.smoothness.Override(0.45f);
            vignette.color.Override(new Color(0.18f, 0.1f, 0.05f));

            // Desfoque leve só bem longe: deixa a cidade com cara de maquete e esconde a borda do mapa
            var dof = Add<DepthOfField>();
            dof.mode.Override(DepthOfFieldMode.Gaussian);
            dof.gaussianStart.Override(140f);
            dof.gaussianEnd.Override(480f);
            dof.gaussianMaxRadius.Override(0.9f);
            dof.highQualitySampling.Override(true);

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        private static void SetupCamera()
        {
            foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
            {
                if (!cam.CompareTag("MainCamera")) continue;
                var data = cam.GetUniversalAdditionalCameraData();
                Undo.RecordObject(data, "Enable post-processing");
                data.renderPostProcessing = true; // estava desligado na câmera da cena
                data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                data.antialiasingQuality = AntialiasingQuality.High;
                data.dithering = true; // evita "faixas" no degradê do céu
                data.requiresDepthTexture = true;
                data.requiresColorTexture = true;
            }
        }

        /// <summary>Água mais viva (verde-azulada) combinando com o céu estilizado</summary>
        private static void BrightenWater()
        {
            foreach (var name in new[] { "River Water", "Canal Water" })
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>($"{Folder}/Materials/{name}.mat");
                if (m == null) continue;
                Undo.RecordObject(m, "Stylized water");
                m.SetColor("_ShallowColor", new Color(0.36f, 0.66f, 0.6f, 0.32f));
                m.SetColor("_DeepColor", new Color(0.09f, 0.33f, 0.38f, 0.93f));
                m.SetFloat("_SiltAmount", name == "River Water" ? 0.22f : 0.35f);
                m.SetFloat("_ReflectionStrength", 0.75f);
                EditorUtility.SetDirty(m);
            }
        }

        // ---------------------------------------------------------------- Partículas

        private static Material ParticleMaterial(string name, Texture2D texture, bool additive) => GetMaterial(name, () =>
        {
            var m = new Material(Shader.Find("Atlas/Mesopotamia/Soft Particle"));
            m.SetTexture("_BaseMap", texture);
            m.SetFloat("_Additive", additive ? 1f : 0f);
            m.SetFloat("_SrcBlend", (float)(additive ? BlendMode.One : BlendMode.SrcAlpha));
            m.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            m.renderQueue = (int)RenderQueue.Transparent;
            return m;
        });

        private static ParticleSystem Particles(string name, Transform parent, Vector3 position, Material material, int maxParticles, float duration = 5f)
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
            main.duration = duration; // o prewarm simula um ciclo inteiro: com a duração = vida, já começa cheio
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

        private static void Shape(ParticleSystem ps, ParticleSystemShapeType type, Vector3 scale, float radius = 1f, float angle = 0f, bool upward = false)
        {
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = type;
            shape.scale = scale;
            shape.radius = radius;
            shape.angle = angle;
            if (upward) shape.rotation = new Vector3(-90f, 0f, 0f); // cone aponta para cima
        }

        private static void Grow(ParticleSystem ps, float from, float to)
        {
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, from, 1f, to));
        }

        private static void Drift(ParticleSystem ps, Vector3 velocity, float noise, float noiseFrequency)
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
            n.frequency = noiseFrequency;
            n.scrollSpeed = 0.3f;
        }

        /// <summary>Fogo de verdade nos braseiros do Eanna: chamas, brasas que sobem e um fio de fumaça</summary>
        private static void BraziersFire(Transform root, Material glow, Material smoke)
        {
            var group = Group("Fogo dos Braseiros", root);
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.name == "Braseiro"))
            {
                var meshFlame = t.Find("Fogo");
                if (meshFlame != null)
                {
                    Undo.RecordObject(meshFlame.gameObject, "Use particle fire");
                    meshFlame.gameObject.SetActive(false); // as partículas substituem a chama de caixinha
                }
                Vector3 p = t.position + Vector3.up * 1.2f;

                var flames = Particles("Chamas", group, p, glow, 60);
                var main = flames.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.75f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 2f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.45f, 0.75f);
                main.startColor = new Color(1f, 0.75f, 0.35f);
                var emission = flames.emission;
                emission.rateOverTime = 45f;
                Shape(flames, ParticleSystemShapeType.Cone, Vector3.one, 0.28f, 8f, true);
                Grow(flames, 1f, 0.1f);
                var color = flames.colorOverLifetime;
                color.enabled = true;
                color.color = Fade(new Color(1f, 0.85f, 0.45f), new Color(0.9f, 0.18f, 0.05f), 0.1f, 0.5f);

                var embers = Particles("Brasas", group, p, glow, 40);
                main = embers.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.2f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.08f);
                main.startColor = new Color(1f, 0.6f, 0.2f);
                emission = embers.emission;
                emission.rateOverTime = 9f;
                Shape(embers, ParticleSystemShapeType.Cone, Vector3.one, 0.25f, 20f, true);
                Drift(embers, Vector3.zero, 0.7f, 1.2f);
                color = embers.colorOverLifetime;
                color.enabled = true;
                color.color = Fade(new Color(1f, 0.8f, 0.4f), new Color(1f, 0.25f, 0.05f), 0.05f, 0.6f);

                var plume = Particles("Fumaça", group, p + Vector3.up * 0.6f, smoke, 30, 5f);
                main = plume.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(3f, 5f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.5f, 0.8f);
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.startColor = new Color(0.28f, 0.25f, 0.23f);
                emission = plume.emission;
                emission.rateOverTime = 4f;
                Shape(plume, ParticleSystemShapeType.Cone, Vector3.one, 0.2f, 5f, true);
                Grow(plume, 1f, 4f);
                Drift(plume, Wind * 0.35f, 0.2f, 0.4f);
                color = plume.colorOverLifetime;
                color.enabled = true;
                color.color = Fade(Color.white, Color.white, 0.15f, 0.5f, 0.35f);
            }
        }

        /// <summary>Fumaça de fogões subindo de alguns telhados (dá vida à cidade vista de longe)</summary>
        private static void RooftopSmoke(Transform root, Material smoke)
        {
            var group = Group("Fumaça dos Telhados", root);
            Physics.SyncTransforms();
            Rect box = LineBounds(cityPolygon);
            int placed = 0;
            for (int attempt = 0; attempt < 400 && placed < 16; attempt++)
            {
                Vector2 p = new Vector2(Range(box.xMin, box.xMax), Range(box.yMin, box.yMax));
                if (!InsidePolygon(cityPolygon, p) || EannaRect.Contains(p) || AnuRect.Contains(p)) continue;
                if (!Physics.Raycast(new Vector3(p.x, baseGround + 60f, p.y), Vector3.down, out RaycastHit hit, 80f, ~0, QueryTriggerInteraction.Ignore)) continue;
                if (hit.collider is TerrainCollider || hit.point.y < baseGround + 2.5f) continue;

                var ps = Particles("Fumaça de Fogão", group, hit.point + Vector3.up * 0.3f, smoke, 70, 12f);
                var main = ps.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(8f, 12f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 1.2f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.8f, 1.3f);
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.startColor = new Color(0.88f, 0.84f, 0.78f);
                var emission = ps.emission;
                emission.rateOverTime = Range(2f, 3.2f);
                Shape(ps, ParticleSystemShapeType.Cone, Vector3.one, 0.3f, 4f, true);
                Grow(ps, 1f, 5f);
                Drift(ps, Wind * 0.6f, 0.3f, 0.15f);
                var color = ps.colorOverLifetime;
                color.enabled = true;
                color.color = Fade(Color.white, new Color(0.95f, 0.93f, 0.9f), 0.1f, 0.45f, 0.4f);
                placed++;
            }
        }

        /// <summary>Bandos de pássaros batendo asas sobre a cidade, o rio e os campos</summary>
        private static void Birds(Transform root, Material bird)
        {
            var group = Group("Pássaros", root);
            foreach (var (center, height, radius) in new[] { (new Vector2(-15f, 135f), 48f, 70f), (new Vector2(-110f, 10f), 30f, 45f), (new Vector2(150f, 170f), 35f, 55f) })
            {
                var ps = Particles("Bando", group, new Vector3(center.x, baseGround + height, center.y), bird, 40, 32f);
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
                shape.rotation = new Vector3(90f, 0f, 0f); // círculo deitado no chão
                // vagueiam em grupo: deriva lenta + ruído grande e suave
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
                // bater de asas: 2 quadros, ~2 batidas por segundo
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

        /// <summary>Poeira brilhando no ar em volta do jogador (acompanha a câmera)</summary>
        private static void AirDust(Transform root, Material glow)
        {
            var ps = Particles("Poeira no Ar", root, Vector3.zero, glow, 400, 11f);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(7f, 11f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0f, 0.15f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.08f);
            main.startColor = new Color(1f, 0.92f, 0.75f, 0.6f);
            var emission = ps.emission;
            emission.rateOverTime = 45f;
            Shape(ps, ParticleSystemShapeType.Box, new Vector3(36f, 14f, 36f));
            Drift(ps, Wind * 0.25f, 0.25f, 0.4f);
            var color = ps.colorOverLifetime;
            color.enabled = true;
            color.color = Fade(Color.white, Color.white, 0.2f, 0.8f);
            ps.gameObject.AddComponent<FollowCamera>();
        }

        /// <summary>Areia levada pelo vento no deserto, nos arredores</summary>
        private static void BlowingSand(Transform root, Material sand)
        {
            var group = Group("Areia ao Vento", root);
            foreach (var spot in new[] { new Vector2(250f, 150f), new Vector2(210f, 380f), new Vector2(-60f, 395f), new Vector2(255f, -60f), new Vector2(-245f, 360f) })
            {
                if (!TerrainRect.Contains(spot)) continue;
                var ps = Particles("Areia", group, OnGround(spot) + Vector3.up * 0.8f, sand, 120, 8f);
                var main = ps.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 8f);
                main.startSpeed = 0f;
                main.startSize = new ParticleSystem.MinMaxCurve(2f, 5f);
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.startColor = new Color(0.88f, 0.77f, 0.6f);
                var emission = ps.emission;
                emission.rateOverTime = 12f;
                Shape(ps, ParticleSystemShapeType.Box, new Vector3(90f, 1f, 90f));
                Drift(ps, Wind * 3.5f, 1f, 0.2f);
                var color = ps.colorOverLifetime;
                color.enabled = true;
                color.color = Fade(Color.white, Color.white, 0.25f, 0.6f, 0.22f);
            }
        }
    }
}
