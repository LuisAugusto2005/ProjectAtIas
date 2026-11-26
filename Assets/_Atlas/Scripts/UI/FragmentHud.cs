using System.Collections.Generic;
using Atlas.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Atlas.UI
{
    /// <summary>
    /// Os fragmentos da tábua, no topo central: o objetivo declarado do nível, à vista a partir do
    /// momento em que existe.
    /// <para>
    /// A faixa fica escondida enquanto o jogador não tem nenhum fragmento — três vagas vazias na
    /// primeira hora são um placar de zero, não um objetivo. Com o primeiro pedaço ela aparece, e
    /// aí as vagas vazias passam a dizer o que falta, que é o que Navin já anunciou.
    /// </para>
    /// </summary>
    [DefaultExecutionOrder(-90)]
    public sealed class FragmentHud : MonoBehaviour
    {
        public Color holoColor = HoloStyle.Accent;
        [Min(24f)] public float tileSize = 56f;
        [Min(0f)] public float tileGap = 8f;
        [Tooltip("Quanto tempo a vaga pulsa ao ganhar um fragmento.")]
        [Min(0f)] public float flashSeconds = 1.2f;

        private LevelSession session;
        private Canvas canvas;
        private readonly List<(string id, RectTransform tile, Image icon, RectTransform locked)> slots =
            new List<(string, RectTransform, Image, RectTransform)>();
        private string justGained;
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
            session.State.ItemAdded += OnItemAdded;
            BattleStatus.Changed += OnBattleChanged;
            Refresh(); // also decides whether the strip is on screen at all
        }

        private void OnDestroy()
        {
            BattleStatus.Changed -= OnBattleChanged;
            if (session?.State != null) session.State.ItemAdded -= OnItemAdded;
        }

        // The boss fight has its own HUD; the fragments step aside meanwhile, like the quest tracker.
        private void OnBattleChanged(bool inBattle) => ShowOrHide();

        /// <summary>On screen only outside the duel and only once the player owns a fragment.</summary>
        private void ShowOrHide()
        {
            if (canvas != null) canvas.enabled = !BattleStatus.InBattle && OwnsAny();
        }

        private bool OwnsAny()
        {
            foreach (var (id, _, _, _) in slots)
                if (session.State.Has(id)) return true;
            return false;
        }

        private void OnItemAdded(string id)
        {
            if (session.Definition.FindItem(id) is { IsObjective: true })
            {
                justGained = id;
                flashUntil = Time.unscaledTime + flashSeconds;
            }
            Refresh();
        }

        private void Update()
        {
            if (slots.Count == 0) return;
            float left = flashUntil - Time.unscaledTime;
            foreach (var (id, tile, _, _) in slots)
            {
                bool pulsing = left > 0f && id == justGained;
                // unscaled: o menu de pausa para o tempo e esta HUD continua atrás dele.
                float s = pulsing ? 1f + 0.18f * Mathf.Abs(Mathf.Sin(left * 10f)) : 1f;
                tile.localScale = new Vector3(s, s, 1f);
            }
        }

        public void Refresh()
        {
            var state = session.State;
            foreach (var (id, tile, icon, locked) in slots)
            {
                bool has = state.Has(id);
                if (icon != null) icon.enabled = has;
                if (locked != null) locked.gameObject.SetActive(!has);
                tile.GetComponent<Image>().color = HoloStyle.Tint(holoColor, has ? 0.14f : 0.04f);
            }
            ShowOrHide();
        }

        private void BuildUi()
        {
            var fragments = ProgressSummary.ObjectiveItems(session.Definition);
            if (fragments.Count == 0)
            {
                gameObject.SetActive(false);
                return;
            }

            var go = new GameObject("Fragment HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            go.transform.SetParent(transform, false);
            canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            float row = fragments.Count * tileSize + (fragments.Count - 1) * tileGap;
            var strip = new GameObject("Fragments", typeof(RectTransform)).GetComponent<RectTransform>();
            strip.SetParent(go.transform, false);
            strip.anchorMin = strip.anchorMax = strip.pivot = new Vector2(0.5f, 1f);
            strip.anchoredPosition = new Vector2(0f, -14f);
            strip.sizeDelta = new Vector2(row, tileSize);

            for (int i = 0; i < fragments.Count; i++)
            {
                var item = fragments[i];
                float x = i * (tileSize + tileGap);
                var tile = HoloStyle.Box(strip, "Fragment", new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(x, -tileSize), new Vector2(x + tileSize, 0f), HoloStyle.Tint(holoColor, 0.04f));
                HoloStyle.Border(tile, 1f, HoloStyle.Tint(holoColor, 0.45f));

                // A fragment without an icon still needs an owned look: a cyan disc, not an empty tile.
                bool hasIcon = item.icon != null;
                float inset = hasIcon ? 6f : 16f;
                var icon = HoloStyle.Box(tile, "Icon", Vector2.zero, Vector2.one,
                    new Vector2(inset, inset), new Vector2(-inset, -inset),
                    hasIcon ? Color.white : HoloStyle.Tint(holoColor, 0.9f)).GetComponent<Image>();
                icon.sprite = hasIcon ? item.icon : HoloStyle.Disc();
                icon.preserveAspect = true;
                var locked = HoloStyle.Label(tile, $"<color={HoloStyle.DimHex}>?</color>", 22f,
                    TMPro.TextAlignmentOptions.Center, Vector2.zero, Vector2.zero).rectTransform;

                slots.Add((item.id, tile, icon, locked));
            }
        }
    }
}
