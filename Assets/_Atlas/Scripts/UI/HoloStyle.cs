using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Atlas.UI
{
    /// <summary>De que lado do retângulo fica o traço de destaque, e para onde o vidro se dissolve.</summary>
    public enum HoloEdge { None = 0, Right = 1, Left = 2 }

    /// <summary>
    /// A linguagem visual do holograma do Atlas, num lugar só: a cor de destaque, a escada de alfas
    /// e as primitivas que montam painel, moldura, borda e texto.
    /// <para>
    /// Antes isto vivia em <see cref="PauseMenuController"/> como helpers privados, e o tracker da
    /// quest tinha uma segunda cópia do mesmo literal de cor e nada mais. Tudo que desenha HUD —
    /// menu de pausa, tracker, fragmentos, item na mão — passa por aqui, para que mudar uma cor
    /// mude a interface inteira.
    /// </para>
    /// <para>
    /// Duas superfícies, não uma, e elas não se trocam. <see cref="Panel"/> tem moldura e é o
    /// aparelho de pulso do menu de pausa, uma coisa que o jogador abre e fecha.
    /// <see cref="Holo"/> não tem borda nenhuma — é projeção, e é o que fica na tela enquanto se
    /// joga. Desenhar uma janela em volta de um HUD o faz parecer um diálogo esperando resposta.
    /// </para>
    /// </summary>
    public static class HoloStyle
    {
        /// <summary>Ciano do holograma. Os componentes expõem a sua própria cópia serializada.</summary>
        public static readonly Color Accent = new Color(0.35f, 0.95f, 1f, 1f);

        /// <summary>Fundo do painel: vidro escuro esverdeado.</summary>
        public static readonly Color Glass = new Color(0.02f, 0.1f, 0.14f, 0.78f);

        /// <summary>
        /// O mesmo vidro para a lavagem de uma superfície sem moldura. Mais opaco que
        /// <see cref="Glass"/> de propósito: aqui ele é multiplicado por uma rampa de alfa, então
        /// precisa de corpo no meio para o texto se ler contra o céu claro de Uruk.
        /// </summary>
        public static readonly Color WashGlass = new Color(0.02f, 0.1f, 0.14f, 0.9f);

        // Cores de rich text. Eram 16 literais espalhados pelo menu de pausa.
        public const string AccentHex = "#9FEFFF";   // destaque, títulos de seção, nome do Navin
        public const string DimHex = "#9FB8C0";      // secundário, explicação, legenda
        public const string LockedHex = "#4E6B74";   // o que ainda não se tem

        /// <summary>Alfa de repouso das scanlines numa superfície sem moldura: quase nada.</summary>
        public const float ScanlineRest = 0.07f;
        /// <summary>Alfa das scanlines durante o glitch.</summary>
        public const float ScanlinePeak = 0.2f;

        /// <summary>Quanto o fantasma cromático fica atrás do texto.</summary>
        public static readonly Vector2 GhostShift = new Vector2(-1.5f, -1.5f);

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
            scanlines = Scanlines(frame, accent, 0.18f);
            Border(frame, borderThickness, Tint(accent, 0.9f));
            return frame;
        }

        /// <summary>
        /// O fantasma cromático que fica atrás do texto, deslocado um pixel e meio. Chame ANTES de
        /// criar o rótulo de verdade, para que ele fique atrás na ordem de irmãos.
        /// <para>
        /// O fantasma recebe o mesmo texto SEM tags de cor: uma tag de cor sobrescreve a cor do
        /// vértice e o fantasma apareceria opaco, por cima do original em vez de atrás.
        /// </para>
        /// </summary>
        public static TextMeshProUGUI Ghost(Transform parent, float size, TextAlignmentOptions align,
            Vector2 offsetMin, Vector2 offsetMax, Color accent)
        {
            var ghost = Label(parent, string.Empty, size, align, offsetMin + GhostShift, offsetMax + GhostShift);
            ghost.name = "Ghost";
            ghost.color = Tint(accent, 0.3f);
            return ghost;
        }

        /// <summary>
        /// A superfície das HUDs de jogo: nenhuma borda. O vidro é uma lavagem que se dissolve
        /// virando o centro da tela, e a única linha reta é um traço de 2 px na beirada —
        /// estrutura suficiente para o texto se pendurar, sem desenhar uma janela.
        /// </summary>
        public static RectTransform Holo(Transform parent, Color accent, HoloEdge edge, out RawImage scanlines)
        {
            var frame = Box(parent, "Holo", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.clear);

            if (edge == HoloEdge.None)
            {
                // Sem beirada a que se encostar, o vidro vira um feixe: denso no meio, dissolvido
                // nas duas pontas. São duas metades, cada uma densa para o centro.
                Wash(frame, Vector2.zero, new Vector2(0.5f, 1f), false);
                Wash(frame, new Vector2(0.5f, 0f), Vector2.one, true);
            }
            else
            {
                Wash(frame, Vector2.zero, Vector2.one, edge == HoloEdge.Left);
            }

            scanlines = Scanlines(frame, accent, ScanlineRest);

            if (edge == HoloEdge.Right)
                Box(frame, "Tick", new Vector2(1f, 0f), Vector2.one,
                    new Vector2(-2f, 0f), Vector2.zero, Tint(accent, 0.75f));
            else if (edge == HoloEdge.Left)
                Box(frame, "Tick", Vector2.zero, new Vector2(0f, 1f),
                    Vector2.zero, new Vector2(2f, 0f), Tint(accent, 0.75f));

            return frame;
        }

        /// <summary>
        /// Uma faixa de vidro em rampa. O gradiente é denso na ponta direita, então
        /// <paramref name="mirror"/> inverte o uvRect para pôr o denso à esquerda.
        /// </summary>
        private static void Wash(Transform parent, Vector2 anchorMin, Vector2 anchorMax, bool mirror)
        {
            var wash = new GameObject("Wash", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            var rt = wash.rectTransform;
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            wash.texture = GradientTexture();
            wash.color = WashGlass;
            wash.raycastTarget = false;
            wash.uvRect = mirror ? new Rect(1f, 0f, -1f, 1f) : new Rect(0f, 0f, 1f, 1f);
        }

        private static RawImage Scanlines(Transform parent, Color accent, float alpha)
        {
            var scanlines = new GameObject("Scanlines", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            Stretch(scanlines.rectTransform, parent, Vector2.zero, Vector2.zero);
            scanlines.texture = ScanlineTexture();
            scanlines.color = Tint(accent, alpha);
            scanlines.raycastTarget = false;
            return scanlines;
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

        private static Texture2D gradientTexture;

        /// <summary>
        /// Rampa horizontal de alfa: transparente numa ponta, cheia na outra. Em S, não linear —
        /// as duas pontas são o que faz a superfície parecer dissolvida, e o meio precisa de
        /// corpo suficiente para o texto se ler contra um céu claro.
        /// </summary>
        public static Texture2D GradientTexture()
        {
            if (gradientTexture != null) return gradientTexture;
            const int width = 64;
            gradientTexture = new Texture2D(width, 1, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color[width];
            for (int i = 0; i < width; i++)
            {
                float t = i / (float)(width - 1);
                pixels[i] = new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, t));
            }
            gradientTexture.SetPixels(pixels);
            gradientTexture.Apply();
            return gradientTexture;
        }
    }

    /// <summary>
    /// A distorção mínima de um holograma: um deslocamento de um piscar, a cada poucos segundos.
    /// <para>
    /// Não é animação contínua, de propósito — um painel que se mexe sem parar cansa, e um que se
    /// mexe uma vez parece projetado. <see cref="Fire"/> dispara na hora, que é como uma mudança de
    /// conteúdo se anuncia sem precisar de pulso: nenhum HUD escala, porque um painel que pulsa
    /// lê como interface quebrada.
    /// </para>
    /// </summary>
    public struct HoloGlitch
    {
        private const float Duration = 0.08f;
        private Vector2 home;
        private bool homed;
        private float nextAt, until, shift;

        /// <summary>Glitch agora, e reagenda o próximo.</summary>
        public void Fire()
        {
            float now = Time.unscaledTime;
            until = now + Duration;
            shift = Random.value < 0.5f ? -2f : 2f;
            nextAt = now + Random.Range(2.5f, 6f);
        }

        /// <summary>Uma chamada por quadro. Guarda a posição de repouso na primeira.</summary>
        public void Tick(RectTransform content, RawImage scanlines, Color accent)
        {
            float now = Time.unscaledTime;
            if (!homed && content != null)
            {
                home = content.anchoredPosition;
                homed = true;
                nextAt = now + Random.Range(1f, 4f);
            }
            if (nextAt > 0f && now >= nextAt) Fire();

            bool on = now < until;
            if (content != null && homed)
                content.anchoredPosition = on ? home + new Vector2(shift, 0f) : home;
            if (scanlines != null)
                scanlines.color = HoloStyle.Tint(accent,
                    on ? HoloStyle.ScanlinePeak : HoloStyle.ScanlineRest);
        }
    }
}
