using Atlas.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Atlas.UI
{
    /// <summary>
    /// O que está na mão, no canto inferior direito. Uma vaga só, porque é uma por missão.
    /// <para>
    /// Some quando a mão está vazia, em vez de mostrar um quadrado cinza: uma vaga permanentemente
    /// vazia é ruído num jogo que é andar e conversar. Ela aparece ao receber e some ao entregar,
    /// e esse aparecer/sumir é o retorno — é como o jogador sabe que a missão virou. Entra
    /// deslizando da direita com um fade curto; o painel não escala, porque escalar painel lê como
    /// interface quebrada.
    /// </para>
    /// </summary>
    [DefaultExecutionOrder(-90)]
    public sealed class CarriedItemHud : MonoBehaviour
    {
        public Color holoColor = HoloStyle.Accent;
        [Min(32f)] public float tileSize = 84f;
        [Tooltip("Quanto tempo a vaga leva para entrar, deslizando da direita.")]
        [Min(0.01f)] public float enterSeconds = 0.25f;
        [Tooltip("De quantos pixels à direita a vaga entra.")]
        public float enterSlide = 8f;
        [Tooltip("Quanto tempo a recusa (mãos ocupadas) fica na tela.")]
        [Min(0f)] public float refusalSeconds = 2.5f;
        [Tooltip("Velocidade das scanlines, em texturas por segundo.")]
        public float scanlineSpeed = 0.04f;

        private LevelSession session;
        private RectTransform panel;
        private CanvasGroup panelGroup;
        private RawImage scanlines;
        private Image icon;
        private TextMeshProUGUI nameLabel, nameGhost;
        private TextMeshProUGUI refusalLabel;
        private Vector2 panelHome;
        private float enterUntil = -1f, refusalUntil = -1f;

        private void Start()
        {
            // Campo novo num componente que já estava gravado na cena carrega 0, não o
            // inicializador de C# — e com 0 o deslize dividiria por zero. [Min] só vale no inspetor.
            if (enterSeconds <= 0f) enterSeconds = 0.25f;
            if (Mathf.Approximately(enterSlide, 0f)) enterSlide = 8f;
            if (scanlineSpeed <= 0f) scanlineSpeed = 0.04f;

            session = LevelSession.Current;
            if (session == null || session.Definition == null)
            {
                gameObject.SetActive(false);
                return;
            }
            BuildUi();
            session.State.ItemCarried += OnCarried;
            session.State.ItemDropped += OnDropped;
            session.State.CarryRefused += OnRefused;
            Refresh();
        }

        private void OnDestroy()
        {
            if (session?.State == null) return;
            session.State.ItemCarried -= OnCarried;
            session.State.ItemDropped -= OnDropped;
            session.State.CarryRefused -= OnRefused;
        }

        private void OnCarried(string _) { enterUntil = Time.unscaledTime + enterSeconds; Refresh(); }
        private void OnDropped(string _) => Refresh();

        private void OnRefused(string id)
        {
            var item = session.Definition.FindItem(id);
            string what = item != null ? item.displayName : "isso";
            refusalLabel.text = $"<color={HoloStyle.DimHex}>Suas mãos estão ocupadas. " +
                                $"Termine o que começou antes de pegar {what.ToLowerInvariant()}.</color>";
            refusalUntil = Time.unscaledTime + refusalSeconds;
            refusalLabel.gameObject.SetActive(true);
        }

        private void Update()
        {
            if (panel == null) return;

            // A entrada é um deslize curto da direita, não um pulso: a vaga aparecer já é o aviso.
            float entering = enterUntil - Time.unscaledTime;
            float t = entering > 0f ? 1f - entering / enterSeconds : 1f;
            panel.anchoredPosition = panelHome + new Vector2(enterSlide * (1f - t), 0f);
            panelGroup.alpha = t;

            if (scanlines != null)
                scanlines.uvRect = new Rect(0f, Time.unscaledTime * -scanlineSpeed, 1f, 6f);

            if (refusalLabel != null && refusalLabel.gameObject.activeSelf && Time.unscaledTime > refusalUntil)
                refusalLabel.gameObject.SetActive(false);

            // A brasa esfria na tela antes de apagar no mundo: o ícone perde o fogo e, no fim,
            // respira devagar. É o único pulso que sobrou na interface, porque é o único que
            // informa — um cronômetro acabando — em vez de só chamar atenção.
            if (icon == null || !icon.enabled) return;
            float remaining = session.State.CarriedRemaining01;
            if (remaining >= 1f)
            {
                icon.color = Color.white;
                return;
            }
            var cold = new Color(0.45f, 0.47f, 0.5f);
            float urgency = remaining < 0.15f
                ? 0.94f + 0.06f * Mathf.Sin(Time.unscaledTime * 2.5f)
                : 1f;
            icon.color = Color.Lerp(cold, Color.white, remaining) * urgency;
        }

        public void Refresh()
        {
            var carried = ProgressSummary.CarriedItem(session.Definition, session.State);
            panel.gameObject.SetActive(carried != null);
            if (carried == null) return;

            nameLabel.text = $"<color={HoloStyle.AccentHex}>{carried.displayName}</color>";
            nameGhost.text = carried.displayName;
            if (icon != null)
            {
                icon.sprite = carried.icon;
                icon.enabled = carried.icon != null;
            }
        }

        private void BuildUi()
        {
            var go = new GameObject("Carried Item HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            go.transform.SetParent(transform, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            panel = new GameObject("Carried", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            panel.SetParent(go.transform, false);
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(1f, 0f);
            panel.anchoredPosition = panelHome = new Vector2(-16f, 16f);
            panel.sizeDelta = new Vector2(tileSize, tileSize);
            panelGroup = panel.GetComponent<CanvasGroup>();
            panelGroup.interactable = false;
            panelGroup.blocksRaycasts = false;

            HoloStyle.Holo(panel, holoColor, HoloEdge.Right, out scanlines);
            icon = HoloStyle.Box(panel, "Icon", Vector2.zero, Vector2.one,
                new Vector2(9f, 9f), new Vector2(-9f, -9f), Color.white).GetComponent<Image>();
            icon.preserveAspect = true;

            // O nome fica à esquerda da vaga, para não empurrar a vaga para dentro da tela.
            var caption = HoloStyle.Box(panel, "Caption", new Vector2(0f, 0f), new Vector2(0f, 1f),
                new Vector2(-260f, 0f), new Vector2(-8f, 0f), Color.clear);
            nameGhost = HoloStyle.Ghost(caption, 15f, TextAlignmentOptions.Right,
                Vector2.zero, Vector2.zero, holoColor);
            nameLabel = HoloStyle.Label(caption, string.Empty, 15f, TextAlignmentOptions.Right,
                Vector2.zero, Vector2.zero);

            // A recusa aparece acima da vaga, no mesmo canto onde o jogador já está olhando.
            var refusal = HoloStyle.Box(go.transform, "Refusal", new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-436f, tileSize + 26f), new Vector2(-16f, tileSize + 74f), Color.clear);
            refusalLabel = HoloStyle.Label(refusal, string.Empty, 15f, TextAlignmentOptions.BottomRight,
                Vector2.zero, Vector2.zero);
            refusalLabel.gameObject.SetActive(false);
        }
    }
}
