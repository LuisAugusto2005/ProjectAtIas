using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// UI do menu do globo, montada em código no mesmo estilo holográfico do menu de pausa:
/// marcadores sobre cada região, cartão com os dados da região focada, dicas de controle e fade.
/// </summary>
[DefaultExecutionOrder(100)] // markers follow the camera after CameraOrbitController.LateUpdate moved it
public class RegionUIPanel : MonoBehaviour
{
    public Color holoColor = new Color(0.35f, 0.95f, 1f, 1f);
    public Color lockedColor = new Color(0.62f, 0.66f, 0.72f, 1f);
    [Tooltip("Cor de uma região já restaurada: concluída e fechada para sempre.")]
    public Color completedColor = new Color(1f, 0.8f, 0.42f, 1f);
    public float cardAnimationDuration = 0.25f;

    private const float CardSlide = 40f;
    // The card is laid out at 520x500 and scaled up as a whole, so text and spacing grow together.
    private const float CardScale = 1.45f;

    private sealed class Marker
    {
        public RegionHotspot region;
        public RectTransform root, diamond, ping;
        public CanvasGroup group, pingGroup;
        public TextMeshProUGUI label;
        public float scale = 1f;
    }

    private RegionSelector selector;
    private Marker[] markers;
    private Canvas canvas;
    private RectTransform markerLayer, titleBox, hintBar;
    private TextMeshProUGUI titleSubtitle;
    private CanvasGroup banner;
    private TextMeshProUGUI bannerLabel;
    private CanvasGroup card;
    private RectTransform cardRect;
    private TextMeshProUGUI cardIndex, cardName, cardSubtitle, cardDescription, cardStatus, enterLabel, hints;
    private Image statusDot;
    private Button enterButton;
    private Image fade;
    private Coroutine cardAnimation;

    public void Init(RegionSelector owner)
    {
        selector = owner;
        BuildUi();
        StartCoroutine(FadeIn());
    }

    public void Show(RegionHotspot region)
    {
        var regions = selector.Regions;
        cardIndex.text = $"{System.Array.IndexOf(regions, region) + 1} / {regions.Length}";
        cardName.text = region.regionName.ToUpperInvariant();
        cardSubtitle.text = region.subtitle;
        cardDescription.text = region.description;

        Color accent = Accent(region);
        cardSubtitle.color = accent;
        statusDot.color = accent;
        cardStatus.text = region.locked ? "Em breve: esta região ainda está sendo construída"
            : region.Completed ? "Restaurada: esta história já foi contada e não se abre de novo"
            : "Disponível para explorar";
        enterButton.interactable = region.CanEnter;
        enterLabel.text = region.CanEnter ? "Entrar  <size=70%><color=#9FB8C0>Enter</color></size>"
            : region.Completed ? "Restaurada" : "Em breve";

        AnimateCard(true);
    }

    public void Hide() => AnimateCard(false);

    /// <summary>
    /// The title screen draws over the same planet: while it is up, the globe's own markers, heading and hints
    /// step aside. Coming back refreshes the heading, which counts the restored regions.
    /// </summary>
    public void SetGlobeUiVisible(bool visible)
    {
        if (markerLayer == null) return;
        markerLayer.gameObject.SetActive(visible);
        titleBox.gameObject.SetActive(visible);
        hintBar.gameObject.SetActive(visible);
        if (visible) RefreshHeading();
    }

    /// <summary>A line in the middle of the screen (the whole globe restored), faded in; null or empty hides it.</summary>
    public void ShowBanner(string text)
    {
        if (banner == null) return;
        if (!string.IsNullOrEmpty(text)) bannerLabel.text = text;
        StartCoroutine(FadeGroup(banner, string.IsNullOrEmpty(text) ? 0f : 1f, 0.6f));
    }

    private static IEnumerator FadeGroup(CanvasGroup group, float to, float seconds)
    {
        float from = group.alpha;
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / seconds)
        {
            group.alpha = Mathf.Lerp(from, to, t);
            yield return null;
        }
        group.alpha = to;
    }

    private void RefreshHeading()
    {
        if (titleSubtitle == null || selector == null) return;
        int open = 0, done = 0;
        foreach (var region in selector.Regions)
        {
            if (region.locked) continue;
            open++;
            if (region.Completed) done++;
        }
        string count = done == 0 ? "" : done == open ? "  •  todas restauradas" : $"  •  {done} de {open} restauradas";
        titleSubtitle.text = "<color=#" + ColorUtility.ToHtmlStringRGB(holoColor) + ">Escolha uma região do globo</color>" +
                             (count.Length > 0 ? "<color=#" + ColorUtility.ToHtmlStringRGB(completedColor) + ">" + count + "</color>" : "");
    }

    public void SetFade(float alpha)
    {
        fade.color = new Color(0f, 0f, 0f, alpha);
        fade.raycastTarget = alpha > 0.01f; // blocks clicks while the screen is going dark
    }

    private IEnumerator FadeIn()
    {
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.6f)
        {
            SetFade(1f - t);
            yield return null;
        }
        SetFade(0f);
    }

    void LateUpdate()
    {
        if (selector == null) return;

        Camera cam = selector.mainCamera;
        float time = Time.unscaledTime;
        for (int i = 0; i < markers.Length; i++)
        {
            Marker m = markers[i];
            Vector3 screen = cam.WorldToScreenPoint(m.region.transform.position);
            float alpha = screen.z > 0f ? Mathf.Clamp01((selector.FacingCamera(m.region) - 0.1f) / 0.25f) : 0f;
            m.group.alpha = alpha;
            if (alpha <= 0f) continue;

            bool current = m.region == selector.CurrentRegion;
            bool hovered = m.region == selector.HoveredRegion;
            // Works for overlay and camera canvases (the PlayMode capture test renders through the camera).
            Camera uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(markerLayer, screen, uiCamera, out Vector2 local);
            m.root.anchoredPosition = local;

            float target = hovered || current ? 1.6f : 1f;
            m.scale = Mathf.Lerp(m.scale, target, 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime));
            m.diamond.localScale = Vector3.one * (m.scale * (1f + 0.08f * Mathf.Sin(time * 3f + i)));

            // Sonar ping: an outline that grows and fades every two seconds.
            float ping = Mathf.Repeat(time * 0.5f + i * 0.27f, 1f);
            m.ping.localScale = Vector3.one * (m.scale * (1f + ping * 2.2f));
            m.pingGroup.alpha = (1f - ping) * (m.region.locked || m.region.Completed ? 0.35f : 0.8f);

            // The focused region's name is already on the card.
            m.label.alpha = current ? 0f : hovered ? 1f : selector.IsFocused ? 0.45f : 0.8f;
            m.label.text = hovered
                ? $"<b>{m.region.regionName}</b>\n<size=75%><color=#{ColorUtility.ToHtmlStringRGB(Accent(m.region))}>{(m.region.locked ? "Em breve" : m.region.Completed ? "Restaurada" : m.region.subtitle)}</color></size>"
                : m.region.regionName;
        }

        hints.text = selector.IsFocused
            ? "Enter  entrar     •     Esc  voltar     •     A / D  outras regiões"
            : selector.CurrentRegion == null
                ? "Arraste para girar     •     Role para aproximar     •     Clique em uma região     •     A / D  alternar     •     Esc  título"
                : "";
    }

    private Color Accent(RegionHotspot region) => region.locked ? lockedColor : region.Completed ? completedColor : holoColor;

    private void AnimateCard(bool show)
    {
        if (cardAnimation != null) StopCoroutine(cardAnimation);
        cardAnimation = StartCoroutine(AnimateCardRoutine(show));
    }

    private IEnumerator AnimateCardRoutine(bool show)
    {
        card.interactable = card.blocksRaycasts = show;
        float from = card.alpha, to = show ? 1f : 0f;
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / cardAnimationDuration)
        {
            float eased = 1f - (1f - t) * (1f - t);
            card.alpha = Mathf.Lerp(from, to, eased);
            cardRect.anchoredPosition = new Vector2(-72f + (1f - card.alpha) * CardSlide, 0f);
            yield return null;
        }
        card.alpha = to;
        cardRect.anchoredPosition = new Vector2(-72f + (1f - to) * CardSlide, 0f);
        cardAnimation = null;
    }

    private void BuildUi()
    {
        var canvasGo = new GameObject("Globe Menu UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.transform.SetParent(transform, false);
        canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        Transform root = canvasGo.transform;

        // Markers go first so the card and the fade draw over them.
        markerLayer = new GameObject("Markers", typeof(RectTransform)).GetComponent<RectTransform>();
        Stretch(markerLayer, root, Vector2.zero, Vector2.zero);
        var regions = selector.Regions;
        markers = new Marker[regions.Length];
        for (int i = 0; i < regions.Length; i++)
            markers[i] = BuildMarker(markerLayer, regions[i]);

        titleBox = Box(root, "Title", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(56f, -150f), new Vector2(960f, -48f), Color.clear);
        Label(titleBox, "ATLAS", 54, TextAlignmentOptions.TopLeft, Vector2.zero, Vector2.zero).characterSpacing = 18f;
        titleSubtitle = Label(titleBox, "", 20, TextAlignmentOptions.BottomLeft, Vector2.zero, Vector2.zero);
        titleSubtitle.characterSpacing = 4f;
        RefreshHeading();

        hintBar = Box(root, "Hints", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-760f, 28f), new Vector2(760f, 64f), Color.clear);
        hints = Label(hintBar, "", 17, TextAlignmentOptions.Center, Vector2.zero, Vector2.zero);
        hints.color = new Color(0.62f, 0.72f, 0.75f, 1f);

        BuildCard(root);

        var bannerRect = Box(root, "Banner", new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, 140f), new Vector2(0f, 300f), Color.clear);
        banner = bannerRect.gameObject.AddComponent<CanvasGroup>();
        banner.alpha = 0f;
        banner.blocksRaycasts = false;
        bannerLabel = Label(bannerRect, "", 34, TextAlignmentOptions.Center, Vector2.zero, Vector2.zero);
        bannerLabel.characterSpacing = 6f;
        bannerLabel.outlineWidth = 0.2f;
        bannerLabel.outlineColor = new Color32(0, 0, 0, 200);

        fade = Box(root, "Fade", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.black).GetComponent<Image>();
        SetFade(0f);
    }

    private Marker BuildMarker(Transform parent, RegionHotspot region)
    {
        var m = new Marker { region = region };
        m.root = new GameObject(region.regionName, typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
        m.root.SetParent(parent, false);
        m.root.sizeDelta = Vector2.zero;
        m.group = m.root.GetComponent<CanvasGroup>();
        m.group.blocksRaycasts = false; // picking is done in screen space by RegionSelector
        Color accent = Accent(region);

        // A rotated square reads as a diamond pin; no sprite asset needed.
        m.ping = Box(m.root, "Ping", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-9f, -9f), new Vector2(9f, 9f), Color.clear);
        m.ping.localRotation = Quaternion.Euler(0f, 0f, 45f);
        m.pingGroup = m.ping.gameObject.AddComponent<CanvasGroup>();
        Border(m.ping, 2f, accent);

        m.diamond = Box(m.root, "Diamond", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-7f, -7f), new Vector2(7f, 7f), accent);
        m.diamond.localRotation = Quaternion.Euler(0f, 0f, 45f);
        Box(m.diamond, "Core", Vector2.zero, Vector2.one, new Vector2(4f, 4f), new Vector2(-4f, -4f), Color.white);

        var labelBox = Box(m.root, "Label", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(22f, -40f), new Vector2(400f, 40f), Color.clear);
        m.label = Label(labelBox, region.regionName, 20, TextAlignmentOptions.Left, Vector2.zero, Vector2.zero);
        m.label.outlineWidth = 0.2f;
        m.label.outlineColor = new Color32(0, 0, 0, 200);
        return m;
    }

    private void BuildCard(Transform root)
    {
        cardRect = Box(root, "Region Card", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, Vector2.zero, new Color(0.02f, 0.1f, 0.14f, 0.82f));
        cardRect.pivot = new Vector2(1f, 0.5f);
        cardRect.sizeDelta = new Vector2(520f, 500f);
        cardRect.localScale = Vector3.one * CardScale;
        cardRect.GetComponent<Image>().raycastTarget = true; // clicks on the card must not reach markers behind it
        card = cardRect.gameObject.AddComponent<CanvasGroup>();
        card.alpha = 0f;
        card.interactable = card.blocksRaycasts = false;
        Border(cardRect, 2f, Tint(0.9f));

        var scanlines = new GameObject("Scanlines", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
        Stretch(scanlines.rectTransform, cardRect, Vector2.zero, Vector2.zero);
        scanlines.texture = ScanlineTexture();
        scanlines.uvRect = new Rect(0f, 0f, 1f, 500f / 4f);
        scanlines.color = Tint(0.12f);
        scanlines.raycastTarget = false;

        var header = Box(cardRect, "Header", new Vector2(0f, 1f), Vector2.one, new Vector2(28f, -50f), new Vector2(-28f, -12f), Color.clear);
        Label(header, "ATLAS  //  DESTINO", 16, TextAlignmentOptions.Left, Vector2.zero, Vector2.zero).characterSpacing = 8f;
        cardIndex = Label(header, "", 16, TextAlignmentOptions.Right, new Vector2(0f, 0f), new Vector2(-84f, 0f));
        ButtonAt(header, "<", 18, new Vector2(1f, 0f), Vector2.one, new Vector2(-72f, 2f), new Vector2(-38f, -2f), () => selector.Cycle(-1));
        ButtonAt(header, ">", 18, new Vector2(1f, 0f), Vector2.one, new Vector2(-34f, 2f), new Vector2(0f, -2f), () => selector.Cycle(1));
        Box(cardRect, "Divider", new Vector2(0f, 1f), Vector2.one, new Vector2(20f, -56f), new Vector2(-20f, -54f), Tint(0.6f));

        var body = Box(cardRect, "Body", Vector2.zero, Vector2.one, new Vector2(28f, 92f), new Vector2(-28f, -70f), Color.clear);
        cardName = Label(body, "", 40, TextAlignmentOptions.TopLeft, Vector2.zero, Vector2.zero);
        cardName.fontStyle = FontStyles.Bold;
        cardName.characterSpacing = 4f;
        cardSubtitle = Label(body, "", 20, TextAlignmentOptions.TopLeft, Vector2.zero, new Vector2(0f, -54f));
        cardDescription = Label(body, "", 19, TextAlignmentOptions.TopLeft, new Vector2(0f, 36f), new Vector2(0f, -100f));
        cardDescription.color = new Color(0.86f, 0.93f, 0.95f, 1f);
        cardDescription.lineSpacing = 8f;

        var status = Box(body, "Status", Vector2.zero, new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 28f), Color.clear);
        statusDot = Box(status, "Dot", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(2f, -5f), new Vector2(12f, 5f), holoColor).GetComponent<Image>();
        statusDot.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        cardStatus = Label(status, "", 16, TextAlignmentOptions.Left, new Vector2(24f, 0f), Vector2.zero);
        cardStatus.color = new Color(0.62f, 0.72f, 0.75f, 1f);

        enterButton = ButtonAt(cardRect, "", 22, Vector2.zero, new Vector2(0.62f, 0f), new Vector2(28f, 26f), new Vector2(-8f, 76f), () => selector.EnterRegion());
        enterLabel = enterButton.GetComponentInChildren<TextMeshProUGUI>();
        ButtonAt(cardRect, "Voltar  <size=70%><color=#9FB8C0>Esc</color></size>", 20, new Vector2(0.62f, 0f), new Vector2(1f, 0f),
            new Vector2(8f, 26f), new Vector2(-28f, 76f), () => selector.GoBackToOverview());
    }

    // Helpers below mirror Atlas.UI.PauseMenuController's (private there) so both menus share one look.
    private Color Tint(float alpha) => new Color(holoColor.r, holoColor.g, holoColor.b, alpha);

    private static void Stretch(RectTransform rt, Transform parent, Vector2 offsetMin, Vector2 offsetMax)
    {
        rt.SetParent(parent, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = offsetMin;
        rt.offsetMax = offsetMax;
    }

    private static RectTransform Box(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, Color color)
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

    // uGUI Outline duplicates the whole filled quad, so edges are drawn as four thin boxes instead.
    private static void Border(Transform parent, float thickness, Color color)
    {
        Box(parent, "Edge", new Vector2(0f, 1f), Vector2.one, new Vector2(0f, -thickness), Vector2.zero, color);
        Box(parent, "Edge", Vector2.zero, new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, thickness), color);
        Box(parent, "Edge", Vector2.zero, new Vector2(0f, 1f), Vector2.zero, new Vector2(thickness, 0f), color);
        Box(parent, "Edge", new Vector2(1f, 0f), Vector2.one, new Vector2(-thickness, 0f), Vector2.zero, color);
    }

    private static TextMeshProUGUI Label(Transform parent, string text, float size, TextAlignmentOptions align, Vector2 offsetMin, Vector2 offsetMax)
    {
        var label = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        Stretch(label.rectTransform, parent, offsetMin, offsetMax);
        label.text = text;
        label.fontSize = size;
        label.alignment = align;
        label.color = Color.white;
        label.textWrappingMode = TextWrappingModes.Normal;
        label.raycastTarget = false;
        return label;
    }

    private Button ButtonAt(Transform parent, string text, float size, Vector2 anchorMin, Vector2 anchorMax,
        Vector2 offsetMin, Vector2 offsetMax, UnityAction onClick)
    {
        var rt = Box(parent, "Button", anchorMin, anchorMax, offsetMin, offsetMax, Color.white);
        rt.GetComponent<Image>().raycastTarget = true;
        Border(rt, 1f, Tint(0.6f));
        var button = rt.gameObject.AddComponent<Button>();
        var colors = button.colors;
        colors.normalColor = Tint(0.12f);
        colors.highlightedColor = Tint(0.4f);
        colors.selectedColor = Tint(0.12f); // keyboard input is read directly, so a clicked button should not stay lit
        colors.pressedColor = Tint(0.7f);
        colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.1f);
        colors.fadeDuration = 0.08f;
        button.colors = colors;
        button.onClick.AddListener(onClick);
        Label(rt, text, size, TextAlignmentOptions.Center, new Vector2(6f, 2f), new Vector2(-6f, -2f));
        return button;
    }

    private static Texture2D ScanlineTexture()
    {
        var texture = new Texture2D(1, 4, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Point };
        texture.SetPixels(new[] { Color.clear, Color.clear, Color.white, Color.clear });
        texture.Apply();
        return texture;
    }
}
