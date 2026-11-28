using System.Collections.Generic;
using Atlas.Core;
using Atlas.Dialogue;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Atlas.UI
{
    /// <summary>
    /// Esc / Start pause menu shown as a hologram over the player's left wrist.
    /// Builds its own UI at runtime, so a scene only needs this component (plus a LevelSession for the chat).
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class PauseMenuController : MonoBehaviour
    {
        public PlayerController player;
        public ThirdPersonCameraController cameraController;
        public PlayerDialogueInteractor dialogueInteractor;
        [Tooltip("Used when the scene has no LevelSession.")]
        public string fallbackLevelSelectScene = "SampleScene";

        [Header("Hologram")]
        public Color holoColor = new Color(0.35f, 0.95f, 1f, 1f);
        [Tooltip("First-person camera relative to the head bone (character space, meters). Just in front of the face and chest, so the body does not cover the arm.")]
        public Vector3 cameraOffset = new Vector3(0f, 0.06f, 0.15f);
        [Tooltip("Screen height (0 bottom, 1 top) where the bracelet appears, so the forearm sits under the panel.")]
        [Range(0f, 0.5f)] public float braceletScreenHeight = 0.1f;
        [Tooltip("Share of the screen height the panel fills.")]
        [Range(0.3f, 1f)] public float screenFill = 0.76f;
        [Tooltip("Panel center shift above the screen center, as a share of the screen height.")]
        [Range(-0.5f, 0.5f)] public float screenRaise = 0.08f;
        [Tooltip("Near clip plane while paused, so the close forearm is not cut.")]
        [Min(0.001f)] public float pausedNearClip = 0.03f;

        public bool IsOpen { get; private set; }

        private const float Width = 780f, Height = 440f;
        private const float RowHeight = 92f; // quest rows in the Quests page
        // Itens: 5 colunas de 86 px cabem nos ~530 px úteis da página (5*86 + 4*10 = 470).
        private const float TileSize = 86f, TileGap = 10f, ItemDetailTop = 0f;
        private const int ItemColumns = 5;
        private readonly NavigatorChat chat = new NavigatorChat();
        private readonly System.Text.StringBuilder log = new System.Text.StringBuilder();

        private WristPose wrist;
        private Atlas.Exploration.PlayerCharacterVisual outfit;
        private Canvas canvas;
        private CanvasGroup group;
        private RawImage scanlines;
        private LineRenderer beam;
        private GameObject homePage, questsPage, itemsPage, chatPage, exitPage, journalPage;
        private TextMeshProUGUI objectiveText, chatLog, itemDetail;
        private Button discardButton;
        private TMP_InputField input;
        private Button continueButton, navigatorButton, sendButton;
        private Button[] quickButtons;
        private float openedAt;
        private float previousTimeScale = 1f;
        private bool interactorWasEnabled;
        private bool inputFocusedLastFrame;
        private Vector3 shotPosition;
        private Camera shotCamera;
        private RectTransform panel;
        private float previousNearClip;

        private LevelSession Session => LevelSession.Current;
        private const string NavigatorName = NavigatorPersona.Name;

        private void Awake()
        {
            if (player == null) player = FindFirstObjectByType<PlayerController>();
            if (cameraController == null) cameraController = FindFirstObjectByType<ThirdPersonCameraController>();
            if (dialogueInteractor == null && player != null) dialogueInteractor = player.GetComponent<PlayerDialogueInteractor>();
            if (player != null && !player.TryGetComponent(out wrist)) wrist = player.gameObject.AddComponent<WristPose>();
            if (player != null) outfit = player.GetComponentInChildren<Atlas.Exploration.PlayerCharacterVisual>();
            BuildUi();
            canvas.gameObject.SetActive(false);
            beam.enabled = false;
        }

        private void Update()
        {
            ScrollQuests();
            bool esc = Keyboard.current?.escapeKey.wasPressedThisFrame == true;
            bool start = Gamepad.current?.startButton.wasPressedThisFrame == true;
            bool inputFocused = input.isFocused || inputFocusedLastFrame;
            inputFocusedLastFrame = input.isFocused;

            if (IsOpen)
            {
                if (start || (esc && !inputFocused)) Close();
                return;
            }
            // An open NPC dialogue owns Esc: PlayerDialogueInteractor closes it this frame.
            // shortcut: the boss fight owns Esc too (it means "back" in its menus); no pause during a fight yet.
            if ((esc || start) && !BattleStatus.InBattle && !MinigameStatus.OwnsInput && (dialogueInteractor == null || !dialogueInteractor.Session.IsOpen)) Open();
        }

        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true;
            previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            AudioListener.pause = true;

            // Disable the interactor before flagging the player, so its OnDisable does not undo the flag.
            if (dialogueInteractor != null)
            {
                interactorWasEnabled = dialogueInteractor.enabled;
                dialogueInteractor.enabled = false;
            }
            if (player != null) player.SetDialogueActive(true);
            if (wrist != null) wrist.Raise(true);
            if (outfit != null) outfit.SetFirstPerson(true);

            Transform root = player != null ? player.transform : transform;
            Vector3 bracelet = wrist != null ? wrist.BraceletTarget : root.position + Vector3.up * 1.3f;
            Vector3 eye = wrist != null && wrist.head != null ? wrist.head.position : root.position + Vector3.up * 1.6f;
            // An outfit (PlayerCharacterVisual) knows where its eyes are relative to its head bone.
            shotPosition = eye + root.rotation * (outfit != null ? outfit.pauseCameraOffset : cameraOffset);
            shotCamera = cameraController != null ? cameraController.GetComponent<Camera>() : Camera.main;
            // Aim above the bracelet so it lands at braceletScreenHeight; the panel then fills the space above it.
            float tanHalfFov = Mathf.Tan((shotCamera != null ? shotCamera.fieldOfView : 60f) * 0.5f * Mathf.Deg2Rad);
            Vector3 toBracelet = (bracelet - shotPosition).normalized;
            float tilt = Mathf.Atan((1f - 2f * braceletScreenHeight) * tanHalfFov) * Mathf.Rad2Deg;
            Vector3 right = Vector3.Cross(Vector3.up, toBracelet).normalized;
            Vector3 lookAt = shotPosition + Quaternion.AngleAxis(-tilt, right) * toBracelet;
            if (cameraController != null) cameraController.BeginFocusShot(shotPosition, lookAt);
            if (shotCamera != null)
            {
                previousNearClip = shotCamera.nearClipPlane;
                shotCamera.nearClipPlane = pausedNearClip;
            }

            navigatorButton.gameObject.SetActive(Session != null && Session.Definition != null);
            openedAt = Time.unscaledTime;
            canvas.gameObject.SetActive(true);
            ShowHome();
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            canvas.gameObject.SetActive(false);
            beam.enabled = false;
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            if (wrist != null) wrist.Raise(false);
            if (outfit != null) outfit.SetFirstPerson(false);
            if (cameraController != null) cameraController.SetDialogueActive(false);
            if (shotCamera != null) shotCamera.nearClipPlane = previousNearClip;
            if (player != null) player.SetDialogueActive(false);
            if (dialogueInteractor != null) dialogueInteractor.enabled = interactorWasEnabled;
            Time.timeScale = previousTimeScale;
            AudioListener.pause = false;
        }

        public void ExitLevel()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            chat.Clear();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            string scene = Session != null && Session.Definition != null ? Session.Definition.levelSelectScene : fallbackLevelSelectScene;
            SceneManager.LoadScene(scene);
        }

        private void OnDestroy()
        {
            // Leaving the scene while paused must not leave the game frozen.
            if (IsOpen) { Time.timeScale = previousTimeScale; AudioListener.pause = false; }
        }

        private void LateUpdate()
        {
            if (!IsOpen) return;
            float t = Time.unscaledTime - openedAt;
            // The panel unfolds upward out of the forearm once the arm is raised and the camera has arrived.
            float pop = Mathf.SmoothStep(0f, 1f, (t - 0.55f) / 0.3f);
            float canvasHeight = ((RectTransform)canvas.transform).rect.height;
            panel.anchoredPosition = new Vector2(0f, screenRaise * canvasHeight - Height * 0.5f);
            panel.localScale = new Vector3(Mathf.Lerp(0.15f, 1f, pop), pop, 1f);
            float flicker = t < 0.7f ? Random.Range(0.55f, 1f) : 0.93f + 0.05f * Mathf.Sin(t * 9f);
            group.alpha = pop * flicker;
            group.interactable = pop >= 1f;
            scanlines.uvRect = new Rect(0f, -t * 0.15f, 1f, Height / 4f);

            beam.enabled = pop > 0f && wrist != null && wrist.IsReady && shotCamera != null;
            if (beam.enabled)
            {
                // The beam ends where the panel's bottom edge is on screen, at the bracelet's depth.
                Vector3 bracelet = wrist.BraceletTarget;
                float depth = shotCamera.WorldToScreenPoint(bracelet).z;
                var corners = new Vector3[4];
                panel.GetWorldCorners(corners); // overlay canvas: corners are in screen pixels
                Vector3 left = shotCamera.ScreenToWorldPoint(new Vector3(corners[0].x, corners[0].y, depth));
                Vector3 right = shotCamera.ScreenToWorldPoint(new Vector3(corners[3].x, corners[3].y, depth));
                beam.SetPosition(0, bracelet);
                beam.SetPosition(1, (left + right) * 0.5f);
                beam.startWidth = 0.02f * pop;
                beam.endWidth = Vector3.Distance(left, right) * 0.9f;
            }

            if (chat.Busy) ShowThinking();
        }

        private void ShowThinking()
        {
            var dots = new System.Text.StringBuilder();
            for (int i = 0; i < 3; i++)
            {
                // Each dot pulses and hops in turn, like a typing indicator.
                float wave = Mathf.Max(0f, Mathf.Sin((Time.unscaledTime * 2.5f - i * 0.25f) * Mathf.PI * 2f));
                int alpha = Mathf.RoundToInt(Mathf.Lerp(0.3f, 1f, wave) * 255f);
                dots.Append($"<voffset={wave * 0.25f:0.00}em><alpha=#{alpha:X2}>.</voffset>");
            }
            chatLog.text = log + $"<color=#9FEFFF><b>{NavigatorName}:</b></color> <size=160%><b>{dots}</b></size>";
        }

        // ---------- pages ----------

        private void ShowHome()
        {
            SetPage(homePage);
            objectiveText.text = Session != null && Session.Definition != null
                ? $"<b>{Session.Definition.displayName}</b>\n\n<color=#9FEFFF>Objetivo atual</color>\n{ProgressSummary.WhatNow(Session.Definition, Session.State)}"
                : "Jogo pausado.";
            Select(continueButton);
        }

        private RectTransform questContent, questViewport;

        private void ShowQuests()
        {
            SetPage(questsPage);
            foreach (Transform child in questsPage.transform)
            {
                child.gameObject.SetActive(false); // Destroy only lands at the end of the frame
                Destroy(child.gameObject);
            }
            questContent = questViewport = null;

            if (Session == null || Session.Definition == null)
            {
                Label(questsPage.transform, "Jogo pausado.", 18, TextAlignmentOptions.TopLeft, Vector2.zero, Vector2.zero);
                Select(continueButton);
                return;
            }

            var level = Session.Definition;
            var state = Session.State;
            var main = new List<(QuestDefinition q, SubQuestDefinition c)>();
            var side = new List<(QuestDefinition q, SubQuestDefinition c)>();
            var done = new List<(QuestDefinition q, SubQuestDefinition c)>();
            foreach (var quest in level.quests)
                foreach (var child in quest.subQuests)
                {
                    var status = QuestProgress.SubQuestStatus(level, state, child);
                    if (status == QuestStageStatus.Complete) done.Add((quest, child));
                    else if (status == QuestStageStatus.Active) (quest.sideQuest ? side : main).Add((quest, child));
                    else if (status == QuestStageStatus.Available && !quest.sideQuest) main.Add((quest, child));
                }

            if (main.Count + side.Count + done.Count == 0)
            {
                Label(questsPage.transform, "<color=#9FB8C0>Nenhuma missão ainda. Explore a cidade e converse com as pessoas.</color>",
                    18, TextAlignmentOptions.TopLeft, Vector2.zero, Vector2.zero);
                Select(continueButton);
                return;
            }

            questViewport = Box(questsPage.transform, "Viewport", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.clear);
            questViewport.gameObject.AddComponent<RectMask2D>();
            questContent = Box(questViewport, "Content", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, Color.clear);
            questContent.pivot = new Vector2(0.5f, 1f);

            var tracker = QuestProgress.Tracker(level, state);
            string trackedId = tracker?.Child?.id;
            float y = 0f;
            Button firstButton = null;
            y = QuestSection("Principal", main, level, state, trackedId, y, ref firstButton);
            y = QuestSection("Secundárias", side, level, state, trackedId, y, ref firstButton);
            y = QuestSection("Concluídas", done, level, state, trackedId, y, ref firstButton);
            questContent.sizeDelta = new Vector2(0f, -y);
            Select(firstButton != null ? firstButton : continueButton);
        }

        private float QuestSection(string title, List<(QuestDefinition q, SubQuestDefinition c)> rows, LevelDefinition level,
            QuestState state, string trackedId, float y, ref Button firstButton)
        {
            if (rows.Count == 0) return y;
            var header = Box(questContent, "Section", new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0f, y - 26f), new Vector2(0f, y), Color.clear);
            Label(header, $"<color=#9FEFFF>{title}</color>", 15, TextAlignmentOptions.Left, Vector2.zero, Vector2.zero);
            y -= 30f;
            foreach (var (quest, child) in rows)
            {
                bool complete = QuestProgress.SubQuestStatus(level, state, child) == QuestStageStatus.Complete;
                bool isTracked = !complete && child.id == trackedId;
                var row = Box(questContent, "Quest", new Vector2(0f, 1f), new Vector2(1f, 1f),
                    new Vector2(0f, y - RowHeight + 8f), new Vector2(0f, y), Tint(isTracked ? 0.12f : 0.05f));
                var step = complete ? null : QuestProgress.StepOf(level, state, child);
                string objective = step != null ? step.objectiveText : "";
                string color = isTracked ? "#FFFFFF" : "#9FB8C0";
                string marker = isTracked ? "► " : complete ? "(ok) " : "";
                Label(row, $"<color={color}><b>{marker}{quest.title} › {child.title}</b>\n<size=15>{objective}</size></color>",
                    17, TextAlignmentOptions.TopLeft, new Vector2(10f, 6f), new Vector2(-124f, -6f));
                if (!complete)
                {
                    var childId = child.id;
                    var button = ButtonAt(row, isTracked ? "Rastreando" : "Rastrear", 14,
                        new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-114f, -16f), new Vector2(-10f, 16f),
                        () => { state.TrackChild(childId); ShowQuests(); });
                    button.interactable = !isTracked;
                    if (firstButton == null && button.interactable) firstButton = button;
                }
                y -= RowHeight;
            }
            return y - 8f;
        }

        /// <summary>Mouse wheel / stick scroll for the mission log, and keep the selected row in view for gamepad.</summary>
        private void ScrollQuests()
        {
            if (questContent == null || questViewport == null || !(questsPage.activeInHierarchy || journalPage.activeInHierarchy)) return;
            float max = Mathf.Max(0f, questContent.sizeDelta.y - questViewport.rect.height);
            float pos = questContent.anchoredPosition.y;
            float wheel = Mouse.current != null ? Mouse.current.scroll.ReadValue().y : 0f;
            pos -= Mathf.Sign(wheel) * (Mathf.Abs(wheel) > 0.01f ? 60f : 0f);
            var selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            if (selected != null && selected.transform.IsChildOf(questContent))
            {
                var rect = (RectTransform)selected.transform;
                var row = rect.parent as RectTransform;
                if (row != null && row.parent == questContent)
                {
                    float rowTop = -row.offsetMax.y, rowBottom = -row.offsetMin.y;
                    if (rowTop < pos) pos = rowTop;
                    else if (rowBottom > pos + questViewport.rect.height) pos = rowBottom - questViewport.rect.height;
                }
            }
            questContent.anchoredPosition = new Vector2(0f, Mathf.Clamp(pos, 0f, max));
        }

        /// <summary>The diary: what Navin wrote down, one entry per reached node that has journal text.</summary>
        private void ShowJournal()
        {
            SetPage(journalPage);
            foreach (Transform child in journalPage.transform)
            {
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
            questContent = questViewport = null;
            if (Session == null || Session.Definition == null)
            {
                Label(journalPage.transform, "Jogo pausado.", 18, TextAlignmentOptions.TopLeft, Vector2.zero, Vector2.zero);
                Select(continueButton);
                return;
            }
            var entries = ProgressSummary.Journal(Session.Definition, Session.State);
            if (entries.Count == 0)
            {
                Label(journalPage.transform, "<color=#9FB8C0>O diário do Navin está vazio. Explore, converse e ele anota.</color>",
                    18, TextAlignmentOptions.TopLeft, Vector2.zero, Vector2.zero);
                Select(continueButton);
                return;
            }
            questViewport = Box(journalPage.transform, "Viewport", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.clear);
            questViewport.gameObject.AddComponent<RectMask2D>();
            questContent = Box(questViewport, "Content", new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, Color.clear);
            questContent.pivot = new Vector2(0.5f, 1f);
            var text = new System.Text.StringBuilder();
            foreach (var entry in entries)
                text.Append($"<color=#9FEFFF><b>{entry.title}</b></color>\n<color=#C8D6DA>{entry.journalText.Trim()}</color>\n\n");
            var label = Label(questContent, text.ToString(), 16, TextAlignmentOptions.TopLeft, Vector2.zero, Vector2.zero);
            float height = label.GetPreferredValues(label.text, Width - 270f, 0f).y + 12f;
            questContent.sizeDelta = new Vector2(0f, height);
            Select(continueButton);
        }

        private void ShowChat()
        {
            SetPage(chatPage);
            if (log.Length == 0) AppendLine(NavigatorName, "Estou aqui. Pergunte o que quiser sobre esta fase.");
            var questions = Session.Definition.quickQuestions;
            for (int i = 0; i < quickButtons.Length; i++)
            {
                bool has = i < questions.Length;
                quickButtons[i].gameObject.SetActive(has);
                if (has) quickButtons[i].GetComponentInChildren<TextMeshProUGUI>().text = questions[i];
            }
            RefreshChatControls();
            input.ActivateInputField();
        }

        private void ShowExit()
        {
            SetPage(exitPage);
            Select(exitPage.GetComponentInChildren<Button>());
        }

        /// <summary>
        /// Itens que o jogador tem. Eles são só visuais: o ícone é a representação inteira.
        /// <para>
        /// Os fragmentos aparecem mesmo faltando, porque são o objetivo declarado e Navin já os
        /// anuncia. Item narrativo que o jogador não tem não aparece de jeito nenhum — uma grade de
        /// vagas travadas entregaria quantos existem por linha e que há variantes a perder, que é
        /// exatamente o que o NavigatorContextBuilder evita ao nunca citar nó não alcançado.
        /// </para>
        /// </summary>
        private void ShowItems()
        {
            SetPage(itemsPage);
            foreach (Transform child in itemsPage.transform)
            {
                child.gameObject.SetActive(false); // Destroy only lands at the end of the frame
                Destroy(child.gameObject);
            }
            itemDetail = null;
            discardButton = null;

            if (Session == null || Session.Definition == null)
            {
                Label(itemsPage.transform, "Jogo pausado.", 18, TextAlignmentOptions.TopLeft, Vector2.zero, Vector2.zero);
                Select(continueButton);
                return;
            }

            var level = Session.Definition;
            var state = Session.State;
            var objective = ProgressSummary.ObjectiveItems(level);
            // One row for everything on the player: the bag first, then the kept extras (weapon, battle items).
            var owned = ProgressSummary.CarriedItems(level, state);
            owned.AddRange(ProgressSummary.KeptItems(level, state));

            itemDetail = Label(itemsPage.transform,
                "<color=#9FB8C0>Escolha um item para ler sobre ele.</color>",
                15, TextAlignmentOptions.BottomLeft, Vector2.zero, new Vector2(-190f, -ItemDetailTop));

            float y = 0f;
            if (objective.Count > 0) y = ItemSection(string.IsNullOrWhiteSpace(level.objectiveItemsTitle) ? "Fragmentos da tábua" : level.objectiveItemsTitle, objective, state, true, y);
            if (owned.Count > 0) ItemSection("Com você", owned, state, false, y);

            // "Largar aqui" appears when a carried tile is selected; mission items only.
            discardButton = ButtonAt(itemsPage.transform, "Largar aqui", 16, new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-170f, 0f), new Vector2(0f, 40f), null);
            discardButton.gameObject.SetActive(false);

            Select(continueButton);
        }

        private string Noun() =>
            Session != null && Session.Definition != null && !string.IsNullOrWhiteSpace(Session.Definition.objectiveItemNoun)
                ? Session.Definition.objectiveItemNoun : "fragmento";

        /// <summary>Desenha um título e sua grade de ícones. Devolve o topo da próxima seção.</summary>
        private float ItemSection(string title, List<KeyItem> items, QuestState state, bool showMissing, float y)
        {
            var header = Box(itemsPage.transform, "Section", new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0f, y - 22f), new Vector2(0f, y), Color.clear);
            Label(header, $"<color=#9FEFFF>{title}</color>", 15, TextAlignmentOptions.Left, Vector2.zero, Vector2.zero);
            y -= 28f;

            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i];
                bool has = state.Has(item.id);
                if (!has && !showMissing) continue;

                int column = i % ItemColumns;
                float x = column * (TileSize + TileGap);
                float top = y - i / ItemColumns * (TileSize + TileGap);
                var tile = Box(itemsPage.transform, "Item", new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(x, top - TileSize), new Vector2(x + TileSize, top), Tint(has ? 0.12f : 0.04f));
                Border(tile, 1f, Tint(has ? 0.5f : 0.18f));

                if (has && item.icon != null)
                {
                    var icon = Box(tile, "Icon", Vector2.zero, Vector2.one,
                        new Vector2(8f, 8f), new Vector2(-8f, -8f), Color.white).GetComponent<Image>();
                    icon.sprite = item.icon;
                    icon.preserveAspect = true;
                }
                else
                {
                    Label(tile, has ? "<color=#9FEFFF>•</color>" : "<color=#4E6B74>?</color>",
                        26, TextAlignmentOptions.Center, Vector2.zero, Vector2.zero);
                }

                string name = has ? item.displayName : "???";
                string detail = has
                    ? $"<b>{item.displayName}</b>\n<color=#9FB8C0>{item.description}</color>"
                    : $"<color=#9FB8C0>Você ainda não encontrou este {Noun()}.</color>";
                var button = tile.gameObject.AddComponent<Button>();
                tile.GetComponent<Image>().raycastTarget = true;
                var colors = button.colors;
                colors.normalColor = Color.white;
                colors.highlightedColor = new Color(1f, 1f, 1f, 0.6f);
                colors.selectedColor = new Color(1f, 1f, 1f, 0.6f);
                button.colors = colors;
                button.targetGraphic = tile.GetComponent<Image>();
                string itemId = item.id;
                button.onClick.AddListener(() =>
                {
                    if (itemDetail != null) itemDetail.text = detail;
                    if (discardButton == null) return;
                    bool carried = has && state.IsCarried(itemId);
                    discardButton.gameObject.SetActive(carried);
                    discardButton.onClick.RemoveAllListeners();
                    if (carried) discardButton.onClick.AddListener(() => { state.Discard(itemId); ShowItems(); });
                });

                var caption = Box(itemsPage.transform, "Caption", new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(x, top - TileSize - 20f), new Vector2(x + TileSize, top - TileSize), Color.clear);
                Label(caption, $"<color=#9FB8C0>{name}</color>", 11, TextAlignmentOptions.Top, Vector2.zero, Vector2.zero);
            }

            int rows = Mathf.CeilToInt(items.Count / (float)ItemColumns);
            return y - rows * (TileSize + TileGap) - 24f;
        }

        private void SetPage(GameObject page)
        {
            homePage.SetActive(page == homePage);
            questsPage.SetActive(page == questsPage);
            itemsPage.SetActive(page == itemsPage);
            chatPage.SetActive(page == chatPage);
            exitPage.SetActive(page == exitPage);
            journalPage.SetActive(page == journalPage);
        }

        private static void Select(Selectable selectable)
        {
            if (EventSystem.current != null && selectable != null) EventSystem.current.SetSelectedGameObject(selectable.gameObject);
        }

        // ---------- chat ----------

        private void Send()
        {
            string question = input.text.Trim();
            if (chat.Busy || question.Length == 0) return;
            input.text = "";
            AppendLine("Você", question);
            StartCoroutine(chat.Ask(Session, question, OnReply));
            RefreshChatControls();
        }

        private void AskQuick(int index)
        {
            if (chat.Busy || Session == null) return;
            var level = Session.Definition;
            string label = level.quickQuestions[index];
            // shortcut: quick buttons map to answers by position (0 next step, 1 missing, 2 learned); add an enum if levels need other questions.
            string answer = index == 0 ? ProgressSummary.WhatNow(level, Session.State)
                : index == 1 ? ProgressSummary.WhatsMissing(level, Session.State)
                : ProgressSummary.WhatLearned(level, Session.State);
            AppendLine("Você", label);
            StartCoroutine(chat.AskQuick(Session, label, answer, OnReply));
            RefreshChatControls();
        }

        private void OnReply(string reply)
        {
            if (!string.IsNullOrEmpty(chat.Notice)) log.Append($"<color=#9FB8C0><i>{chat.Notice}</i></color>\n\n");
            AppendLine(NavigatorName, reply);
            RefreshChatControls();
            if (IsOpen && chatPage.activeSelf) input.ActivateInputField();
        }

        private void AppendLine(string speaker, string text)
        {
            string color = speaker == "Você" ? "#FFFFFF" : "#9FEFFF";
            log.Append($"<color={color}><b>{speaker}:</b></color> <noparse>{text}</noparse>\n\n");
            chatLog.text = log.ToString();
        }

        private void RefreshChatControls()
        {
            sendButton.interactable = !chat.Busy;
            foreach (var b in quickButtons) b.interactable = !chat.Busy;
            if (!chat.Busy) chatLog.text = log.ToString();
        }

        // ---------- UI construction ----------

        private void BuildUi()
        {
            if (EventSystem.current == null && FindFirstObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            var canvasGo = new GameObject("Pause Hologram", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler),
                typeof(GraphicRaycaster), typeof(CanvasGroup));
            canvasGo.transform.SetParent(transform, false);
            canvas = canvasGo.GetComponent<Canvas>();
            // Screen overlay, so the hologram always draws over the arm and stays crisp at any distance.
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(Width / 0.95f, Height / screenFill);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand; // the panel always fits the screen
            group = canvasGo.GetComponent<CanvasGroup>();

            panel = new GameObject("Panel", typeof(RectTransform)).GetComponent<RectTransform>();
            panel.SetParent(canvasGo.transform, false);
            panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0.5f);
            panel.pivot = new Vector2(0.5f, 0f); // grows upward from its bottom edge, above the forearm
            panel.sizeDelta = new Vector2(Width, Height);

            var frame = Box(panel, "Frame", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.02f, 0.1f, 0.14f, 0.78f));
            Border(frame, 2f, Tint(0.9f));

            scanlines = new GameObject("Scanlines", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            Stretch(scanlines.rectTransform, frame, Vector2.zero, Vector2.zero);
            scanlines.texture = ScanlineTexture();
            scanlines.color = Tint(0.18f);
            scanlines.raycastTarget = false;

            string title = "ATLAS  //  " + (Session != null && Session.Definition != null ? Session.Definition.displayName.ToUpperInvariant() : "PAUSA");
            var header = Box(frame, "Header", new Vector2(0f, 1f), Vector2.one, new Vector2(24f, -46f), new Vector2(-24f, -10f), Color.clear);
            Label(header, title, 20, TextAlignmentOptions.Left, Vector2.zero, Vector2.zero).characterSpacing = 8f;
            Label(header, "PAUSADO", 16, TextAlignmentOptions.Right, Vector2.zero, Vector2.zero);
            Box(frame, "Divider", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(16f, -52f), new Vector2(-16f, -50f), Tint(0.6f));
            Box(frame, "Rail", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(206f, 20f), new Vector2(208f, -66f), Tint(0.4f));

            continueButton = MenuButton(frame, "Continuar", 0, Close);
            MenuButton(frame, "Quests", 1, ShowQuests);
            MenuButton(frame, "Itens", 2, ShowItems);
            navigatorButton = MenuButton(frame, "Navegador", 3, ShowChat);
            MenuButton(frame, "Diário", 4, ShowJournal);
            MenuButton(frame, "Sair do nível", 5, ShowExit);

            homePage = Page(frame, "Home");
            objectiveText = Label(homePage.transform, "", 20, TextAlignmentOptions.TopLeft, Vector2.zero, Vector2.zero);
            Label(homePage.transform, "<color=#9FB8C0><color=#9FEFFF>Esc</color> voltar ao jogo     <color=#9FEFFF>V</color> mostrar o caminho     " +
                "<color=#9FEFFF>E</color> falar / usar     <color=#9FEFFF>Shift</color> correr</color>", 14, TextAlignmentOptions.BottomLeft, Vector2.zero, Vector2.zero);

            questsPage = Page(frame, "Quests");
            itemsPage = Page(frame, "Items");
            journalPage = Page(frame, "Journal");

            chatPage = Page(frame, "Navigator");
            var logArea = Box(chatPage.transform, "Log", Vector2.zero, Vector2.one, new Vector2(0f, 96f), Vector2.zero, Tint(0.06f));
            logArea.gameObject.AddComponent<RectMask2D>();
            chatLog = Label(logArea, "", 17, TextAlignmentOptions.BottomLeft, new Vector2(10f, 8f), new Vector2(-10f, -8f));
            chatLog.overflowMode = TextOverflowModes.Overflow; // oldest lines scroll off the top under the mask
            quickButtons = new Button[3];
            for (int i = 0; i < quickButtons.Length; i++)
            {
                int index = i;
                float x0 = i / 3f, x1 = (i + 1) / 3f;
                quickButtons[i] = ButtonAt(chatPage.transform, "", 14, new Vector2(x0, 0f), new Vector2(x1, 0f),
                    new Vector2(i == 0 ? 0f : 4f, 52f), new Vector2(i == 2 ? 0f : -4f, 88f), () => AskQuick(index));
            }
            input = InputField(chatPage.transform);
            sendButton = ButtonAt(chatPage.transform, "Enviar", 16, new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-92f, 0f), new Vector2(0f, 44f), Send);

            exitPage = Page(frame, "Exit");
            Label(exitPage.transform, "Sair do nível?\n\n<size=16><color=#9FB8C0>O progresso desta fase será perdido e você volta para a seleção de regiões.</color></size>",
                22, TextAlignmentOptions.TopLeft, Vector2.zero, new Vector2(0f, 0f));
            ButtonAt(exitPage.transform, "Sim, sair", 18, Vector2.zero, Vector2.zero, new Vector2(0f, 0f), new Vector2(180f, 48f), ExitLevel);
            ButtonAt(exitPage.transform, "Cancelar", 18, Vector2.zero, Vector2.zero, new Vector2(196f, 0f), new Vector2(376f, 48f), ShowHome);

            beam = new GameObject("Hologram Beam").AddComponent<LineRenderer>();
            beam.transform.SetParent(transform, false);
            beam.positionCount = 2;
            beam.useWorldSpace = true;
            beam.material = new Material(Shader.Find("Sprites/Default"));
            beam.startColor = Tint(0.55f);
            beam.endColor = Tint(0.05f);
            beam.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private Color Tint(float alpha) => new Color(holoColor.r, holoColor.g, holoColor.b, alpha);

        private static void Stretch(RectTransform rt, Transform parent, Vector2 offsetMin, Vector2 offsetMax)
        {
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
        }

        private static RectTransform Box(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, Color color)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            var rt = image.rectTransform;
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            image.color = color;
            image.raycastTarget = false;
            return rt;
        }

        // uGUI Outline duplicates the whole filled quad, so edges are drawn as four thin boxes instead.
        private static void Border(Transform parent, float thickness, Color color)
        {
            Box(parent, "Edge", new Vector2(0f, 1f), Vector2.one, new Vector2(0f, -thickness), Vector2.zero, color);
            Box(parent, "Edge", Vector2.zero, new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, thickness), color);
            Box(parent, "Edge", Vector2.zero, new Vector2(0f, 1f), Vector2.zero, new Vector2(thickness, 0f), color);
            Box(parent, "Edge", new Vector2(1f, 0f), Vector2.one, new Vector2(-thickness, 0f), Vector2.zero, color);
        }

        private GameObject Page(Transform frame, string name)
        {
            var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            Stretch(rt, frame, new Vector2(226f, 20f), new Vector2(-24f, -66f));
            return rt.gameObject;
        }

        private TextMeshProUGUI Label(Transform parent, string text, float size, TextAlignmentOptions align, Vector2 offsetMin, Vector2 offsetMax)
        {
            var label = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            Stretch(label.rectTransform, parent, offsetMin, offsetMax);
            label.text = text;
            label.fontSize = size;
            label.alignment = align;
            label.color = Color.white;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.raycastTarget = false;
            return label;
        }

        private Button MenuButton(Transform frame, string text, int row, UnityEngine.Events.UnityAction onClick)
        {
            float top = -70f - row * 60f;
            return ButtonAt(frame, text, 19, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(20f, top - 48f), new Vector2(190f, top), onClick);
        }

        private Button ButtonAt(Transform parent, string text, float size, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 offsetMin, Vector2 offsetMax, UnityEngine.Events.UnityAction onClick)
        {
            return HoloStyle.Button(parent, text, size, anchorMin, anchorMax, offsetMin, offsetMax, holoColor, onClick);
        }

        private TMP_InputField InputField(Transform parent)
        {
            var rt = Box(parent, "Input", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(-100f, 44f), Tint(0.1f));
            rt.GetComponent<Image>().raycastTarget = true;
            Border(rt, 1f, Tint(0.6f));
            var viewport = new GameObject("Text Area", typeof(RectTransform), typeof(RectMask2D)).GetComponent<RectTransform>();
            Stretch(viewport, rt, new Vector2(10f, 4f), new Vector2(-10f, -4f));
            var placeholder = Label(viewport, "Pergunte ao Navegador...", 16, TextAlignmentOptions.Left, Vector2.zero, Vector2.zero);
            placeholder.color = new Color(1f, 1f, 1f, 0.4f);
            placeholder.fontStyle = FontStyles.Italic;
            var text = Label(viewport, "", 16, TextAlignmentOptions.Left, Vector2.zero, Vector2.zero);
            text.textWrappingMode = TextWrappingModes.NoWrap;

            var field = rt.gameObject.AddComponent<TMP_InputField>();
            field.textViewport = viewport;
            field.textComponent = text;
            field.placeholder = placeholder;
            field.characterLimit = NavigatorChat.MaxInputLength;
            field.lineType = TMP_InputField.LineType.SingleLine;
            field.richText = false;
            field.caretColor = holoColor;
            field.onSubmit.AddListener(_ => Send());
            return field;
        }

        private static Texture2D ScanlineTexture()
        {
            var texture = new Texture2D(1, 4, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Point };
            texture.SetPixels(new[] { Color.clear, Color.clear, Color.white, Color.clear });
            texture.Apply();
            return texture;
        }
    }
}
