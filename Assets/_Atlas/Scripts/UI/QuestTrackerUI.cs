using Atlas.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Atlas.UI
{
    /// <summary>Top-right HUD showing the current step of the tracked quest.</summary>
    [DefaultExecutionOrder(-90)]
    public sealed class QuestTrackerUI : MonoBehaviour
    {
        public Color holoColor = new Color(0.35f, 0.95f, 1f, 1f);
        [Tooltip("Largura do painel, em pixels de referência do Canvas.")]
        public float width = 320f;

        private Canvas canvas;
        private TextMeshProUGUI label;
        private LevelSession session;

        private void Start()
        {
            session = LevelSession.Current;
            BuildUi();
            if (session == null || session.Definition == null)
            {
                gameObject.SetActive(false);
                return;
            }
            session.State.NodeReached += OnNodeReached;
            session.State.FlagChanged += OnFlagChanged;
            session.State.TrackedQuestChanged += OnTrackedQuestChanged;
            BattleStatus.Changed += OnBattleChanged;
            OnBattleChanged(BattleStatus.InBattle);
            Refresh();
        }

        // The boss fight has its own HUD; the tracker steps aside meanwhile.
        private void OnBattleChanged(bool inBattle)
        {
            if (canvas != null) canvas.enabled = !inBattle;
        }

        private void OnDestroy()
        {
            if (session == null) return;
            session.State.NodeReached -= OnNodeReached;
            session.State.FlagChanged -= OnFlagChanged;
            session.State.TrackedQuestChanged -= OnTrackedQuestChanged;
            BattleStatus.Changed -= OnBattleChanged;
        }

        private void OnNodeReached(string nodeId) => Refresh();
        private void OnFlagChanged(string flag, bool value) => Refresh();
        private void OnTrackedQuestChanged(string questId) => Refresh();

        /// <summary>Redraws the panel. Public so whoever changes the tracked quest can force an update.</summary>
        public void Refresh()
        {
            var level = session.Definition;
            var state = session.State;
            var quest = QuestProgress.Tracked(level, state);
            var subQuest = quest != null ? QuestProgress.CurrentSubQuest(level, state, quest) : null;

            if (subQuest == null)
            {
                label.text = "";
                canvas.gameObject.SetActive(false);
                return;
            }

            canvas.gameObject.SetActive(true);
            var node = QuestProgress.CurrentNode(level, state, subQuest);
            string objective = node != null && !string.IsNullOrWhiteSpace(node.objectiveText)
                ? node.objectiveText
                : subQuest.title;
            label.text = $"<b>{subQuest.title}</b>\n{objective}";
        }

        private void BuildUi()
        {
            var canvasGo = new GameObject("Quest Tracker", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform, false);
            canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10; // below the pause hologram (sortingOrder 100)
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);

            var panel = new GameObject("Panel", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            panel.SetParent(canvasGo.transform, false);
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(1f, 1f);
            panel.anchoredPosition = new Vector2(-16f, -16f);
            panel.sizeDelta = new Vector2(width, 0f);
            var background = panel.GetComponent<Image>();
            background.color = new Color(0.02f, 0.1f, 0.14f, 0.6f);
            background.raycastTarget = false;

            var fitter = panel.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(12, 12, 10, 10);
            layout.childControlHeight = true;
            layout.childForceExpandHeight = false;

            label = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            label.transform.SetParent(panel, false);
            label.fontSize = 16f;
            label.alignment = TextAlignmentOptions.TopRight;
            label.color = new Color(holoColor.r, holoColor.g, holoColor.b, 0.95f);
            label.textWrappingMode = TextWrappingModes.Normal;
            label.raycastTarget = false;
        }
    }
}
