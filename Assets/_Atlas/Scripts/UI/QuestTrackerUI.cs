using System.Text.RegularExpressions;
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
        public float width = 300f;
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
        private CanvasGroup toastGroup;
        private RectTransform toastBox;
        private Vector2 toastHome;
        private float toastShownAt = -1f;
        private PlayerController player;
        private float dim = 1f, distanceIn;
        private string body = string.Empty, footer = string.Empty;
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
            if (toastLabel.gameObject.activeSelf)
            {
                // In over a quarter second rising 10 px, out over the last 0.4 s: a toast arrives, it does not pop.
                float age = Time.unscaledTime - toastShownAt, left = toastUntil - Time.unscaledTime;
                float t = Mathf.Clamp01(age / 0.25f);
                toastGroup.alpha = Mathf.Min(t * t * (3f - 2f * t), Mathf.Clamp01(left / 0.4f));
                toastBox.anchoredPosition = toastHome + new Vector2(0f, -10f * (1f - t * (2f - t)));
                if (left <= 0f) toastLabel.gameObject.SetActive(false);
            }
            if (toastLabel.gameObject.activeSelf || toasts.Count == 0) return;
            var toast = toasts.Dequeue();
            string head = toast.Kind == ToastKind.NewQuest ? "Nova missão: "
                : toast.Kind == ToastKind.Completed ? "Missão concluída: " : "Objetivo atualizado: ";
            string color = toast.Kind == ToastKind.Completed ? "#9FFFB0" : HoloStyle.AccentHex;
            toastLabel.text = $"<color={color}><b>{head}</b></color>{toast.Text}";
            toastLabel.gameObject.SetActive(true);
            toastShownAt = Time.unscaledTime;
            toastUntil = toastShownAt + ToastSeconds;
            toastGroup.alpha = 0f;
        }

        private void Update()
        {
            UpdateToast();
            if (group == null) return;
            // unscaled: o menu de pausa para o tempo, e o tracker continua atrás dele.
            float left = flashUntil - Time.unscaledTime;
            // Talking or solving a puzzle, the tracker steps back so it does not compete with the panel in front.
            if (player == null) player = FindFirstObjectByType<PlayerController>();
            bool busy = MinigameStatus.OwnsInput || (player != null && player.IsDialogueActive);
            dim = Mathf.MoveTowards(dim, busy ? 0.3f : 1f, Time.unscaledDeltaTime * 3f);
            group.alpha = (left > 0f ? Mathf.Lerp(1f, 0.45f, left / flashSeconds) : 1f) * dim;

            distanceIn -= Time.unscaledDeltaTime;
            if (distanceIn <= 0f)
            {
                distanceIn = 0.5f;
                UpdateFooter();
            }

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

            string kind = view.Quest.sideQuest ? "MISSÃO SECUNDÁRIA" : "MISSÃO PRINCIPAL";
            string count = view.Total > 1 ? $"  <color={HoloStyle.DimHex}>{view.Done}/{view.Total}</color>" : "";
            var text = new System.Text.StringBuilder();
            text.Append($"<size=11><color={HoloStyle.DimHex}><cspace=1.5>{kind}</cspace></color></size>\n");
            text.Append($"<size=15><color={HoloStyle.AccentHex}><b>{view.Quest.title}</b></color>{count}</size>\n");
            if (view.Choices != null)
            {
                text.Append($"<size=4>\n</size><size=14><color={HoloStyle.DimHex}>Escolha um caminho:</color></size>");
                foreach (var c in view.Choices) text.Append($"\n<size=15>  <color={HoloStyle.AccentHex}>›</color> {c.title}</size>");
            }
            else
            {
                // The step's own title ("A casa do rei") sat between the quest name and the objective
                // saying, in other words, what the line below already says.
                if (view.Step != null)
                    text.Append($"<size=4>\n</size><size=15><color={HoloStyle.DimHex}>{view.Step.objectiveText}</color></size>");
            }
            body = text.ToString();
            distanceIn = 0f; // the footer catches up on the next frame
            Compose();
        }

        /// <summary>
        /// The last line: how far the step is and that V draws the way there. Only when there is somewhere to go;
        /// "choose a path" and the duel have no single place.
        /// </summary>
        private void UpdateFooter()
        {
            string next = string.Empty;
            var trail = QuestTrail.Instance;
            if (panelRoot != null && panelRoot.gameObject.activeSelf && trail != null && player != null &&
                trail.TryGetDestination(out var destination))
            {
                var flat = destination - player.transform.position;
                flat.y = 0f;
                float metres = flat.magnitude;
                string where = metres < 8f ? "aqui perto" : $"a {Mathf.RoundToInt(metres / 5f) * 5} m";
                next = $"\n<size=12><color={HoloStyle.AccentHex}>›</color> <color={HoloStyle.DimHex}>{where}   " +
                       $"<color={HoloStyle.AccentHex}><b>V</b></color> guiar</color></size>";
            }
            if (next == footer) return;
            footer = next;
            Compose();
        }

        private static readonly Regex Colors = new Regex("</?color[^>]*>", RegexOptions.Compiled);

        private void Compose()
        {
            label.text = body + footer;
            // The chromatic ghost carries the same words with no colour, or it would draw opaque over the text.
            if (ghost != null) ghost.text = Colors.Replace(label.text, string.Empty);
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
            ghost = HoloStyle.Ghost(panel, 16f, TextAlignmentOptions.TopLeft,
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

            label = HoloStyle.Label(panel, string.Empty, 16f, TextAlignmentOptions.TopLeft,
                Vector2.zero, Vector2.zero);
            label.lineSpacing = -4f;
            // A faint dark rim: the dim objective line has to read over bright sand and sky, not only over the glass.
            label.outlineWidth = 0.18f;
            label.outlineColor = new Color32(6, 14, 18, 150);
            ghost.lineSpacing = -4f;

            // Toasts: top centre, never blocks input; unscaled so they still fade while paused.
            var toast = HoloStyle.Box(go.transform, "Toast", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(-250f, -130f), new Vector2(250f, -78f), Color.clear); // below the fragment slots, clear of the tracker panel
            toastBox = toast;
            toastHome = toast.anchoredPosition;
            toastGroup = toast.gameObject.AddComponent<CanvasGroup>();
            toastGroup.alpha = 0f;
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
