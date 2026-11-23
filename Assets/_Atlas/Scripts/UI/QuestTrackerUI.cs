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
    /// Mudar de objetivo não faz o painel pulsar: ele entra escuro e sobe para o cheio uma vez, e
    /// o glitch dispara no mesmo instante. Pulso de painel lê como interface quebrada.
    /// </para>
    /// </summary>
    [DefaultExecutionOrder(-90)]
    public sealed class QuestTrackerUI : MonoBehaviour
    {
        /// <summary>Respiro do texto dentro do painel. O fantasma usa os mesmos valores.</summary>
        private const float PadX = 14f, PadY = 11f;

        public Color holoColor = HoloStyle.Accent;
        [Tooltip("Largura do painel, em pixels de referência do Canvas.")]
        public float width = 320f;
        [Tooltip("Quanto tempo o painel leva para subir ao cheio depois de mudar de objetivo.")]
        [Min(0.01f)] public float flashSeconds = 0.35f;
        [Tooltip("Velocidade das scanlines, em texturas por segundo.")]
        public float scanlineSpeed = 0.04f;

        private LevelSession session;
        private Canvas canvas;
        private CanvasGroup group;
        private RectTransform panel;
        private RawImage scanlines;
        private TextMeshProUGUI label, ghost;
        private HoloGlitch glitch;
        private float flashUntil = -1f;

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

        /// <summary>O painel reacende uma vez quando algo muda: o mundo precisa reagir ao jogador.</summary>
        private void Flash()
        {
            flashUntil = Time.unscaledTime + flashSeconds;
            glitch.Fire();
            Refresh();
        }

        private void Update()
        {
            if (group == null) return;
            // unscaled: o menu de pausa para o tempo, e o tracker continua atrás dele.
            float left = flashUntil - Time.unscaledTime;
            group.alpha = left > 0f ? Mathf.Lerp(1f, 0.45f, left / flashSeconds) : 1f;

            if (scanlines != null)
                scanlines.uvRect = new Rect(0f, Time.unscaledTime * -scanlineSpeed, 1f, 24f);
            glitch.Tick(panel, scanlines, holoColor);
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
            // O fantasma leva o mesmo texto sem tags de cor, senão apareceria opaco por cima.
            ghost.text = $"<b>{subQuest.title}</b>\n<size=15>{objective}</size>";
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

            panel = new GameObject("Panel", typeof(RectTransform)).GetComponent<RectTransform>();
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
        }

        private static RectTransform Ignore(RectTransform rt)
        {
            rt.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            return rt;
        }
    }
}
