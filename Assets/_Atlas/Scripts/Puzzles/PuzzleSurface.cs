using System.Text.RegularExpressions;
using Atlas.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Atlas.Puzzles
{
    /// <summary>
    /// The shared <see cref="HoloStyle"/> surface a modal puzzle draws on, so no puzzle hand-rolls
    /// a second look. It is <see cref="HoloStyle.Holo"/> and not <c>Panel</c>: a puzzle happens
    /// while the player is playing, so it is a projection with no frame, not the wrist device.
    /// <para>
    /// Canvas order 60, the same tier <c>BattleHud</c> uses: above dialogue at 50, below the pause
    /// menu at 100.
    /// </para>
    /// </summary>
    public sealed class PuzzleSurface
    {
        /// <summary>Colour tags would override the vertex colour and the ghost would paint on top.</summary>
        private static readonly Regex ColorTags = new Regex("</?color[^>]*>", RegexOptions.IgnoreCase);

        private readonly GameObject root;
        private readonly CanvasGroup group;
        private readonly RectTransform content;
        private readonly RawImage scanlines;
        private readonly TextMeshProUGUI promptLabel, promptGhost;
        private readonly TextMeshProUGUI boardLabel, boardGhost;
        private readonly TextMeshProUGUI footerLabel, footerGhost;
        private readonly TextMeshProUGUI keysLabel;

        public PuzzleSurface(Transform parent, Color accent, string name, Vector2 size)
        {
            root = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            root.transform.SetParent(parent, false);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 60;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            content = new GameObject("Surface", typeof(RectTransform), typeof(CanvasGroup))
                .GetComponent<RectTransform>();
            content.SetParent(root.transform, false);
            content.anchorMin = content.anchorMax = content.pivot = new Vector2(0.5f, 0.5f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = size;
            group = content.GetComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;

            HoloStyle.Holo(content, accent, HoloEdge.None, out scanlines);

            var promptBox = HoloStyle.Box(content, "Prompt", new Vector2(0f, 1f), Vector2.one,
                new Vector2(28f, -96f), new Vector2(-28f, -20f), Color.clear);
            promptGhost = HoloStyle.Ghost(promptBox, 19f, TextAlignmentOptions.TopLeft,
                Vector2.zero, Vector2.zero, accent);
            promptLabel = HoloStyle.Label(promptBox, string.Empty, 19f, TextAlignmentOptions.TopLeft,
                Vector2.zero, Vector2.zero);

            var boardBox = HoloStyle.Box(content, "Board", new Vector2(0f, 0f), Vector2.one,
                new Vector2(28f, 92f), new Vector2(-28f, -102f), Color.clear);
            boardGhost = HoloStyle.Ghost(boardBox, 26f, TextAlignmentOptions.Center,
                Vector2.zero, Vector2.zero, accent);
            boardLabel = HoloStyle.Label(boardBox, string.Empty, 26f, TextAlignmentOptions.Center,
                Vector2.zero, Vector2.zero);

            var footerBox = HoloStyle.Box(content, "Footer", Vector2.zero, new Vector2(1f, 0f),
                new Vector2(28f, 44f), new Vector2(-28f, 88f), Color.clear);
            footerGhost = HoloStyle.Ghost(footerBox, 16f, TextAlignmentOptions.BottomLeft,
                Vector2.zero, Vector2.zero, accent);
            footerLabel = HoloStyle.Label(footerBox, string.Empty, 16f, TextAlignmentOptions.BottomLeft,
                Vector2.zero, Vector2.zero);

            // A legenda das teclas não ganha fantasma: é referência, não conteúdo.
            var keysBox = HoloStyle.Box(content, "Keys", Vector2.zero, new Vector2(1f, 0f),
                new Vector2(28f, 16f), new Vector2(-28f, 42f), Color.clear);
            keysLabel = HoloStyle.Label(keysBox, string.Empty, 14f, TextAlignmentOptions.BottomLeft,
                Vector2.zero, Vector2.zero);
        }

        public void SetPrompt(string text) => Write(promptLabel, promptGhost, text);
        public void SetBoard(string text) => Write(boardLabel, boardGhost, text);
        public void SetFooter(string text) => Write(footerLabel, footerGhost, text);
        public void SetKeys(string text) => keysLabel.text = text ?? string.Empty;

        private static void Write(TextMeshProUGUI label, TextMeshProUGUI ghost, string text)
        {
            text ??= string.Empty;
            label.text = text;
            ghost.text = ColorTags.Replace(text, string.Empty);
        }

        /// <summary>One call a frame while open: the fade, the scanlines and the glitch.</summary>
        public void Tick(float alpha, float scanlineSpeed, ref HoloGlitch glitch, Color accent)
        {
            group.alpha = alpha;
            if (scanlines != null)
            {
                var uv = scanlines.uvRect;
                uv.y -= scanlineSpeed * Time.unscaledDeltaTime;
                scanlines.uvRect = uv;
            }
            glitch.Tick(content, scanlines, accent);
        }

        public void Glitch(ref HoloGlitch glitch) => glitch.Fire();

        public void SetActive(bool active) => root.SetActive(active);

        public void Destroy()
        {
            if (root != null) Object.Destroy(root);
        }
    }
}
