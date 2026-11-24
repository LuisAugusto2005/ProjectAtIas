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
        private RectTransform panelRoot;
        private float flashUntil = -1f;
        private TextMeshProUGUI toastLabel;
        private readonly System.Collections.Generic.Queue<QuestToast> toasts = new System.Collections.Generic.Queue<QuestToast>();
        private float toastUntil = -1f;
        public const float ToastSeconds = 3f;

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
            session.State.TrackedChanged += OnChanged;
            session.State.Toast += OnToast;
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
            BattleStatus.Changed -= OnBattleChanged;
            if (session == null || session.State == null) return;
            session.State.NodeReached -= OnChanged;
            session.State.FlagChanged -= OnFlagChanged;
            session.State.TrackedChanged -= OnChanged;
            session.State.Toast -= OnToast;
        }

        private void OnChanged(string _) => Flash();
        private void OnFlagChanged(string flag, bool __) { if (!flag.StartsWith("dlg.")) Flash(); }

        /// <summary>O painel pisca uma vez quando algo muda: o mundo precisa reagir ao jogador.</summary>
        private void Flash()
        {
            flashUntil = Time.unscaledTime + flashSeconds;
            Refresh();
        }

        private void OnToast(QuestToast toast) => toasts.Enqueue(toast);

        private void UpdateToast()
        {
            if (toastLabel == null) return;
            if (toastLabel.gameObject.activeSelf && Time.unscaledTime > toastUntil) toastLabel.gameObject.SetActive(false);
            if (toastLabel.gameObject.activeSelf || toasts.Count == 0) return;
            var toast = toasts.Dequeue();
            string head = toast.Kind == ToastKind.NewQuest ? "Nova missão: "
                : toast.Kind == ToastKind.Completed ? "Missão concluída: " : "Objetivo atualizado: ";
            string color = toast.Kind == ToastKind.Completed ? "#9FFFB0" : HoloStyle.AccentHex;
            toastLabel.text = $"<color={color}><b>{head}</b></color>{toast.Text}";
            toastLabel.gameObject.SetActive(true);
            toastUntil = Time.unscaledTime + ToastSeconds;
        }

        private void Update()
        {
            UpdateToast();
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

            var view = QuestProgress.Tracker(level, state);
            if (view == null)
            {
                panelRoot.gameObject.SetActive(false);
                return;
            }
            panelRoot.gameObject.SetActive(true);

            string header = view.Total > 1 ? $"{view.Quest.title} ({view.Done}/{view.Total})" : view.Quest.title;
            string body;
            if (view.Choices != null)
                body = "Escolha um caminho:\n" + string.Join("\n", view.Choices.ConvertAll(c => "• " + c.title));
            else
                body = $"<b>{view.Child.title}</b>" + (view.Step != null ? $"\n{view.Step.objectiveText}" : "");
            label.text = $"<color={HoloStyle.AccentHex}><b>{header}</b></color>\n" +
                         $"<color={HoloStyle.DimHex}><size=15>{body}</size></color>";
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
            panelRoot = panel;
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

            // Toasts: top centre, never blocks input; unscaled so they still fade while paused.
            var toast = HoloStyle.Box(go.transform, "Toast", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(-250f, -130f), new Vector2(250f, -78f), Color.clear); // below the fragment slots, clear of the tracker panel
            toastLabel = HoloStyle.Label(toast, string.Empty, 20f, TextAlignmentOptions.Center, Vector2.zero, Vector2.zero);
            toastLabel.gameObject.SetActive(false);
        }
    }
}
