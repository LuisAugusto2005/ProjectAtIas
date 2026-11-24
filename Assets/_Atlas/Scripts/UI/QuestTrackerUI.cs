using Atlas.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Atlas.UI
{
    /// <summary>
    /// Objetivo atual, no canto superior direito. Sem moldura: é uma projeção, não uma janela —
    /// uma lavagem de vidro que se dissolve virando o centro da tela, um traço de destaque na
    /// beirada, scanlines quase invisíveis rolando devagar e um glitch de um quadro de vez em
    /// quando. Tudo vem de <see cref="HoloStyle.Holo"/>.
    /// <para>
    /// Mudar de objetivo não faz o painel pulsar nem escalar: ele escurece e sobe para o cheio uma
    /// vez, e o glitch dispara no mesmo instante. Pulso de painel lê como interface quebrada.
    /// </para>
    /// </summary>
    [DefaultExecutionOrder(-90)]
    public sealed class QuestTrackerUI : MonoBehaviour
    {
        public Color holoColor = HoloStyle.Accent;
        [Tooltip("Largura do painel, em pixels de referência do Canvas.")]
        public float width = 320f;
        [Tooltip("Quanto tempo o painel leva para subir ao cheio depois de mudar de objetivo.")]
        [Min(0f)] public float flashSeconds = 0.35f;
        [Tooltip("Velocidade das scanlines, em uv por segundo. Devagar: isto fica na tela sempre.")]
        [Min(0f)] public float scanlineSpeed = 0.04f;

        /// <summary>Respiro do texto dentro do painel. O fantasma usa os mesmos valores.</summary>
        private const float PadX = 14f, PadY = 11f;

        private LevelSession session;
        private Canvas canvas;
        private CanvasGroup group;
        private RawImage scanlines;
        private TextMeshProUGUI label, ghost;
        private HoloGlitch glitch;
        private RectTransform panelRoot;
        private float flashUntil = -1f;
        private TextMeshProUGUI toastLabel;
        private readonly System.Collections.Generic.Queue<QuestToast> toasts = new System.Collections.Generic.Queue<QuestToast>();
        private float toastUntil = -1f;
        public const float ToastSeconds = 3f;

        private void Start()
        {
            // Campo novo num componente que já estava gravado na cena carrega 0, não o
            // inicializador de C#. [Min] só vale no inspetor, e aqui 0 dividiria o fade.
            if (flashSeconds <= 0f) flashSeconds = 0.35f;
            if (scanlineSpeed <= 0f) scanlineSpeed = 0.04f;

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
            glitch.Fire();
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
            group.alpha = left > 0f ? Mathf.Lerp(1f, 0.45f, left / flashSeconds) : 1f;

            if (scanlines != null)
                scanlines.uvRect = new Rect(0f, Time.unscaledTime * -scanlineSpeed, 1f, 24f);
            glitch.Tick(panelRoot, scanlines, holoColor);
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

            var frame = HoloStyle.Holo(panel, holoColor, HoloEdge.Right, out scanlines);
            // O fantasma fica fora do layout, esticado no mesmo retângulo que o layout dá ao texto.
            ghost = HoloStyle.Ghost(panel, 16f, TextAlignmentOptions.TopRight,
                new Vector2(PadX, PadY), new Vector2(-PadX, -PadY), holoColor);
            Ignore(ghost.rectTransform);

            var fitter = panel.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var layout = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset((int)PadX, (int)PadX, (int)PadY, (int)PadY);
            layout.childControlHeight = true;
            layout.childForceExpandHeight = false;
            // A lavagem acompanha o painel em vez de entrar no layout vertical.
            Ignore(frame).SetAsFirstSibling();

            label = HoloStyle.Label(panel, string.Empty, 16f, TextAlignmentOptions.TopRight,
                Vector2.zero, Vector2.zero);

            // Toasts: top centre, never blocks input; unscaled so they still fade while paused.
            var toast = HoloStyle.Box(go.transform, "Toast", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(-250f, -130f), new Vector2(250f, -78f), Color.clear); // below the fragment slots, clear of the tracker panel
            toastLabel = HoloStyle.Label(toast, string.Empty, 20f, TextAlignmentOptions.Center, Vector2.zero, Vector2.zero);
            toastLabel.gameObject.SetActive(false);
        }

        private static RectTransform Ignore(RectTransform rt)
        {
            rt.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            return rt;
        }
    }
}
