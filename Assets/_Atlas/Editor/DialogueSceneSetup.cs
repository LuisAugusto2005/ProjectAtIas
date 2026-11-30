using System;
using Atlas.Dialogue;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Atlas.EditorTools
{
    public static class DialogueSceneSetup
    {
        public const string ScenePath = "Assets/Scenes/New Scene.unity";
        private const string DataFolder = "Assets/_Atlas/Dialogue";
        /// <summary>
        /// The box's fill. Internal because the NPC speech bubble wears the same clothes
        /// (<c>NavigatorBubbleSetup</c>, <see cref="BubbleLook.Npc"/>) and a second copy of this colour
        /// would drift away from it.
        /// </summary>
        internal static readonly Color Ink = new Color(0.035f, 0.04f, 0.05f, 0.83f);
        private static readonly Color Accent = new Color(0.32f, 0.87f, 0.74f);

        [MenuItem("Atlas/Dialogue/Set Up Exploration Scene")]
        public static void Build()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var player = Object.FindFirstObjectByType<PlayerController>();
            var camera = Object.FindFirstObjectByType<ThirdPersonCameraController>();
            if (player == null || camera == null) throw new InvalidOperationException("Exploration player and camera are required.");
            if (Object.FindFirstObjectByType<NpcDialogue>() != null)
            {
                Debug.Log("Dialogue is already configured. Existing dialogue and scene objects were preserved.");
                return;
            }

            if (!AssetDatabase.IsValidFolder(DataFolder)) AssetDatabase.CreateFolder("Assets/_Atlas", "Dialogue");
            var data = AssetDatabase.LoadAssetAtPath<DialogueAsset>(DataFolder + "/GuideDialogue.asset");
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<DialogueAsset>();
                data.speakerName = "Guia";
                data.nodes = new[]
                {
                    Node("Bem-vindo, explorador. Fique à vontade para conhecer este lugar. O que você gostaria de perguntar?",
                        Choice("O que posso fazer aqui?", 1), Choice("Como eu exploro?", 2), Choice("Até logo.", -1)),
                    Node("Esta é a nossa primeira área de exploração. Ande por aí, procure pessoas e converse com elas. Por enquanto, este lugar é o nosso campo de testes.",
                        Choice("Como converso com as pessoas?", 3), Choice("Tenho outra pergunta.", 0)),
                    Node("Use WASD ou o analógico esquerdo para andar e segure Shift para correr. Use o mouse para olhar em volta e a rodinha para ajustar a distância da câmera.",
                        Choice("Como converso com as pessoas?", 3), Choice("Obrigado. Vou explorar.", -1)),
                    Node("Chegue perto e aperte E no teclado ou X no controle do Xbox. Escolha uma resposta com o mouse, ou use as setas e Enter. Aperte Esc ou B para sair.",
                        Choice("Tenho outra pergunta.", 0), Choice("Até mais.", -1))
                };
                AssetDatabase.CreateAsset(data, DataFolder + "/GuideDialogue.asset");
            }

            var model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Atlas/Models/Player/Placeholder/_CharacterCubeGuy.fbx");
            var npcObject = (GameObject)PrefabUtility.InstantiatePrefab(model);
            npcObject.name = "Guide NPC";
            npcObject.transform.position = player.transform.position + new Vector3(1.8f, 0f, 2f);
            npcObject.transform.rotation = Quaternion.Euler(0f, 210f, 0f);
            npcObject.transform.localScale = player.transform.localScale;
            foreach (var t in npcObject.GetComponentsInChildren<Transform>()) t.gameObject.layer = 0;
            var npc = npcObject.AddComponent<NpcDialogue>();
            npc.dialogue = data;
            var capsule = npc.GetComponent<CapsuleCollider>();
            capsule.center = new Vector3(0f, 1.12f, 0f);
            capsule.height = 2f;
            capsule.radius = 0.4f;

            var animator = npcObject.GetComponent<Animator>();
            if (animator == null) animator = npcObject.AddComponent<Animator>();
            string controllerPath = DataFolder + "/GuideIdle.controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if (controller == null)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
                var state = controller.layers[0].stateMachine.AddState("Idle");
                state.motion = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/_Atlas/Models/Player/Placeholder/Idle.anim");
                controller.layers[0].stateMachine.defaultState = state;
            }
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;

            var material = AssetDatabase.LoadAssetAtPath<Material>(DataFolder + "/GuideMaterial.mat");
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                material.SetColor("_BaseColor", Accent);
                AssetDatabase.CreateAsset(material, DataFolder + "/GuideMaterial.mat");
            }
            foreach (var renderer in npcObject.GetComponentsInChildren<Renderer>())
            {
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++) materials[i] = material;
                renderer.sharedMaterials = materials;
            }

            WrapAnimatedNpc(npc);
            if (Object.FindFirstObjectByType<EventSystem>() == null)
                new GameObject("Dialogue Event System", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var view = CreateView();
            var interactor = player.GetComponent<PlayerDialogueInteractor>();
            if (interactor == null) interactor = player.gameObject.AddComponent<PlayerDialogueInteractor>();
            interactor.explorationCamera = camera;
            interactor.view = view;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("Dialogue setup complete: Guide NPC, branching dialogue, UI, and player interaction saved.");
        }

        private static DialogueChoice Choice(string text, int target) => new DialogueChoice { text = text, nextNode = target };
        private static DialogueNode Node(string text, params DialogueChoice[] choices) => new DialogueNode { text = text, choices = choices };

        [MenuItem("Atlas/Dialogue/Upgrade NPC Facing")]
        public static void UpgradeNpcFacing()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene(ScenePath);
            foreach (var npc in Object.FindObjectsByType<NpcDialogue>(FindObjectsSortMode.None)) WrapAnimatedNpc(npc);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("NPC facing roots saved. Animated models and dialogue content preserved.");
        }

        private static void WrapAnimatedNpc(NpcDialogue npc)
        {
            // Idle.anim contains root rotation keys. Keep those on a visual child.
            if (npc.GetComponent<Animator>() == null) return;
            Transform visual = npc.transform;
            var root = new GameObject(visual.name);
            root.layer = visual.gameObject.layer;
            root.transform.SetParent(visual.parent, false);
            root.transform.localPosition = visual.localPosition;
            root.transform.localRotation = visual.localRotation;
            root.transform.localScale = visual.localScale;
            root.transform.SetSiblingIndex(visual.GetSiblingIndex());
            var rootNpc = root.AddComponent<NpcDialogue>();
            EditorUtility.CopySerialized(npc, rootNpc);
            var capsule = npc.GetComponent<CapsuleCollider>();
            EditorUtility.CopySerialized(capsule, root.GetComponent<CapsuleCollider>());
            Object.DestroyImmediate(npc);
            Object.DestroyImmediate(capsule);
            visual.name = "Animated Model";
            visual.SetParent(root.transform, false);
            visual.localPosition = Vector3.zero;
            visual.localRotation = Quaternion.identity;
            visual.localScale = Vector3.one;
        }

        /// <summary>
        /// Rebuilds the talk bubble in the scene that is open. It used to open <see cref="ScenePath"/>,
        /// a scene from before the cultural levels existed, which meant the three real scenes could never
        /// be upgraded by it at all.
        /// </summary>
        [MenuItem("Atlas/Dialogue/Upgrade Speech Bubble UI")]
        public static void UpgradeSpeechBubble()
        {
            var scene = EditorSceneManager.GetActiveScene();
            var interactor = Object.FindFirstObjectByType<PlayerDialogueInteractor>();
            if (interactor == null) throw new InvalidOperationException(
                $"'{scene.name}' has no PlayerDialogueInteractor. Open the level scene first.");
            if (interactor.view != null) Object.DestroyImmediate(interactor.view.gameObject);
            interactor.view = CreateView();
            EditorUtility.SetDirty(interactor);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Dialogue] Talk bubble rebuilt in '{scene.name}'. NPCs and dialogue content preserved.");
        }

        // Internal so other scene builders (Greece) reuse the same speech bubble UI.
        internal static DialogueView CreateView()
        {
            var root = new GameObject("Dialogue UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            root.GetComponent<Canvas>().sortingOrder = 50;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            var view = root.AddComponent<DialogueView>();
            var panel = Rect("Speech Bubble", root.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            panel.pivot = new Vector2(0f, 1f);
            panel.sizeDelta = new Vector2(540f, 300f);
            view.bubbleGroup = panel.gameObject.AddComponent<CanvasGroup>();
            view.panel = panel.gameObject;
            view.speakerText = Label("Speaker", panel, Vector2.zero, Vector2.zero, 20f, Color.white);
            view.speakerText.gameObject.SetActive(false);
            var speech = Rect("Speech Surface", panel, new Vector2(0f, 1f), Vector2.one);
            speech.pivot = new Vector2(0.5f, 1f);
            speech.sizeDelta = new Vector2(0f, 100f);
            speech.gameObject.AddComponent<SpeechBubbleGraphic>().color = Ink;
            view.speechSurface = speech;
            view.bodyText = Label("Speech", speech, Vector2.zero, Vector2.one, 26f, Color.white);
            view.bodyText.rectTransform.offsetMin = new Vector2(22f, 16f);
            view.bodyText.rectTransform.offsetMax = new Vector2(-22f, -16f);
            view.bodyText.enableAutoSizing = true;
            view.bodyText.fontSizeMin = 18f;
            view.bodyText.fontSizeMax = 26f;

            var scrollArea = Rect("Responses", panel, new Vector2(0f, 1f), Vector2.one);
            scrollArea.pivot = new Vector2(0.5f, 1f);
            view.responseViewport = scrollArea;
            var scroll = scrollArea.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 25f;
            var viewport = Rect("Viewport", scrollArea, Vector2.zero, Vector2.one);
            viewport.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0.01f);
            viewport.gameObject.AddComponent<RectMask2D>();
            var content = Rect("Choices", viewport, new Vector2(0f, 1f), Vector2.one);
            content.pivot = new Vector2(0.5f, 1f);
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 4f;
            layout.childControlHeight = true;
            layout.childForceExpandHeight = false;
            layout.childControlWidth = true;
            layout.childForceExpandWidth = true;
            layout.childAlignment = TextAnchor.UpperLeft;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewport;
            scroll.content = content;
            view.choiceRoot = content;
            view.choiceTemplate = MakeButton("Choice Template", content, Vector2.zero, Vector2.one, "Response");
            view.choiceTemplate.gameObject.AddComponent<LayoutElement>().preferredHeight = 42f;
            view.choiceTemplate.gameObject.SetActive(false);
            view.closeButton = MakeButton("Close", panel, new Vector2(0f, 0f), new Vector2(1f, 0f), "Esc / B   Sair");
            view.closeButton.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);
            view.closeButton.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 34f);
            view.closeButton.GetComponentInChildren<TMP_Text>().fontSize = 19f;
            view.promptText = Label("Talk Prompt", root.transform, new Vector2(0.28f, 0.06f), new Vector2(0.72f, 0.12f), 30f, Color.white);
            view.promptText.alignment = TextAlignmentOptions.Center;
            view.promptText.gameObject.AddComponent<Outline>().effectColor = Color.black;
            view.promptText.text = "[E / X] Conversar com o Guia";
            view.promptText.gameObject.SetActive(false);
            panel.gameObject.SetActive(false);
            return view;
        }

        private static RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        private static TextMeshProUGUI Label(string name, Transform parent, Vector2 min, Vector2 max, float size, Color color)
        {
            var text = Rect(name, parent, min, max).gameObject.AddComponent<TextMeshProUGUI>();
            text.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            text.fontSize = size;
            text.color = color;
            text.raycastTarget = false;
            text.alignment = TextAlignmentOptions.MidlineLeft;
            return text;
        }

        private static Button MakeButton(string name, Transform parent, Vector2 min, Vector2 max, string caption)
        {
            var rect = Rect(name, parent, min, max);
            var background = rect.gameObject.AddComponent<SpeechBubbleGraphic>();
            background.showTail = false;
            background.radius = 9f;
            background.color = Color.white;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            var colors = button.colors;
            colors.normalColor = new Color(0.02f, 0.025f, 0.03f, 0.35f);
            colors.highlightedColor = new Color(0.24f, 0.3f, 0.32f, 0.95f);
            colors.selectedColor = colors.highlightedColor;
            colors.pressedColor = new Color(0.32f, 0.4f, 0.42f, 1f);
            button.colors = colors;
            var text = Label("Label", rect, new Vector2(0.04f, 0f), new Vector2(0.96f, 1f), 23f, Color.white);
            text.text = caption;
            return button;
        }
    }
}
