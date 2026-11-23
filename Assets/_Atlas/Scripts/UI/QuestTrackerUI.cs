using Atlas.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Atlas.UI
{
    /// <summary>
    /// Objetivo atual, no canto superior direito. Mesma linguagem do menu de pausa — vidro escuro,
    /// borda ciano, scanlines — via <see cref="HoloStyle"/>, porque antes era uma laje chapada que
    /// parecia de outro jogo.
    /// </summary>
    [DefaultExecutionOrder(-90)]
    public sealed class QuestTrackerUI : MonoBehaviour
    {
        public Color holoColor = HoloStyle.Accent;
        [Tooltip("Largura do painel, em pixels de referência do Canvas.")]
        public float width = 320f;
        [Tooltip("Quanto tempo o painel pisca ao mudar de objetivo.")]
        [Min(0f)] public float flashSeconds = 0.5f;

        private LevelSession session;
        private Canvas canvas;
        private CanvasGroup group;
        private RawImage scanlines;
        private TextMeshProUGUI label;
        private float flashUntil = -1f;

        private void Start()
        {
            session = LevelSession.Current;
            if (session == null || session.Definition == null)
            {
                gameObject.SetActive(false);
                return;
            }
            BuildUi();
            session.State.NodeReached += OnChanged;
            session.State.FlagChanged += OnFlagChanged;
            session.State.TrackedQuestChanged += OnChanged;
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
            if (session == null || session.State == null) return;
            session.State.NodeReached -= OnChanged;
            session.State.FlagChanged -= OnFlagChanged;
            session.State.TrackedQuestChanged -= OnChanged;
            BattleStatus.Changed -= OnBattleChanged;
        }

        private void OnChanged(string _) => Flash();
        private void OnFlagChanged(string _, bool __) => Flash();

        /// <summary>O painel pisca uma vez quando algo muda: o mundo precisa reagir ao jogador.</summary>
        private void Flash()
        {
            flashUntil = Time.unscaledTime + flashSeconds;
            Refresh();
        }

        private void Update()
        {
            if (group == null) return;
            // unscaled: o menu de pausa para o tempo, e o tracker continua atrás dele.
            float left = flashUntil - Time.unscaledTime;
            group.alpha = left > 0f ? 0.65f + 0.35f * Mathf.Abs(Mathf.Sin(left * 18f)) : 1f;
        }

        public void Refresh()
        {
            if (label == null) return;
            var level = session.Definition;
            var state = session.State;

            var quest = QuestProgress.Tracked(level, state);
            var subQuest = quest != null ? QuestProgress.CurrentSubQuest(level, state, quest) : null;
            if (subQuest == null)
            {
                canvas.gameObject.SetActive(false);
                return;
            }
            canvas.gameObject.SetActive(true);

            var node = QuestProgress.CurrentNode(level, state, subQuest);
            string objective = node != null && !string.IsNullOrWhiteSpace(node.objectiveText)
                ? node.objectiveText
                : subQuest.title;
            label.text = $"<color={HoloStyle.AccentHex}><b>{subQuest.title}</b></color>\n" +
                         $"<color={HoloStyle.DimHex}><size=15>{objective}</size></color>";
        }

        private void BuildUi()
        {
            var go = new GameObject("Quest Tracker", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(CanvasGroup));
            go.transform.SetParent(transform, false);

            canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20; // acima do balão do Navin (10), abaixo do diálogo (50) e da pausa (100)
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            group = go.GetComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;

            var panel = new GameObject("Panel", typeof(RectTransform)).GetComponent<RectTransform>();
            panel.SetParent(go.transform, false);
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(1f, 1f);
            panel.anchoredPosition = new Vector2(-16f, -16f);
            panel.sizeDelta = new Vector2(width, 0f);

            var frame = HoloStyle.Panel(panel, holoColor, 1.5f, out scanlines);
            // Sem rolagem aqui: o tracker fica na tela o tempo todo e um padrão andando cansa.
            scanlines.uvRect = new Rect(0f, 0f, 1f, 24f);

            var fitter = panel.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(14, 14, 11, 11);
            layout.childControlHeight = true;
            layout.childForceExpandHeight = false;
            // A moldura acompanha o painel em vez de entrar no layout vertical.
            frame.GetComponent<RectTransform>().SetAsFirstSibling();
            var ignore = frame.gameObject.AddComponent<LayoutElement>();
            ignore.ignoreLayout = true;

            label = HoloStyle.Label(panel, string.Empty, 16f, TextAlignmentOptions.TopRight,
                Vector2.zero, Vector2.zero);
        }
    }
}
