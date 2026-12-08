using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Atlas.Battle
{
    public sealed class BattleOption
    {
        public string label;
        public string detail;
        public string title;
        public string description;
        public bool enabled = true;
    }

    /// <summary>
    /// Battle screen in a painted-ink style: boss name and bar on top, the player's card at the bottom right,
    /// commands as brush strokes beside the character with a description panel, spoken lines, move banners,
    /// damage numbers and the quiz. Built at runtime like the pause menu, so a scene only needs BattleController.
    /// </summary>
    public sealed class BattleHud : MonoBehaviour
    {
        public static readonly Color Cream = new Color(0.96f, 0.92f, 0.84f);
        public static readonly Color Gold = new Color(0.88f, 0.7f, 0.38f);
        public static readonly Color Ink = new Color(0.04f, 0.035f, 0.035f);
        public static readonly Color Crimson = new Color(0.74f, 0.13f, 0.12f);
        public static readonly Color Lapis = new Color(0.27f, 0.48f, 0.92f);
        public static readonly Color NavinColor = new Color(0.62f, 0.93f, 1f);
        public static readonly Color Wrong = new Color(0.85f, 0.25f, 0.2f);

        /// <summary>Screen point (pixels) the command menu hangs from, usually right of the player's chest.</summary>
        public Func<Vector2?> menuAnchor;
        public Camera worldCamera;
        public bool IsChoosing { get; private set; }
        public bool IsAsking { get; private set; }
        /// <summary>The quiz result is on screen, waiting for Enter / A / a click (or Pick).</summary>
        public bool IsWaiting { get; private set; }
        /// <summary>Options of the open menu or quiz (for tests and mouse clicks).</summary>
        public int OptionCount => activeRows != null && activeOptions != null ? activeOptions.Count : 0;

        private TMP_FontAsset titleFont, bodyFont;
        private Canvas canvas;
        private RectTransform root;
        // Overlay canvases convert screen points without a camera; a camera-space canvas (previews) needs its camera.
        private Camera UiCamera => canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        private CanvasGroup bossGroup, playerGroup, menuGroup, describeGroup, lineGroup, bannerGroup, quizGroup, titleGroup, hintGroup;
        private float bossTarget, playerTarget, menuTarget, describeTarget, lineTarget, bannerTarget, quizTarget, titleTarget, hintTarget;
        private RawImage vignette;
        private Image fade, bossFlash, playerFlash;
        private RectTransform bossFill, bossGhost, playerFill, playerGhost, menuRoot, bannerRect;
        private readonly List<Image> marks = new List<Image>();
        private readonly List<float> markValues = new List<float>();
        private TextMeshProUGUI bossName, bossLabel, playerLabel, playerValue, status, describeTitle, describeBody;
        private TextMeshProUGUI speaker, line, banner, quizHeader, quizQuestion, quizFeedback, quizHint, titleMain, titleSub, hint, hintKey;
        private RawImage portrait;
        private Image portraitBack;
        private float bossFraction = 1f, bossShown = 1f, bossGhostShown = 1f, bossGhostDelay;
        private float playerFraction = 1f, playerShown = 1f, playerGhostShown = 1f, playerGhostDelay;
        private int playerValueTarget, playerMax = 1;
        private float playerValueShown;
        private float vignetteStrength;

        private readonly List<Row> commandRows = new List<Row>();
        private readonly List<Row> answerRows = new List<Row>();
        private List<Row> activeRows;
        private IList<BattleOption> activeOptions;
        private bool faceButtonMode;
        private int selected;
        private int pendingPick = int.MinValue;
        private float menuShownAt;

        private sealed class Row
        {
            public RectTransform rect;
            public CanvasGroup group;
            public Image ink, gold, ring;
            public TextMeshProUGUI glyph, label;
            public Vector2 basePosition;
            public float selectT, appearT, delay;
            public bool enabled = true;
            public Color feedback = Color.clear;
        }

        // ---------- setup ----------

        public void Build(TMP_FontAsset title, TMP_FontAsset body)
        {
            titleFont = title != null ? title : TMP_Settings.defaultFontAsset;
            bodyFont = body != null ? body : titleFont;
            if (EventSystem.current == null && FindFirstObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            var canvasGo = new GameObject("Battle HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 60;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            root = (RectTransform)canvasGo.transform;

            vignette = new GameObject("Vignette", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            Stretch(vignette.rectTransform, root);
            vignette.texture = BattleInk.Vignette;
            vignette.color = new Color(0f, 0f, 0f, 0f);
            vignette.raycastTarget = false;

            BuildBossHeader();
            BuildPlayerCard();
            BuildMenu();
            BuildDescription();
            BuildLine();
            BuildBanner();
            BuildQuiz();
            BuildTitle();
            BuildHint();

            fade = Img(root, "Fade", BattleInk.White, Color.black, Vector2.zero, Vector2.zero);
            Stretch(fade.rectTransform, root);
            fade.color = new Color(0f, 0f, 0f, 0f);
        }

        private void BuildBossHeader()
        {
            var header = Group(root, "Boss", new Vector2(0.5f, 1f), new Vector2(0f, -62f), new Vector2(1400f, 120f), out bossGroup);
            Img(header, "Ink", BattleInk.Patch(12), Ink * new Color(1f, 1f, 1f, 0.42f), new Vector2(0f, -4f), new Vector2(1560f, 190f));
            Img(header, "Hairline", BattleInk.Line, Cream * new Color(1f, 1f, 1f, 0.45f), new Vector2(0f, 20f), new Vector2(1260f, 3f));
            Img(header, "End L", BattleInk.Diamond, Cream, new Vector2(-636f, 20f), new Vector2(13f, 13f));
            Img(header, "End R", BattleInk.Diamond, Cream, new Vector2(636f, 20f), new Vector2(13f, 13f));
            var back = Img(header, "Bar", BattleInk.White, new Color(0.06f, 0.035f, 0.03f, 0.88f), new Vector2(0f, 20f), new Vector2(1000f, 12f)).rectTransform;
            Img(back, "Edge", BattleInk.White, Gold * new Color(1f, 1f, 1f, 0.6f), new Vector2(0f, 7f), new Vector2(1000f, 1.5f));
            Img(back, "Edge", BattleInk.White, Gold * new Color(1f, 1f, 1f, 0.6f), new Vector2(0f, -7f), new Vector2(1000f, 1.5f));
            bossGhost = Fill(back, "Ghost", new Color(1f, 0.9f, 0.75f, 0.85f));
            bossFill = Fill(back, "Fill", Crimson);
            Img(bossFill, "Sheen", BattleInk.White, new Color(1f, 0.55f, 0.45f, 0.35f), new Vector2(0f, 3f), new Vector2(0f, 3f)).rectTransform.SetAnchors(new Vector2(0f, 0.5f), new Vector2(1f, 0.5f));
            bossFlash = Img(back, "Flash", BattleInk.White, new Color(1f, 1f, 1f, 0f), Vector2.zero, Vector2.zero);
            Stretch(bossFlash.rectTransform, back);
            Img(header, "Crest", BattleInk.Diamond, Gold, new Vector2(0f, 36f), new Vector2(18f, 18f));
            Img(header, "Crest", BattleInk.DiamondFrame, Gold, new Vector2(0f, 36f), new Vector2(30f, 30f));
            bossLabel = Text(header, "Label", titleFont, 23f, Cream * new Color(1f, 1f, 1f, 0.9f), TextAlignmentOptions.Right, new Vector2(-516f, 21f), new Vector2(200f, 32f), new Vector2(1f, 0.5f));
            bossLabel.characterSpacing = 6f;
            bossName = Text(header, "Name", titleFont, 54f, Cream, TextAlignmentOptions.Center, new Vector2(0f, -26f), new Vector2(1200f, 70f));
            bossName.characterSpacing = 5f;
            bossName.fontStyle = FontStyles.Bold;
        }

        private void BuildPlayerCard()
        {
            var card = Group(root, "Player", new Vector2(1f, 0f), new Vector2(-330f, 128f), new Vector2(600f, 210f), out playerGroup);
            var backdrop = Img(card, "Ink", BattleInk.Patch(3), Ink * new Color(1f, 1f, 1f, 0.86f), new Vector2(10f, -4f), new Vector2(660f, 250f));
            backdrop.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -2f);

            portraitBack = Img(card, "Portrait Back", BattleInk.Diamond, new Color(0.12f, 0.1f, 0.09f, 1f), new Vector2(-196f, 6f), new Vector2(176f, 176f));
            var mask = Img(card, "Portrait Mask", BattleInk.Diamond, Color.white, new Vector2(-196f, 6f), new Vector2(170f, 170f));
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            portrait = new GameObject("Portrait", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            Stretch(portrait.rectTransform, mask.rectTransform);
            portrait.raycastTarget = false;
            portrait.enabled = false;
            Img(card, "Portrait Frame", BattleInk.DiamondFrame, Gold, new Vector2(-196f, 6f), new Vector2(184f, 184f));
            Img(card, "Portrait Pip", BattleInk.Diamond, Gold, new Vector2(-196f, -92f), new Vector2(16f, 16f));

            playerLabel = Text(card, "Label", titleFont, 18f, Cream * new Color(1f, 1f, 1f, 0.72f), TextAlignmentOptions.Left, new Vector2(-84f, 62f), new Vector2(360f, 28f), new Vector2(0f, 0.5f));
            playerLabel.characterSpacing = 5f;
            playerValue = Text(card, "Value", titleFont, 52f, Cream, TextAlignmentOptions.Left, new Vector2(-84f, 16f), new Vector2(360f, 64f), new Vector2(0f, 0.5f));
            playerValue.fontStyle = FontStyles.Bold;
            var back = Img(card, "Bar", BattleInk.White, new Color(0.03f, 0.04f, 0.08f, 0.9f), new Vector2(84f, -28f), new Vector2(336f, 11f)).rectTransform;
            Img(back, "Edge", BattleInk.White, Gold * new Color(1f, 1f, 1f, 0.55f), new Vector2(0f, 6.5f), new Vector2(336f, 1.5f));
            playerGhost = Fill(back, "Ghost", new Color(1f, 0.92f, 0.8f, 0.85f));
            playerFill = Fill(back, "Fill", Lapis);
            Img(playerFill, "Sheen", BattleInk.White, new Color(0.7f, 0.85f, 1f, 0.35f), new Vector2(0f, 3f), new Vector2(0f, 3f)).rectTransform.SetAnchors(new Vector2(0f, 0.5f), new Vector2(1f, 0.5f));
            playerFlash = Img(back, "Flash", BattleInk.White, new Color(1f, 1f, 1f, 0f), Vector2.zero, Vector2.zero);
            Stretch(playerFlash.rectTransform, back);
            status = Text(card, "Status", bodyFont, 23f, Gold, TextAlignmentOptions.Left, new Vector2(-84f, -62f), new Vector2(380f, 34f), new Vector2(0f, 0.5f));
            status.fontStyle = FontStyles.Italic;
            status.enableAutoSizing = true;
            status.fontSizeMin = 15f;
            status.fontSizeMax = 23f;
            status.rectTransform.sizeDelta = new Vector2(380f, 52f);
        }

        private void BuildMenu()
        {
            menuRoot = Group(root, "Commands", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10f, 10f), out menuGroup);
        }

        private void BuildDescription()
        {
            var panel = Group(root, "Description", new Vector2(1f, 0.5f), new Vector2(-300f, 70f), new Vector2(480f, 250f), out describeGroup);
            Img(panel, "Ink", BattleInk.Patch(5), Ink * new Color(1f, 1f, 1f, 0.84f), Vector2.zero, new Vector2(540f, 300f));
            describeTitle = Text(panel, "Title", titleFont, 42f, Cream, TextAlignmentOptions.Center, new Vector2(0f, 72f), new Vector2(440f, 56f));
            describeTitle.characterSpacing = 3f;
            describeTitle.textWrappingMode = TextWrappingModes.NoWrap;
            describeTitle.enableAutoSizing = true;
            describeTitle.fontSizeMin = 24f;
            describeTitle.fontSizeMax = 42f;
            Img(panel, "Rule", BattleInk.Line, Gold * new Color(1f, 1f, 1f, 0.8f), new Vector2(0f, 40f), new Vector2(300f, 2f));
            describeBody = Text(panel, "Body", bodyFont, 27f, Cream, TextAlignmentOptions.Top, new Vector2(0f, -36f), new Vector2(420f, 140f));
            describeBody.lineSpacing = -8f;
        }

        private void BuildLine()
        {
            var panel = Group(root, "Line", new Vector2(0.5f, 0f), new Vector2(0f, 120f), new Vector2(1200f, 150f), out lineGroup);
            Img(panel, "Ink", BattleInk.Patch(8), Ink * new Color(1f, 1f, 1f, 0.78f), Vector2.zero, new Vector2(1380f, 200f));
            speaker = Text(panel, "Speaker", titleFont, 27f, Gold, TextAlignmentOptions.Left, new Vector2(0f, 42f), new Vector2(1080f, 36f));
            speaker.characterSpacing = 5f;
            line = Text(panel, "Text", bodyFont, 36f, Cream, TextAlignmentOptions.TopLeft, new Vector2(0f, -22f), new Vector2(1080f, 96f));
            line.lineSpacing = -6f;
        }

        private void BuildBanner()
        {
            bannerRect = Group(root, "Banner", new Vector2(0.5f, 1f), new Vector2(0f, -190f), new Vector2(720f, 90f), out bannerGroup);
            Img(bannerRect, "Gold", BattleInk.Stroke(21), Gold * new Color(1f, 1f, 1f, 0.5f), new Vector2(10f, -8f), new Vector2(760f, 100f));
            Img(bannerRect, "Ink", BattleInk.Stroke(22), Ink * new Color(1f, 1f, 1f, 0.92f), Vector2.zero, new Vector2(760f, 100f));
            banner = Text(bannerRect, "Text", titleFont, 38f, Cream, TextAlignmentOptions.Center, new Vector2(-20f, 0f), new Vector2(640f, 60f));
            banner.characterSpacing = 4f;
        }

        private void BuildQuiz()
        {
            var panel = Group(root, "Quiz", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1920f, 1080f), out quizGroup);
            var shade = Img(panel, "Shade", BattleInk.SideShade, new Color(0f, 0f, 0f, 0.88f), Vector2.zero, Vector2.zero);
            Stretch(shade.rectTransform, panel);
            shade.rectTransform.offsetMin = new Vector2(-400f, -400f);
            shade.rectTransform.offsetMax = new Vector2(0f, 400f);
            quizHeader = Text(panel, "Header", titleFont, 26f, Gold, TextAlignmentOptions.Center, new Vector2(QuizColumn, 372f), new Vector2(980f, 40f));
            quizHeader.characterSpacing = 10f;
            Img(panel, "Rule", BattleInk.Line, Gold * new Color(1f, 1f, 1f, 0.8f), new Vector2(QuizColumn, 344f), new Vector2(520f, 2f));
            quizQuestion = Text(panel, "Question", bodyFont, 46f, Cream, TextAlignmentOptions.Center, new Vector2(QuizColumn, 240f), new Vector2(980f, 190f));
            quizQuestion.lineSpacing = -6f;
            quizFeedback = Text(panel, "Feedback", bodyFont, 30f, Cream, TextAlignmentOptions.Top, new Vector2(QuizColumn, -370f), new Vector2(1000f, 150f));
            quizHint = Text(panel, "Hint", titleFont, 20f, Cream * new Color(1f, 1f, 1f, 0.6f), TextAlignmentOptions.Center, new Vector2(QuizColumn, -490f), new Vector2(900f, 30f));
            quizHint.characterSpacing = 6f;
        }

        private void BuildTitle()
        {
            var panel = Group(root, "Title", new Vector2(0.5f, 0.5f), new Vector2(0f, -250f), new Vector2(1600f, 300f), out titleGroup);
            Img(panel, "Ink", BattleInk.Patch(14), Ink * new Color(1f, 1f, 1f, 0.72f), new Vector2(0f, 4f), new Vector2(1500f, 330f));
            Img(panel, "Rule", BattleInk.Line, Cream * new Color(1f, 1f, 1f, 0.7f), new Vector2(0f, 96f), new Vector2(900f, 2f));
            Img(panel, "Rule", BattleInk.Line, Cream * new Color(1f, 1f, 1f, 0.7f), new Vector2(0f, -86f), new Vector2(900f, 2f));
            Img(panel, "Crest", BattleInk.Diamond, Gold, new Vector2(0f, 96f), new Vector2(14f, 14f));
            titleMain = Text(panel, "Main", titleFont, 112f, Cream, TextAlignmentOptions.Center, new Vector2(0f, 20f), new Vector2(1600f, 140f));
            titleMain.characterSpacing = 10f;
            titleMain.fontStyle = FontStyles.Bold;
            // Long titles ("MEMÓRIA RESTAURADA") shrink to one line instead of wrapping out of the card.
            titleMain.textWrappingMode = TextWrappingModes.NoWrap;
            titleMain.enableAutoSizing = true;
            titleMain.fontSizeMin = 56f;
            titleMain.fontSizeMax = 112f;
            titleSub = Text(panel, "Sub", bodyFont, 40f, Gold, TextAlignmentOptions.Center, new Vector2(0f, -52f), new Vector2(1200f, 50f));
            titleSub.fontStyle = FontStyles.Italic;
        }

        private void BuildHint()
        {
            var panel = Group(root, "Hint", new Vector2(0f, 0f), new Vector2(170f, 64f), new Vector2(260f, 48f), out hintGroup);
            Img(panel, "Ring", BattleInk.Ring, Cream, new Vector2(-96f, 0f), new Vector2(48f, 48f));
            hintKey = Text(panel, "Key", titleFont, 17f, Cream, TextAlignmentOptions.Center, new Vector2(-96f, 1f), new Vector2(48f, 48f));
            hintKey.fontStyle = FontStyles.Bold;
            hint = Text(panel, "Text", titleFont, 26f, Cream, TextAlignmentOptions.Left, new Vector2(40f, 0f), new Vector2(220f, 44f));
            hint.characterSpacing = 3f;
            hint.text = "Voltar";
        }

        // ---------- per frame ----------

        private void Update()
        {
            float dt = Time.deltaTime;
            BattleInput.Track();
            Fade(bossGroup, bossTarget, 4f, dt);
            Fade(playerGroup, playerTarget, 4f, dt);
            Fade(menuGroup, menuTarget, 7f, dt);
            Fade(describeGroup, describeTarget, 6f, dt);
            Fade(lineGroup, lineTarget, 6f, dt);
            Fade(bannerGroup, bannerTarget, 5f, dt);
            Fade(quizGroup, quizTarget, 4f, dt);
            Fade(titleGroup, titleTarget, 2.2f, dt);
            Fade(hintGroup, hintTarget, 6f, dt);
            vignetteStrength = Mathf.MoveTowards(vignetteStrength, 0.55f * Mathf.Max(bossTarget, playerTarget) + 0.35f * quizTarget, dt * 1.5f);
            vignette.color = new Color(0f, 0f, 0f, vignetteStrength);
            if (bossGroup != null) ((RectTransform)bossGroup.transform).anchoredPosition = new Vector2(0f, -62f + (1f - bossGroup.alpha) * 40f);
            if (playerGroup != null) ((RectTransform)playerGroup.transform).anchoredPosition = new Vector2(-330f + (1f - playerGroup.alpha) * 60f, 128f);
            if (bannerRect != null) bannerRect.anchoredPosition = new Vector2((1f - bannerGroup.alpha) * -80f, -190f);

            UpdateBar(ref bossShown, ref bossGhostShown, ref bossGhostDelay, bossFraction, bossFill, bossGhost, dt);
            UpdateBar(ref playerShown, ref playerGhostShown, ref playerGhostDelay, playerFraction, playerFill, playerGhost, dt);
            bossFlash.color = new Color(1f, 1f, 1f, Mathf.MoveTowards(bossFlash.color.a, 0f, dt * 3f));
            playerFlash.color = new Color(1f, 1f, 1f, Mathf.MoveTowards(playerFlash.color.a, 0f, dt * 3f));
            for (int i = 0; i < marks.Count; i++)
                marks[i].color = bossShown <= markValues[i] + 0.001f ? Gold * new Color(0.5f, 0.5f, 0.5f, 0.6f) : Gold;

            playerValueShown = Mathf.MoveTowards(playerValueShown, playerValueTarget, dt * Mathf.Max(30f, Mathf.Abs(playerValueTarget - playerValueShown) * 6f));
            playerValue.text = $"{Mathf.RoundToInt(playerValueShown)}<size=55%><color=#C9BFAE>  /  {playerMax}</color></size>";

            if (menuAnchor != null && menuGroup.alpha > 0.001f)
            {
                var anchor = menuAnchor();
                if (anchor.HasValue && RectTransformUtility.ScreenPointToLocalPointInRectangle(root, anchor.Value, UiCamera, out var local))
                {
                    var half = root.rect.size * 0.5f;
                    local.x = Mathf.Clamp(local.x, -half.x + 60f, half.x - 1180f);
                    local.y = Mathf.Clamp(local.y, -half.y + 420f, half.y - 220f);
                    menuRoot.anchoredPosition = Vector2.Lerp(menuRoot.anchoredPosition, local, menuGroup.alpha < 0.05f ? 1f : 1f - Mathf.Exp(-10f * dt));
                }
            }
            AnimateRows(commandRows, dt, true);
            AnimateRows(answerRows, dt, false);
        }

        private static void Fade(CanvasGroup group, float target, float speed, float dt)
        {
            if (group == null) return;
            group.alpha = Mathf.MoveTowards(group.alpha, target, dt * speed);
            group.blocksRaycasts = group.interactable = target > 0.5f;
        }

        private static void UpdateBar(ref float shown, ref float ghost, ref float delay, float target, RectTransform fill, RectTransform ghostRect, float dt)
        {
            if (target > ghost) ghost = target; // healing: the ghost leads, the fill catches up
            shown = Mathf.Lerp(shown, target, 1f - Mathf.Exp(-14f * dt));
            if (ghost > shown + 0.0005f)
            {
                delay -= dt;
                if (delay <= 0f) ghost = Mathf.MoveTowards(ghost, shown, dt * 0.55f);
            }
            else ghost = shown;
            fill.anchorMax = new Vector2(Mathf.Clamp01(shown), 1f);
            ghostRect.anchorMax = new Vector2(Mathf.Clamp01(ghost), 1f);
        }

        private void AnimateRows(List<Row> rows, float dt, bool slanted)
        {
            bool visible = rows == activeRows;
            float since = Time.time - menuShownAt;
            for (int i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                if (!row.rect.gameObject.activeSelf) continue;
                bool on = visible && since >= row.delay;
                row.appearT = Mathf.MoveTowards(row.appearT, on ? 1f : 0f, dt * (on ? 5f : 8f));
                row.selectT = Mathf.MoveTowards(row.selectT, visible && i == selected && row.enabled ? 1f : 0f, dt * 9f);
                float e = 1f - Mathf.Pow(1f - row.appearT, 3f);
                row.rect.anchoredPosition = row.basePosition + new Vector2(Mathf.Lerp(slanted ? -70f : 0f, 0f, e) + 26f * row.selectT, slanted ? 0f : Mathf.Lerp(-20f, 0f, e));
                row.rect.localScale = Vector3.one * (1f + 0.045f * row.selectT);
                row.group.alpha = row.appearT * (row.enabled ? Mathf.Lerp(0.78f, 1f, row.selectT) : 0.45f);
                Color goldColor = row.feedback.a > 0f ? row.feedback : Gold;
                row.gold.color = goldColor * new Color(1f, 1f, 1f, row.feedback.a > 0f ? 0.85f : 0.6f * row.selectT);
                row.ring.color = (row.selectT > 0.5f ? Gold : Cream) * new Color(1f, 1f, 1f, row.enabled ? 1f : 0.5f);
                row.label.color = row.enabled ? Color.Lerp(Cream * new Color(1f, 1f, 1f, 0.92f), Color.white, row.selectT) : new Color(0.6f, 0.58f, 0.55f);
            }
        }

        // ---------- bars ----------

        public void SetupBars(string bossNameText, string bossBar, string playerBar, IList<float> phaseMarks, int bossMaxValue, int playerMaxValue)
        {
            bossName.text = bossNameText;
            bossLabel.text = bossBar;
            playerLabel.text = playerBar;
            playerMax = playerMaxValue;
            playerValueTarget = playerMaxValue;
            playerValueShown = playerMaxValue;
            bossFraction = bossShown = bossGhostShown = 1f;
            playerFraction = playerShown = playerGhostShown = 1f;
            foreach (var mark in marks) if (mark != null) Destroy(mark.transform.parent.gameObject);
            marks.Clear();
            markValues.Clear();
            var bar = bossFill.parent;
            foreach (float value in phaseMarks)
            {
                var holder = new GameObject("Mark", typeof(RectTransform)).GetComponent<RectTransform>();
                holder.SetParent(bar, false);
                holder.anchorMin = holder.anchorMax = new Vector2(value, 0.5f);
                holder.sizeDelta = new Vector2(24f, 24f);
                Img(holder, "Back", BattleInk.Diamond, Ink, Vector2.zero, new Vector2(24f, 24f));
                marks.Add(Img(holder, "Gem", BattleInk.Diamond, Gold, Vector2.zero, new Vector2(15f, 15f)));
                markValues.Add(value);
            }
            SetStatus("");
        }

        public void SetBoss(int value, int max)
        {
            float f = max > 0 ? Mathf.Clamp01((float)value / max) : 0f;
            if (f < bossFraction - 0.0001f) { bossGhostDelay = 0.45f; bossFlash.color = new Color(1f, 1f, 1f, 0.5f); }
            bossFraction = f;
        }

        public void SetPlayer(int value, int max)
        {
            float f = max > 0 ? Mathf.Clamp01((float)value / max) : 0f;
            if (f < playerFraction - 0.0001f) { playerGhostDelay = 0.45f; playerFlash.color = new Color(1f, 1f, 1f, 0.5f); }
            playerFraction = f;
            playerValueTarget = value;
            playerMax = max;
        }

        public void SetStatus(string text) => status.text = text ?? "";

        public void SetPortrait(Texture texture)
        {
            portrait.texture = texture;
            portrait.enabled = texture != null;
        }

        public void ShowBars(bool show) => bossTarget = playerTarget = show ? 1f : 0f;

        // ---------- commands ----------

        public void Pick(int index) => pendingPick = index;

        /// <summary>
        /// Shows options as brush strokes beside the player and waits for a choice (-1 = back).
        /// faceButtons: the gamepad picks with A / X / Y directly, like the glyphs shown.
        /// </summary>
        public IEnumerator Choose(IList<BattleOption> options, bool allowBack, bool faceButtons, Action<int> done)
        {
            activeOptions = options;
            faceButtonMode = faceButtons;
            activeRows = commandRows;
            while (commandRows.Count < options.Count) commandRows.Add(MakeRow(menuRoot, 520f, 94f, 30 + commandRows.Count, titleFont, 42f, -6f));
            for (int i = 0; i < commandRows.Count; i++)
            {
                var row = commandRows[i];
                bool used = i < options.Count;
                row.rect.gameObject.SetActive(used);
                if (!used) continue;
                row.label.text = string.IsNullOrEmpty(options[i].detail) ? options[i].label
                    : options[i].label + "<size=62%><color=#E0B35F>   " + options[i].detail + "</color></size>";
                row.enabled = options[i].enabled;
                row.basePosition = new Vector2(260f + i * 44f, -i * 100f);
                row.delay = i * 0.06f;
                row.appearT = 0f;
                row.feedback = Color.clear;
            }
            selected = Mathf.Max(0, IndexOfEnabled(options, 0, 1));
            menuShownAt = Time.time;
            menuTarget = 1f;
            describeTarget = 1f;
            hintTarget = allowBack ? 1f : 0f;
            IsChoosing = true;
            pendingPick = int.MinValue;

            int result = int.MinValue;
            while (result == int.MinValue)
            {
                RefreshGlyphs(commandRows, options.Count);
                ShowDescription(options[selected]);
                yield return null;
                if (pendingPick != int.MinValue)
                {
                    if ((pendingPick == -1 && allowBack) || (pendingPick >= 0 && pendingPick < options.Count && options[pendingPick].enabled)) result = pendingPick;
                    pendingPick = int.MinValue;
                    continue;
                }
                if (Time.time - menuShownAt < 0.12f) continue; // the key that opened this menu must not choose in it
                if (BattleInput.Up) Step(options, -1);
                if (BattleInput.Down) Step(options, 1);
                int number = BattleInput.Number();
                if (number >= 0 && number < options.Count && options[number].enabled) result = selected = number;
                if (faceButtons)
                {
                    int face = BattleInput.FaceButton();
                    if (face >= 0 && face < options.Count && options[face].enabled) result = selected = face;
                    if (BattleInput.PadSouth && options[0].enabled) result = selected = 0;
                }
                else if (BattleInput.PadSouth && options[selected].enabled) result = selected;
                if (BattleInput.KeyConfirm && options[selected].enabled) result = selected;
                if (allowBack && BattleInput.Back) result = -1;
            }
            IsChoosing = false;
            if (result >= 0) yield return Flourish(commandRows[result]);
            activeRows = null;
            menuTarget = describeTarget = hintTarget = 0f;
            done(result);
        }

        public void HideMenu()
        {
            activeRows = null;
            menuTarget = describeTarget = hintTarget = 0f;
        }

        private IEnumerator Flourish(Row row)
        {
            row.feedback = Gold;
            for (float t = 0f; t < 0.16f; t += Time.deltaTime)
            {
                row.rect.localScale = Vector3.one * (1.045f + 0.06f * Mathf.Sin(t / 0.16f * Mathf.PI));
                yield return null;
            }
            row.feedback = Color.clear;
        }

        private void Step(IList<BattleOption> options, int direction)
        {
            int next = IndexOfEnabled(options, selected + direction, direction);
            if (next >= 0) selected = next;
        }

        private static int IndexOfEnabled(IList<BattleOption> options, int start, int direction)
        {
            for (int i = start; i >= 0 && i < options.Count; i += direction)
                if (options[i].enabled) return i;
            return -1;
        }

        private void ShowDescription(BattleOption option)
        {
            describeTitle.text = option.title ?? option.label;
            describeBody.text = option.description ?? "";
        }

        private void RefreshGlyphs(List<Row> rows, int count)
        {
            string[] pad = { "A", "X", "Y" };
            for (int i = 0; i < count && i < rows.Count; i++)
            {
                string glyph;
                if (BattleInput.UsingGamepad)
                    glyph = faceButtonMode && rows == commandRows ? (i < pad.Length ? pad[i] : "") : i == selected ? "A" : "";
                else glyph = (i + 1).ToString();
                rows[i].glyph.text = glyph;
            }
            hintKey.text = BattleInput.UsingGamepad ? "B" : "Esc";
        }

        // ---------- quiz ----------

        /// <summary>Shows a question with its answers (already in display order) and waits for one.</summary>
        public IEnumerator AskQuestion(string header, string question, IList<string> answers, Action<int> done)
        {
            quizHeader.text = header;
            quizQuestion.text = question;
            quizFeedback.text = "";
            quizHint.text = "";
            while (answerRows.Count < answers.Count) answerRows.Add(MakeRow(QuizRoot, 900f, 84f, 50 + answerRows.Count, bodyFont, 33f, -1.5f));
            for (int i = 0; i < answerRows.Count; i++)
            {
                var row = answerRows[i];
                bool used = i < answers.Count;
                row.rect.gameObject.SetActive(used);
                if (!used) continue;
                row.label.text = answers[i];
                row.enabled = true;
                row.basePosition = new Vector2(QuizColumn + (i % 2) * 24f - 12f, 90f - i * 98f);
                row.delay = 0.35f + i * 0.08f;
                row.appearT = 0f;
                row.feedback = Color.clear;
            }
            var options = new List<BattleOption>();
            foreach (var a in answers) options.Add(new BattleOption { label = a });
            activeOptions = options;
            faceButtonMode = false;
            activeRows = answerRows;
            selected = 0;
            menuShownAt = Time.time;
            quizTarget = 1f;
            playerTarget = 0f;
            IsAsking = true;
            pendingPick = int.MinValue;

            int result = int.MinValue;
            while (result == int.MinValue)
            {
                RefreshGlyphs(answerRows, answers.Count);
                yield return null;
                if (pendingPick != int.MinValue)
                {
                    if (pendingPick >= 0 && pendingPick < answers.Count) result = pendingPick;
                    pendingPick = int.MinValue;
                    continue;
                }
                if (Time.time - menuShownAt < 0.45f) continue;
                if (BattleInput.Up) Step(options, -1);
                if (BattleInput.Down) Step(options, 1);
                int number = BattleInput.Number();
                if (number >= 0 && number < answers.Count) result = selected = number;
                if (BattleInput.KeyConfirm || BattleInput.PadSouth) result = selected;
            }
            IsAsking = false;
            done(result);
        }

        /// <summary>Marks the right answer (and the chosen wrong one), shows Navin's explanation, waits for a key.</summary>
        public IEnumerator RevealAnswer(int chosen, int correct, string feedback, float minimum)
        {
            for (int i = 0; i < answerRows.Count; i++)
            {
                var row = answerRows[i];
                row.feedback = i == correct ? Gold : i == chosen ? Wrong : Color.clear;
                row.enabled = i == correct || i == chosen;
            }
            selected = -1;
            quizFeedback.text = feedback;
            yield return Reveal(quizFeedback, 70f);
            float start = Time.time;
            while (Time.time - start < minimum) yield return null;
            quizHint.text = BattleInput.UsingGamepad ? "A  —  continuar" : "Enter  —  continuar";
            IsWaiting = true;
            pendingPick = int.MinValue;
            while (!(BattleInput.Skip || pendingPick != int.MinValue)) yield return null;
            IsWaiting = false;
            pendingPick = int.MinValue;
            quizHint.text = "";
        }

        public void HideQuiz()
        {
            quizTarget = 0f;
            playerTarget = bossTarget;
            activeRows = null;
        }

        // ---------- lines, banners, numbers, titles ----------

        /// <summary>Spoken line with a typewriter reveal. Advances by itself, or sooner on Enter / A / click.</summary>
        public IEnumerator Say(string who, string text, Color whoColor, float hold = -1f)
        {
            if (string.IsNullOrWhiteSpace(text)) yield break;
            speaker.text = who.ToUpperInvariant();
            speaker.color = whoColor;
            line.text = text;
            lineTarget = 1f;
            yield return Reveal(line, 48f);
            float wait = hold >= 0f ? hold : Mathf.Clamp(0.9f + text.Length * 0.03f, 1.6f, 4.5f);
            for (float t = 0f; t < wait; t += Time.deltaTime)
            {
                if (t > 0.2f && BattleInput.Skip) break;
                yield return null;
            }
        }

        public void HideLine() => lineTarget = 0f;

        private IEnumerator Reveal(TextMeshProUGUI label, float charsPerSecond)
        {
            label.maxVisibleCharacters = 0;
            label.ForceMeshUpdate();
            int total = label.textInfo.characterCount;
            float shown = 0f;
            while (shown < total)
            {
                shown += Time.deltaTime * charsPerSecond;
                if (shown > 3f && BattleInput.Skip) shown = total;
                label.maxVisibleCharacters = Mathf.Min(total, Mathf.CeilToInt(shown));
                yield return null;
            }
            label.maxVisibleCharacters = int.MaxValue;
        }

        public IEnumerator Banner(string text, float hold)
        {
            banner.text = text;
            bannerTarget = 1f;
            yield return new WaitForSeconds(hold);
            bannerTarget = 0f;
        }

        public void ShowBanner(string text) { banner.text = text; bannerTarget = 1f; }
        public void HideBanner() => bannerTarget = 0f;

        public IEnumerator TitleCard(string main, string sub, float hold)
        {
            titleMain.text = main;
            titleSub.text = sub ?? "";
            titleTarget = 1f;
            for (float t = 0f; t < hold + 0.45f; t += Time.deltaTime)
            {
                if (t > 1f && BattleInput.Skip) break;
                yield return null;
            }
            titleTarget = 0f;
            yield return new WaitForSeconds(0.45f);
        }

        public IEnumerator FadeTo(float alpha, float seconds)
        {
            float from = fade.color.a;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                fade.color = new Color(0f, 0f, 0f, Mathf.Lerp(from, alpha, t / seconds));
                yield return null;
            }
            fade.color = new Color(0f, 0f, 0f, alpha);
        }

        /// <summary>Floating number over a world point. kind: 0 normal, 1 critical, 2 heal, 3 hurt (player), 4 small note.</summary>
        public void PopNumber(Vector3 world, string text, int kind)
        {
            Color color = kind == 1 ? new Color(1f, 0.83f, 0.45f) : kind == 2 ? new Color(0.6f, 1f, 0.75f) : kind == 3 ? new Color(1f, 0.55f, 0.5f) : Cream;
            float size = kind == 1 ? 96f : kind == 2 ? 54f : kind == 4 ? 36f : 72f;
            var label = Text(root, "Number", titleFont, size, color, TextAlignmentOptions.Center, Vector2.zero, new Vector2(900f, 140f));
            label.fontStyle = FontStyles.Bold;
            // One line, never broken mid-word: "MEMÓRIA!" at 96 pt bold is wider than a number's box.
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Overflow;
            label.outlineWidth = 0.28f;
            label.outlineColor = new Color32(24, 14, 10, 255);
            var material = label.fontMaterial; // per-label instance
            material.EnableKeyword(ShaderUtilities.Keyword_Underlay);
            material.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0f, 0f, 0f, 0.7f));
            material.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.8f);
            material.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.6f);
            material.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.4f);
            label.text = text;
            StartCoroutine(Float(label, world, new Vector2(UnityEngine.Random.Range(-50f, 50f), 0f), kind == 1));
        }

        private IEnumerator Float(TextMeshProUGUI label, Vector3 world, Vector2 jitter, bool big)
        {
            float life = big ? 1.6f : 1.15f;
            for (float t = 0f; t < life; t += Time.deltaTime)
            {
                var cam = worldCamera != null ? worldCamera : Camera.main;
                if (cam != null)
                {
                    Vector3 screen = cam.WorldToScreenPoint(world);
                    label.enabled = screen.z > 0f;
                    if (RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, UiCamera, out var local))
                        label.rectTransform.anchoredPosition = local + jitter + new Vector2(0f, 40f + 120f * (1f - Mathf.Pow(1f - t / life, 2f)));
                }
                float pop = t < 0.14f ? Mathf.Lerp(1.7f, 1f, t / 0.14f) : 1f;
                label.rectTransform.localScale = Vector3.one * pop;
                label.alpha = t > life - 0.35f ? (life - t) / 0.35f : 1f;
                yield return null;
            }
            Destroy(label.gameObject);
        }

        // ---------- builders ----------

        private RectTransform QuizRoot => (RectTransform)quizGroup.transform;
        private const float QuizColumn = -440f; // centre of the quiz column; the boss stays visible on the right

        private Row MakeRow(Transform parent, float width, float height, int seed, TMP_FontAsset font, float labelSize, float tilt)
        {
            var row = new Row();
            var go = new GameObject("Row", typeof(RectTransform), typeof(CanvasGroup));
            row.rect = (RectTransform)go.transform;
            row.rect.SetParent(parent, false);
            row.rect.anchorMin = row.rect.anchorMax = new Vector2(0.5f, 0.5f);
            row.rect.pivot = new Vector2(0.5f, 0.5f);
            row.rect.sizeDelta = new Vector2(width, height);
            row.rect.localRotation = Quaternion.Euler(0f, 0f, tilt);
            row.group = go.GetComponent<CanvasGroup>();
            row.group.alpha = 0f;

            float left = -width * 0.5f;
            row.gold = Img(row.rect, "Gold", BattleInk.Stroke(seed + 100), Gold, new Vector2(10f, -7f), new Vector2(width * 1.04f, height * 1.25f));
            row.ink = Img(row.rect, "Ink", BattleInk.Stroke(seed), Ink * new Color(1f, 1f, 1f, 0.93f), Vector2.zero, new Vector2(width, height * 1.18f));
            row.ink.raycastTarget = true;
            row.ring = Img(row.rect, "Ring", BattleInk.Ring, Cream, new Vector2(left + 48f, 2f), new Vector2(50f, 50f));
            row.glyph = Text(row.rect, "Glyph", titleFont, 24f, Cream, TextAlignmentOptions.Center, new Vector2(left + 48f, 3f), new Vector2(50f, 50f));
            row.glyph.fontStyle = FontStyles.Bold;
            row.label = Text(row.rect, "Label", font, labelSize, Cream, TextAlignmentOptions.Left, new Vector2(28f, 2f), new Vector2(width - 128f, height));
            row.label.characterSpacing = font == titleFont ? 3f : 0f;
            row.label.textWrappingMode = TextWrappingModes.NoWrap;
            row.label.overflowMode = TextOverflowModes.Ellipsis;
            row.label.enableAutoSizing = true; // long names (fragments, answers) shrink instead of being cut
            row.label.fontSizeMin = labelSize * 0.6f;
            row.label.fontSizeMax = labelSize;

            var pointer = go.AddComponent<BattlePointer>();
            pointer.onEnter = () =>
            {
                var rows = parent == menuRoot ? commandRows : answerRows;
                int i = rows.IndexOf(row);
                if (activeRows == rows && i >= 0 && row.enabled) selected = i;
            };
            pointer.onClick = () =>
            {
                var rows = parent == menuRoot ? commandRows : answerRows;
                int i = rows.IndexOf(row);
                if (activeRows == rows && i >= 0) Pick(i);
            };
            return row;
        }

        private RectTransform Group(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, out CanvasGroup group)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasGroup));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            group = go.GetComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = group.interactable = false;
            return rt;
        }

        private static Image Img(Transform parent, string name, Sprite sprite, Color color, Vector2 position, Vector2 size)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            var rt = image.rectTransform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static RectTransform Fill(RectTransform bar, string name, Color color)
        {
            var image = Img(bar, name, BattleInk.White, color, Vector2.zero, Vector2.zero);
            var rt = image.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0f, 0.5f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        private static void Stretch(RectTransform rt, Transform parent)
        {
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        private static TextMeshProUGUI Text(Transform parent, string name, TMP_FontAsset font, float size, Color color, TextAlignmentOptions align,
            Vector2 position, Vector2 box, Vector2? pivot = null)
        {
            var label = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            var rt = label.rectTransform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = pivot ?? new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = position;
            rt.sizeDelta = box;
            if (font != null) label.font = font;
            label.fontSize = size;
            label.color = color;
            label.alignment = align;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.raycastTarget = false;
            return label;
        }
    }

    internal static class RectExtensions
    {
        public static void SetAnchors(this RectTransform rt, Vector2 min, Vector2 max)
        {
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = new Vector2(0f, rt.offsetMin.y);
            rt.offsetMax = new Vector2(0f, rt.offsetMax.y);
        }
    }

    /// <summary>Mouse hover and click on a command or answer stroke.</summary>
    public sealed class BattlePointer : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
    {
        public Action onEnter, onClick;
        public void OnPointerEnter(PointerEventData eventData) => onEnter?.Invoke();
        public void OnPointerClick(PointerEventData eventData) => onClick?.Invoke();
    }
}
