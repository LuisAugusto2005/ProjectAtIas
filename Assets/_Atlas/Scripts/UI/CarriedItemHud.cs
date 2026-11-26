using System.Collections.Generic;
using Atlas.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Atlas.UI
{
    /// <summary>
    /// A bolsa, no canto inferior direito: uma fileira de vagas, a mais nova nomeada. A fileira some
    /// quando está vazia, em vez de mostrar quadrados cinza. O item que queima (a brasa) fica
    /// tingido enquanto esfria, e a barra fina embaixo dele é o único aviso legível antes de apagar.
    /// <para>
    /// Sem moldura, como o tracker: <see cref="HoloStyle.Holo"/>, uma lavagem de vidro e um traço
    /// de 2 px na beirada. E nada escala — pegar ou largar escurece a fileira e a traz de volta ao
    /// cheio uma vez, com um glitch no mesmo instante. A fileira crescendo e voltando lia como
    /// interface quebrada, e o relógio da brasa é a única coisa aqui que tem licença para pulsar,
    /// porque um tempo acabando informa em vez de enfeitar.
    /// </para>
    /// </summary>
    [DefaultExecutionOrder(-90)]
    public sealed class CarriedItemHud : MonoBehaviour
    {
        public Color holoColor = HoloStyle.Accent;
        [Min(32f)] public float tileSize = 72f;
        [Tooltip("Quanto tempo a fileira leva para voltar ao cheio depois de pegar ou largar.")]
        [Min(0f)] public float flashSeconds = 0.35f;
        [Tooltip("Quanto tempo um aviso (item guardado) fica na tela.")]
        [Min(0f)] public float refusalSeconds = 2.5f;

        private const float Gap = 8f;

        private LevelSession session;
        private Canvas canvas;
        private RectTransform row;
        private TextMeshProUGUI nameLabel, nameGhost;
        private CanvasGroup rowGroup;
        private HoloGlitch glitch;
        private TextMeshProUGUI refusalLabel;
        private readonly Dictionary<string, Image> icons = new Dictionary<string, Image>();
        private readonly Dictionary<string, RectTransform> tiles = new Dictionary<string, RectTransform>();
        private RectTransform burnFill;
        private Image burnFillImage;
        private string burnFor;
        private RawImage rowScanlines;
        private float flashUntil = -1f, refusalUntil = -1f;

        private void Start()
        {
            // Campo novo num componente já gravado na cena carrega 0, não o inicializador de C#.
            if (flashSeconds <= 0f) flashSeconds = 0.35f;

            session = LevelSession.Current;
            if (session == null || session.Definition == null)
            {
                gameObject.SetActive(false);
                return;
            }
            BuildUi();
            session.State.ItemCarried += OnCarried;
            session.State.ItemRemoved += OnDropped;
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
            session.State.ItemRemoved -= OnDropped;
            session.State.ItemAdded -= OnAdded;
        }

        // The boss fight has its own HUD; the bag steps aside meanwhile, like the quest tracker.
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

        private void OnCarried(string _) => Flash();
        private void OnDropped(string _) => Flash();

        /// <summary>A mudança se anuncia escurecendo e voltando, mais o glitch. Nunca escalando.</summary>
        private void Flash()
        {
            flashUntil = Time.unscaledTime + flashSeconds;
            glitch.Fire();
            Refresh();
        }

        private void ShowNotice(string text)
        {
            refusalLabel.text = text;
            refusalUntil = Time.unscaledTime + refusalSeconds;
            refusalLabel.gameObject.SetActive(true);
        }

        private void Update()
        {
            if (row == null) return;
            float left = flashUntil - Time.unscaledTime;
            if (rowGroup != null)
                rowGroup.alpha = left > 0f ? Mathf.Lerp(1f, 0.45f, left / flashSeconds) : 1f;
            glitch.Tick(row, rowScanlines, holoColor);

            if (refusalLabel != null && refusalLabel.gameObject.activeSelf && Time.unscaledTime > refusalUntil)
                refusalLabel.gameObject.SetActive(false);

            // A brasa esfria na tela antes de apagar no mundo: o ícone perde o fogo e pulsa quando resta pouco.
            string burning = session.State.BurningItem;
            if (burning == null || !icons.TryGetValue(burning, out var icon) || icon == null) return;
            float t = session.State.CarriedRemaining01;
            UpdateBurnBar(burning, t);
            if (t >= 1f)
            {
                icon.color = Color.white;
                return;
            }
            var cold = new Color(0.45f, 0.47f, 0.5f);
            float urgency = t < 0.25f ? 0.75f + 0.25f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 6f)) : 1f;
            icon.color = Color.Lerp(cold, Color.white, t) * urgency;
        }

        // A thin bar under the burning tile: the only readable warning before the ember dies. Orange, red and pulsing when low.
        private void UpdateBurnBar(string id, float t)
        {
            if ((burnFill == null || burnFor != id) && tiles.TryGetValue(id, out var tile) && tile != null)
            {
                var back = HoloStyle.Box(tile, "BurnBar", new Vector2(0f, 0f), new Vector2(1f, 0f),
                    new Vector2(6f, 6f), new Vector2(-6f, 13f), new Color(0f, 0f, 0f, 0.65f));
                burnFill = HoloStyle.Box(back, "Fill", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.white);
                burnFillImage = burnFill.GetComponent<Image>();
                burnFor = id;
            }
            if (burnFill == null) return;
            burnFill.anchorMax = new Vector2(Mathf.Clamp01(t), 1f);
            var color = Color.Lerp(new Color(1f, 0.25f, 0.15f), new Color(1f, 0.65f, 0.15f), Mathf.Clamp01(t * 2f));
            if (t < 0.25f) color.a = 0.6f + 0.4f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 6f));
            burnFillImage.color = color;
        }

        public void Refresh()
        {
            foreach (Transform child in row)
            {
                child.gameObject.SetActive(false); // Destroy only lands at the end of the frame
                Destroy(child.gameObject);
            }
            icons.Clear();
            tiles.Clear();
            burnFill = null;
            burnFor = null;

            var carried = ProgressSummary.CarriedItems(session.Definition, session.State);
            row.gameObject.SetActive(carried.Count > 0);
            nameLabel.gameObject.SetActive(carried.Count > 0);
            if (nameGhost != null) nameGhost.gameObject.SetActive(carried.Count > 0);
            rowScanlines = null;
            if (carried.Count == 0) return;

            // Oldest on the left, newest next to the corner.
            for (int i = 0; i < carried.Count; i++)
            {
                var item = carried[i];
                float x = -(carried.Count - 1 - i) * (tileSize + Gap);
                var tile = HoloStyle.Box(row, "Tile " + item.id, new Vector2(1f, 0f), new Vector2(1f, 0f),
                    new Vector2(x - tileSize, 0f), new Vector2(x, tileSize), Color.clear);
                HoloStyle.Holo(tile, holoColor, HoloEdge.Right, out var scanlines);
                scanlines.uvRect = new Rect(0f, 0f, 1f, tileSize / 4f);
                if (i == carried.Count - 1) rowScanlines = scanlines; // a vaga do canto leva o glitch
                var icon = HoloStyle.Box(tile, "Icon", Vector2.zero, Vector2.one,
                    new Vector2(8f, 8f), new Vector2(-8f, -8f), Color.white).GetComponent<Image>();
                icon.preserveAspect = true;
                icon.sprite = item.icon;
                icon.enabled = item.icon != null;
                icons[item.id] = icon;
                tiles[item.id] = tile;
            }
            string newest = carried[carried.Count - 1].displayName;
            nameLabel.text = $"<color={HoloStyle.AccentHex}>{newest}</color>";
            // O fantasma leva o mesmo texto sem tags de cor, senão apareceria opaco por cima.
            if (nameGhost != null) nameGhost.text = newest;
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

            row = new GameObject("Bag", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            row.SetParent(go.transform, false);
            rowGroup = row.GetComponent<CanvasGroup>();
            rowGroup.interactable = false;
            rowGroup.blocksRaycasts = false;
            row.anchorMin = row.anchorMax = row.pivot = new Vector2(1f, 0f);
            row.anchoredPosition = new Vector2(-16f, 16f);
            row.sizeDelta = new Vector2(tileSize, tileSize);

            // The newest item's name sits above the row, right-aligned to the corner.
            var caption = HoloStyle.Box(go.transform, "Caption", new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-316f, tileSize + 20f), new Vector2(-16f, tileSize + 44f), Color.clear);
            nameGhost = HoloStyle.Ghost(caption, 15f, TextAlignmentOptions.BottomRight,
                Vector2.zero, Vector2.zero, holoColor);
            nameLabel = HoloStyle.Label(caption, string.Empty, 15f, TextAlignmentOptions.BottomRight,
                Vector2.zero, Vector2.zero);

            var notice = HoloStyle.Box(go.transform, "Notice", new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-436f, tileSize + 50f), new Vector2(-16f, tileSize + 98f), Color.clear);
            refusalLabel = HoloStyle.Label(notice, string.Empty, 15f, TextAlignmentOptions.BottomRight,
                Vector2.zero, Vector2.zero);
            refusalLabel.gameObject.SetActive(false);
        }
    }
}
