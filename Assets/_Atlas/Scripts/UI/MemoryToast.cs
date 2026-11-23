using System.Collections.Generic;
using Atlas.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Atlas.UI
{
    /// <summary>
    /// O aviso de memória recuperada: aparece ao fechar uma linha, fica alguns segundos e some.
    /// <para>
    /// Antes isto era uma faixa de três vagas fixa no topo central, com <c>?</c> nas que faltavam —
    /// e ficava lá do começo ao fim do jogo, no lugar da tela onde o jogador olha enquanto anda,
    /// dizendo uma coisa que muda três vezes por partida. Pior: lia como contador de tranca
    /// ("3 de 3 para entrar"), quando o duelo não tem porta nenhuma e as memórias são recompensa.
    /// </para>
    /// <para>
    /// O estado completo continua em dois lugares melhores: a aba Itens do menu de pausa, que mostra
    /// as três e as que faltam, e a HUD do duelo, que lista cada memória como um golpe
    /// <c>Lembrar</c>. Aqui fica só o instante em que se ganha uma.
    /// </para>
    /// </summary>
    [DefaultExecutionOrder(-90)]
    public sealed class MemoryToast : MonoBehaviour
    {
        public Color holoColor = HoloStyle.Accent;
        [Min(24f)] public float tileSize = 56f;
        [Min(0.01f)] public float fadeInSeconds = 0.25f;
        [Tooltip("Quanto tempo o aviso fica parado antes de sumir.")]
        [Min(0f)] public float holdSeconds = 3f;
        [Min(0.01f)] public float fadeOutSeconds = 0.6f;
        [Tooltip("Velocidade das scanlines, em texturas por segundo.")]
        public float scanlineSpeed = 0.04f;

        private LevelSession session;
        private Canvas canvas;
        private CanvasGroup group;
        private RectTransform toast;
        private RawImage scanlines;
        private Image icon;
        private TextMeshProUGUI nameLabel, nameGhost;
        private readonly Queue<string> pending = new Queue<string>();
        private float shownAt = -1f;

        private bool Showing => shownAt >= 0f;
        private float TotalSeconds => fadeInSeconds + holdSeconds + fadeOutSeconds;

        private void Start()
        {
            // Campo novo num componente que já estava gravado na cena carrega 0, não o
            // inicializador de C# — e com 0 o fade dividiria por zero. [Min] só vale no inspetor.
            if (fadeInSeconds <= 0f) fadeInSeconds = 0.25f;
            if (fadeOutSeconds <= 0f) fadeOutSeconds = 0.6f;
            if (holdSeconds <= 0f) holdSeconds = 3f;
            if (scanlineSpeed <= 0f) scanlineSpeed = 0.04f;

            session = LevelSession.Current;
            if (session == null || session.Definition == null)
            {
                gameObject.SetActive(false);
                return;
            }
            BuildUi();
            Hide();
            session.State.ItemAdded += OnItemAdded;
            BattleStatus.Changed += OnBattleChanged;
            OnBattleChanged(BattleStatus.InBattle);
        }

        private void OnDestroy()
        {
            if (session?.State != null) session.State.ItemAdded -= OnItemAdded;
            BattleStatus.Changed -= OnBattleChanged;
        }

        // O duelo tem a sua própria HUD, e lá as memórias já são os golpes.
        private void OnBattleChanged(bool inBattle)
        {
            if (canvas != null) canvas.enabled = !inBattle;
        }

        /// <summary>
        /// Só memórias avisam. Um nó pode conceder memória e consumível de uma vez, então os avisos
        /// entram numa fila em vez de um sobrescrever o outro.
        /// </summary>
        private void OnItemAdded(string id)
        {
            if (session.Definition.FindItem(id) is { kind: ItemKind.Objective }) pending.Enqueue(id);
        }

        private void Update()
        {
            if (toast == null) return;

            if (!Showing)
            {
                if (pending.Count > 0) Show(pending.Dequeue());
                return;
            }

            float age = Time.unscaledTime - shownAt; // unscaled: o menu de pausa para o tempo
            if (age >= TotalSeconds)
            {
                Hide();
                return;
            }
            group.alpha = age < fadeInSeconds
                ? age / fadeInSeconds
                : age < fadeInSeconds + holdSeconds
                    ? 1f
                    : 1f - (age - fadeInSeconds - holdSeconds) / fadeOutSeconds;

            if (scanlines != null)
                scanlines.uvRect = new Rect(0f, Time.unscaledTime * -scanlineSpeed, 1f, 6f);
        }

        private void Show(string id)
        {
            var item = session.Definition.FindItem(id);
            if (item == null) return;

            nameLabel.text = $"<color={HoloStyle.AccentHex}><b>{item.displayName}</b></color>";
            nameGhost.text = $"<b>{item.displayName}</b>";
            icon.sprite = item.icon;
            icon.enabled = item.icon != null;

            toast.gameObject.SetActive(true);
            group.alpha = 0f;
            shownAt = Time.unscaledTime;
        }

        private void Hide()
        {
            shownAt = -1f;
            group.alpha = 0f;
            toast.gameObject.SetActive(false);
        }

        private void BuildUi()
        {
            var go = new GameObject("Memory Toast", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            go.transform.SetParent(transform, false);
            canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            // Acima do centro: a memória vem de uma escolha de diálogo, e o diálogo ocupa a base.
            toast = new GameObject("Toast", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            toast.SetParent(go.transform, false);
            toast.anchorMin = toast.anchorMax = toast.pivot = new Vector2(0.5f, 0.5f);
            toast.anchoredPosition = new Vector2(0f, 72f);
            toast.sizeDelta = new Vector2(360f, tileSize + 20f);
            group = toast.GetComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;

            HoloStyle.Holo(toast, holoColor, HoloEdge.None, out scanlines);

            var tile = HoloStyle.Box(toast, "Tile", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(18f, -tileSize * 0.5f), new Vector2(18f + tileSize, tileSize * 0.5f),
                HoloStyle.Tint(holoColor, 0.1f));
            icon = HoloStyle.Box(tile, "Icon", Vector2.zero, Vector2.one,
                new Vector2(5f, 5f), new Vector2(-5f, -5f), Color.white).GetComponent<Image>();
            icon.preserveAspect = true;

            var caption = HoloStyle.Box(toast, "Caption", new Vector2(0f, 0f), new Vector2(1f, 1f),
                new Vector2(18f + tileSize + 14f, 0f), new Vector2(-18f, 0f), Color.clear);
            HoloStyle.Label(caption, $"<color={HoloStyle.DimHex}><size=13>Memória recuperada</size></color>",
                13f, TextAlignmentOptions.TopLeft, Vector2.zero, new Vector2(0f, -12f)).name = "Kind";
            var nameMin = new Vector2(0f, 8f);
            var nameMax = new Vector2(0f, -32f);
            nameGhost = HoloStyle.Ghost(caption, 18f, TextAlignmentOptions.TopLeft, nameMin, nameMax, holoColor);
            nameLabel = HoloStyle.Label(caption, string.Empty, 18f, TextAlignmentOptions.TopLeft, nameMin, nameMax);
        }
    }
}
