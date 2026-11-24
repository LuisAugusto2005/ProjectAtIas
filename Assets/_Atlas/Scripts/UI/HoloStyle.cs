using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Atlas.UI
{
    /// <summary>
    /// A linguagem visual do holograma do Atlas, num lugar só: a cor de destaque, a escada de alfas
    /// e as primitivas que montam painel, moldura, borda e texto.
    /// <para>
    /// Antes isto vivia em <see cref="PauseMenuController"/> como helpers privados, e o tracker da
    /// quest tinha uma segunda cópia do mesmo literal de cor e nada mais. Tudo que desenha HUD —
    /// menu de pausa, tracker, fragmentos, item na mão — passa por aqui, para que mudar uma cor
    /// mude a interface inteira.
    /// </para>
    /// </summary>
    public static class HoloStyle
    {
        /// <summary>Ciano do holograma. Os componentes expõem a sua própria cópia serializada.</summary>
        public static readonly Color Accent = new Color(0.35f, 0.95f, 1f, 1f);

        /// <summary>Fundo do painel: vidro escuro esverdeado.</summary>
        public static readonly Color Glass = new Color(0.02f, 0.1f, 0.14f, 0.78f);

        // Cores de rich text. Eram 16 literais espalhados pelo menu de pausa.
        public const string AccentHex = "#9FEFFF";   // destaque, títulos de seção, nome do Navin
        public const string DimHex = "#9FB8C0";      // secundário, explicação, legenda
        public const string LockedHex = "#4E6B74";   // o que ainda não se tem

        public static Color Tint(Color accent, float alpha) => new Color(accent.r, accent.g, accent.b, alpha);

        public static void Stretch(RectTransform rt, Transform parent, Vector2 offsetMin, Vector2 offsetMax)
        {
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
        }

        public static RectTransform Box(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 offsetMin, Vector2 offsetMax, Color color)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            var rt = image.rectTransform;
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            image.color = color;
            image.raycastTarget = false;
            return rt;
        }

        // uGUI Outline duplica o quad inteiro, então as bordas são quatro caixas finas.
        public static void Border(Transform parent, float thickness, Color color)
        {
            Box(parent, "Edge", new Vector2(0f, 1f), Vector2.one, new Vector2(0f, -thickness), Vector2.zero, color);
            Box(parent, "Edge", Vector2.zero, new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, thickness), color);
            Box(parent, "Edge", Vector2.zero, new Vector2(0f, 1f), Vector2.zero, new Vector2(thickness, 0f), color);
            Box(parent, "Edge", new Vector2(1f, 0f), Vector2.one, new Vector2(-thickness, 0f), Vector2.zero, color);
        }

        public static TextMeshProUGUI Label(Transform parent, string text, float size, TextAlignmentOptions align,
            Vector2 offsetMin, Vector2 offsetMax)
        {
            var label = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            Stretch(label.rectTransform, parent, offsetMin, offsetMax);
            label.text = text;
            label.fontSize = size;
            label.alignment = align;
            label.color = Color.white; // o tom vem das tags de rich text
            label.textWrappingMode = TextWrappingModes.Normal;
            label.raycastTarget = false;
            return label;
        }

        /// <summary>Botão do holograma: vidro tingido, borda, rótulo; acende ao ser selecionado (teclado / gamepad).</summary>
        public static UnityEngine.UI.Button Button(Transform parent, string text, float size, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 offsetMin, Vector2 offsetMax, Color accent, UnityEngine.Events.UnityAction onClick)
        {
            var rt = Box(parent, "Button", anchorMin, anchorMax, offsetMin, offsetMax, Color.white);
            rt.GetComponent<Image>().raycastTarget = true;
            Border(rt, 1f, Tint(accent, 0.6f));
            var button = rt.gameObject.AddComponent<UnityEngine.UI.Button>();
            var colors = button.colors;
            colors.normalColor = Tint(accent, 0.12f);
            colors.highlightedColor = Tint(accent, 0.4f);
            colors.selectedColor = Tint(accent, 0.4f);
            colors.pressedColor = Tint(accent, 0.7f);
            colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.1f);
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            if (onClick != null) button.onClick.AddListener(onClick);
            Label(rt, text, size, TextAlignmentOptions.Center, new Vector2(6f, 2f), new Vector2(-6f, -2f));
            return button;
        }

        /// <summary>
        /// Moldura de vidro + borda + scanlines, que é o que faz uma superfície "ser" o holograma.
        /// Devolve a moldura, onde o conteúdo entra. O <paramref name="scanlines"/> sai para quem
        /// quiser rolar o uvRect (o menu de pausa rola; o tracker deixa parado).
        /// </summary>
        public static RectTransform Panel(Transform parent, Color accent, float borderThickness,
            out RawImage scanlines)
        {
            var frame = Box(parent, "Frame", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Glass);
            scanlines = new GameObject("Scanlines", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            Stretch(scanlines.rectTransform, frame, Vector2.zero, Vector2.zero);
            scanlines.texture = ScanlineTexture();
            scanlines.color = Tint(accent, 0.18f);
            scanlines.raycastTarget = false;
            Border(frame, borderThickness, Tint(accent, 0.9f));
            return frame;
        }

        private static Sprite disc, ring;

        /// <summary>Filled circle, white: a stylus notch, a cone's end. Tint it with Image.color.</summary>
        public static Sprite Disc() => disc != null ? disc : disc = CircleSprite(0f);

        /// <summary>Circle outline, white: the round stylus pressed at an angle, an empty slot.</summary>
        public static Sprite Ring() => ring != null ? ring : ring = CircleSprite(0.62f);

        private static Sprite CircleSprite(float hole)
        {
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[size * size];
            float r = size * 0.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = new Vector2(x + 0.5f - r, y + 0.5f - r).magnitude / r; // 0 centre, 1 edge
                    float a = Mathf.Clamp01((1f - d) * r) * (hole > 0f ? Mathf.Clamp01((d - hole) * r) : 1f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Texture2D scanlineTexture;

        /// <summary>Uma linha acesa a cada quatro, repetida. Compartilhada: era uma por instância.</summary>
        public static Texture2D ScanlineTexture()
        {
            if (scanlineTexture != null) return scanlineTexture;
            scanlineTexture = new Texture2D(1, 4, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Point
            };
            scanlineTexture.SetPixels(new[] { Color.clear, Color.clear, Color.white, Color.clear });
            scanlineTexture.Apply();
            return scanlineTexture;
        }
    }
}
