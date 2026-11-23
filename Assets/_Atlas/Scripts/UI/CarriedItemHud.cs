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
    /// e esse aparecer/sumir é o retorno — é como o jogador sabe que a missão virou.
    /// </para>
    /// </summary>
    [DefaultExecutionOrder(-90)]
    public sealed class CarriedItemHud : MonoBehaviour
    {
        public Color holoColor = HoloStyle.Accent;
        [Min(32f)] public float tileSize = 84f;
        [Tooltip("Quanto tempo o painel pulsa ao pegar ou largar.")]
        [Min(0f)] public float flashSeconds = 1.2f;
        [Tooltip("Quanto tempo a recusa (mãos ocupadas) fica na tela.")]
        [Min(0f)] public float refusalSeconds = 2.5f;

        private LevelSession session;
        private Canvas canvas;
        private RectTransform panel;
        private Image icon;
        private TextMeshProUGUI nameLabel;
        private TextMeshProUGUI refusalLabel;
        private float flashUntil = -1f, refusalUntil = -1f;

        private void Start()
        {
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
            session.State.ItemAdded += OnAdded;
            BattleStatus.Changed += OnBattleChanged;
            OnBattleChanged(BattleStatus.InBattle);
            Refresh();
        }

        private void OnDestroy()
        {
            BattleStatus.Changed -= OnBattleChanged;
            if (session?.State == null) return;
            session.State.ItemCarried -= OnCarried;
            session.State.ItemDropped -= OnDropped;
            session.State.CarryRefused -= OnRefused;
            session.State.ItemAdded -= OnAdded;
        }

        // The boss fight has its own HUD; the hand steps aside meanwhile, like the quest tracker.
        private void OnBattleChanged(bool inBattle)
        {
            if (canvas != null) canvas.enabled = !inBattle;
        }

        /// <summary>A kept item has no slot of its own: a short notice in this corner is its whole HUD.</summary>
        private void OnAdded(string id)
        {
            var item = session.Definition.FindItem(id);
            if (item == null || item.missionItem || !item.keptItem) return;
            ShowNotice($"<color={HoloStyle.AccentHex}>Guardado:</color> {item.displayName}");
        }

        private void OnCarried(string _) { flashUntil = Time.unscaledTime + flashSeconds; Refresh(); }
        private void OnDropped(string _) { flashUntil = Time.unscaledTime + flashSeconds; Refresh(); }

        private void OnRefused(string id)
        {
            var item = session.Definition.FindItem(id);
            string what = item != null ? item.displayName : "isso";
            ShowNotice($"<color={HoloStyle.DimHex}>Suas mãos estão ocupadas. " +
                       $"Termine o que começou antes de pegar {what.ToLowerInvariant()}.</color>");
        }

        private void ShowNotice(string text)
        {
            refusalLabel.text = text;
            refusalUntil = Time.unscaledTime + refusalSeconds;
            refusalLabel.gameObject.SetActive(true);
        }

        private void Update()
        {
            if (panel == null) return;
            float left = flashUntil - Time.unscaledTime;
            float s = left > 0f ? 1f + 0.12f * Mathf.Abs(Mathf.Sin(left * 11f)) : 1f;
            panel.localScale = new Vector3(s, s, 1f);

            if (refusalLabel != null && refusalLabel.gameObject.activeSelf && Time.unscaledTime > refusalUntil)
                refusalLabel.gameObject.SetActive(false);

            // A brasa esfria na tela antes de apagar no mundo: o ícone perde o fogo e começa a
            // pulsar quando resta pouco, para o aviso chegar enquanto ainda dá para voltar.
            if (icon == null || !icon.enabled) return;
            float t = session.State.CarriedRemaining01;
            if (t >= 1f)
            {
                icon.color = Color.white;
                return;
            }
            var cold = new Color(0.45f, 0.47f, 0.5f);
            float urgency = t < 0.25f ? 0.75f + 0.25f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 6f)) : 1f;
            icon.color = Color.Lerp(cold, Color.white, t) * urgency;
        }

        public void Refresh()
        {
            var carried = ProgressSummary.CarriedItem(session.Definition, session.State);
            panel.gameObject.SetActive(carried != null);
            if (carried == null) return;

            nameLabel.text = $"<color={HoloStyle.AccentHex}>{carried.displayName}</color>";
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
            canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            panel = new GameObject("Carried", typeof(RectTransform)).GetComponent<RectTransform>();
            panel.SetParent(go.transform, false);
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(1f, 0f);
            panel.anchoredPosition = new Vector2(-16f, 16f);
            panel.sizeDelta = new Vector2(tileSize, tileSize);

            HoloStyle.Panel(panel, holoColor, 1.5f, out var scanlines);
            scanlines.uvRect = new Rect(0f, 0f, 1f, tileSize / 4f); // one lit line every 4 px
            icon = HoloStyle.Box(panel, "Icon", Vector2.zero, Vector2.one,
                new Vector2(9f, 9f), new Vector2(-9f, -9f), Color.white).GetComponent<Image>();
            icon.preserveAspect = true;

            // O nome fica à esquerda da vaga, para não empurrar a vaga para dentro da tela.
            var caption = HoloStyle.Box(panel, "Caption", new Vector2(0f, 0f), new Vector2(0f, 1f),
                new Vector2(-260f, 0f), new Vector2(-8f, 0f), Color.clear);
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
