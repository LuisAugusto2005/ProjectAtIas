using System;
using System.Collections;
using System.Collections.Generic;
using Atlas.Audio;
using Atlas.Core;
using Atlas.UI;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;

/// <summary>
/// The title screen, drawn over the globe scene's turning planet (<see cref="RegionSelector"/> shifts the planet to
/// the right and hands this the input while it is up): Continuar, Novo jogo, Epílogo, Créditos, the music volume and
/// Sair. Rows are read by hand from the keyboard, the gamepad and the mouse, like the globe's own input, so nothing
/// depends on an EventSystem selection. Built in code in the holographic style; unscaled time throughout.
/// </summary>
public sealed class TitleMenu : MonoBehaviour
{
    [Tooltip("Fonte do título PROJECT ATLAS. Vazio: a fonte padrão do TextMeshPro. (Atlas > Globe Menu > Setup Regions preenche.)")]
    public TMP_FontAsset titleFont;

    private const float RowHeight = 62f;
    private const float RowGap = 10f;
    private const float RowWidth = 520f;
    private const float StickRepeat = 0.22f;

    private sealed class Row
    {
        public string id;
        public Func<bool> visible;
        public Func<string> label;
        public Func<string> detail;
        public Action confirm;
        public Action<int> adjust; // left / right, for the volume
        public RectTransform rect;
        public Image fill, bar;
        public TextMeshProUGUI text, sub;
    }

    private enum Panel { Main, ConfirmNew, Credits }

    private RegionSelector selector;
    private Canvas canvas;
    private CanvasGroup group, mainGroup, confirmGroup, creditsGroup;
    private RectTransform column, creditsScroll, creditsViewport;
    private TextMeshProUGUI confirmText, hints;
    private readonly List<Row> rows = new List<Row>();
    private readonly List<Row> confirmRows = new List<Row>();
    private int selected, confirmSelected = 1;
    private Panel panel = Panel.Main;
    private bool shown;
    private float stickTimer;
    private Coroutine fadeRoutine;

    public void Init(RegionSelector owner)
    {
        selector = owner;
        if (canvas == null) Build();
        group.alpha = 0f;
        group.blocksRaycasts = false;
    }

    public void Show()
    {
        shown = true;
        panel = Panel.Main;
        SetPanel(Panel.Main);
        Layout();
        selected = FirstVisible();
        Fade(1f, 0.6f);
    }

    public void Hide()
    {
        shown = false;
        Fade(0f, 0.35f);
    }

    // ---------------------------------------------------------------- input

    private void Update()
    {
        if (!shown || selector == null || !selector.IsTitleShown) return;
        var keyboard = Keyboard.current;
        var pad = Gamepad.current;
        int move = VerticalStep(keyboard, pad);
        bool confirm = Pressed(keyboard?.enterKey, keyboard?.numpadEnterKey, keyboard?.spaceKey, keyboard?.eKey, pad?.buttonSouth);
        bool back = Pressed(keyboard?.escapeKey, keyboard?.backspaceKey, pad?.buttonEast);
        int side = Pressed(keyboard?.rightArrowKey, keyboard?.dKey, pad?.dpad.right) ? 1
            : Pressed(keyboard?.leftArrowKey, keyboard?.aKey, pad?.dpad.left) ? -1 : 0;

        switch (panel)
        {
            case Panel.Main:
                PointerOver(rows, ref selected, out bool clicked);
                if (move != 0) selected = NextVisible(selected, move);
                var row = selected >= 0 && selected < rows.Count ? rows[selected] : null;
                if (row != null && side != 0) row.adjust?.Invoke(side);
                if (row != null && (confirm || clicked)) row.confirm?.Invoke();
                break;
            case Panel.ConfirmNew:
                PointerOver(confirmRows, ref confirmSelected, out bool yes);
                if (move != 0 || side != 0) confirmSelected = 1 - confirmSelected;
                if (back) { SetPanel(Panel.Main); break; }
                if (confirm || yes) confirmRows[confirmSelected].confirm?.Invoke();
                break;
            case Panel.Credits:
                bool fast = keyboard != null && (keyboard.enterKey.isPressed || keyboard.spaceKey.isPressed) ||
                            pad != null && pad.buttonSouth.isPressed;
                ScrollCredits(fast ? 6f : 1f);
                if (back || Mouse.current != null && Mouse.current.leftButton.wasReleasedThisFrame) SetPanel(Panel.Main);
                break;
        }
        Paint();
    }

    private int VerticalStep(Keyboard keyboard, Gamepad pad)
    {
        if (Pressed(keyboard?.downArrowKey, keyboard?.sKey, pad?.dpad.down)) return 1;
        if (Pressed(keyboard?.upArrowKey, keyboard?.wKey, pad?.dpad.up)) return -1;
        float y = pad != null ? pad.leftStick.ReadValue().y : 0f;
        if (Mathf.Abs(y) < 0.6f)
        {
            stickTimer = 0f;
            return 0;
        }
        stickTimer -= Time.unscaledDeltaTime;
        if (stickTimer > 0f) return 0;
        stickTimer = StickRepeat;
        return y < 0f ? 1 : -1;
    }

    private static bool Pressed(params ButtonControl[] controls)
    {
        foreach (var control in controls)
            if (control != null && control.wasPressedThisFrame) return true;
        return false;
    }

    /// <summary>The mouse picks the row it is over (only when it moved, so the keyboard keeps its choice).</summary>
    private void PointerOver(List<Row> list, ref int index, out bool clicked)
    {
        clicked = false;
        var mouse = Mouse.current;
        if (mouse == null) return;
        Vector2 point = mouse.position.ReadValue();
        bool moved = mouse.delta.ReadValue().sqrMagnitude > 0.01f;
        for (int i = 0; i < list.Count; i++)
        {
            var row = list[i];
            if (!row.rect.gameObject.activeInHierarchy) continue;
            if (!RectTransformUtility.RectangleContainsScreenPoint(row.rect, point, null)) continue;
            if (moved) index = i;
            if (mouse.leftButton.wasReleasedThisFrame)
            {
                index = i;
                clicked = true;
            }
        }
    }

    private int FirstVisible()
    {
        for (int i = 0; i < rows.Count; i++)
            if (rows[i].visible()) return i;
        return 0;
    }

    private int NextVisible(int from, int step)
    {
        for (int n = 1; n <= rows.Count; n++)
        {
            int i = ((from + step * n) % rows.Count + rows.Count) % rows.Count;
            if (rows[i].visible()) return i;
        }
        return from;
    }

    // ---------------------------------------------------------------- actions

    private void NewGame()
    {
        if (AtlasProgress.HasSave)
        {
            confirmText.text = "<b>Começar do zero?</b>\n\n<size=80%><color=" + HoloStyle.DimHex + ">" + SaveSummary() +
                               " O progresso salvo será apagado.</color></size>";
            confirmSelected = 1;
            SetPanel(Panel.ConfirmNew);
            return;
        }
        StartNew();
    }

    private void StartNew()
    {
        AtlasProgress.ResetAll();
        shown = false;
        selector.LoadScene(AtlasProgress.IntroScene);
    }

    private void StepVolume(int direction)
    {
        float v = Mathf.Round(MusicDirector.UserVolume * 10f) / 10f + direction * 0.1f;
        MusicDirector.UserVolume = Mathf.Clamp01(v);
    }

    private static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private string SaveSummary()
    {
        int done = 0, open = 0;
        foreach (var region in selector.Regions)
        {
            if (region.locked) continue;
            open++;
            if (region.Completed) done++;
        }
        if (done == 0) return "Você passou pelo Núcleo, mas ainda não restaurou nenhuma região.";
        return done == open ? "As quatro regiões já foram restauradas." : $"{done} de {open} regiões restauradas.";
    }

    // ---------------------------------------------------------------- drawing

    private void Paint()
    {
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3f);
        var list = panel == Panel.ConfirmNew ? confirmRows : rows;
        int current = panel == Panel.ConfirmNew ? confirmSelected : selected;
        for (int i = 0; i < list.Count; i++)
        {
            var row = list[i];
            bool on = i == current && panel != Panel.Credits;
            row.fill.color = HoloStyle.Tint(HoloStyle.Accent, on ? 0.18f + 0.06f * pulse : 0.05f);
            row.bar.color = HoloStyle.Tint(HoloStyle.Accent, on ? 1f : 0f);
            if (row.label != null) row.text.text = row.label();
            row.text.color = on ? Color.white : new Color(0.78f, 0.88f, 0.9f, 1f);
            if (row.sub != null)
            {
                string detail = row.detail?.Invoke() ?? "";
                row.sub.text = detail;
                row.sub.alpha = on ? 1f : 0.55f;
            }
        }
        hints.text = panel == Panel.Credits
            ? "Esc  voltar     •     Enter  acelerar"
            : panel == Panel.ConfirmNew
                ? "Setas  escolher     •     Enter  confirmar     •     Esc  voltar"
                : "W / S  escolher     •     Enter  confirmar" +
                  (list[current].adjust != null ? "     •     A / D  ajustar" : "");
    }

    /// <summary>Stacks the visible rows from the top; rows that do not apply (Continuar without a save) collapse.</summary>
    private void Layout()
    {
        float y = 0f;
        foreach (var row in rows)
        {
            bool on = row.visible();
            row.rect.gameObject.SetActive(on);
            if (!on) continue;
            row.rect.anchoredPosition = new Vector2(0f, -y);
            y += RowHeight + RowGap;
        }
        if (selected < 0 || selected >= rows.Count || !rows[selected].visible()) selected = FirstVisible();
    }

    private void SetPanel(Panel next)
    {
        panel = next;
        mainGroup.alpha = next == Panel.Credits ? 0.15f : next == Panel.ConfirmNew ? 0.35f : 1f;
        confirmGroup.alpha = next == Panel.ConfirmNew ? 1f : 0f;
        creditsGroup.alpha = next == Panel.Credits ? 1f : 0f;
        if (next == Panel.Credits) creditsScroll.anchoredPosition = Vector2.zero;
        if (next == Panel.Main) Layout();
    }

    private void ScrollCredits(float speed)
    {
        float height = creditsScroll.rect.height;
        float view = creditsViewport.rect.height;
        var p = creditsScroll.anchoredPosition;
        p.y += 34f * speed * Time.unscaledDeltaTime;
        if (p.y > height + 40f) p.y = -view; // loops: it comes back in from below
        creditsScroll.anchoredPosition = p;
    }

    private void Fade(float to, float seconds)
    {
        if (fadeRoutine != null) StopCoroutine(fadeRoutine);
        fadeRoutine = StartCoroutine(FadeRoutine(to, seconds));
    }

    private IEnumerator FadeRoutine(float to, float seconds)
    {
        group.blocksRaycasts = to > 0.5f;
        float from = group.alpha;
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / seconds)
        {
            float e = 1f - (1f - t) * (1f - t);
            group.alpha = Mathf.Lerp(from, to, e);
            column.anchoredPosition = new Vector2(120f - (1f - group.alpha) * 40f, column.anchoredPosition.y);
            yield return null;
        }
        group.alpha = to;
        column.anchoredPosition = new Vector2(120f - (1f - to) * 40f, column.anchoredPosition.y);
        fadeRoutine = null;
    }

    // ---------------------------------------------------------------- building

    private void Build()
    {
        var go = new GameObject("Title Menu UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.transform.SetParent(transform, false);
        canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 5; // under the globe UI (10), whose fade has to cover the title too
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        group = go.AddComponent<CanvasGroup>();

        // A dark wash on the left, so the column reads against the stars and the planet's lit side.
        var wash = new GameObject("Wash", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
        wash.rectTransform.SetParent(go.transform, false);
        wash.rectTransform.anchorMin = Vector2.zero;
        wash.rectTransform.anchorMax = new Vector2(0.62f, 1f);
        wash.rectTransform.offsetMin = wash.rectTransform.offsetMax = Vector2.zero;
        wash.texture = HorizontalRamp();
        wash.color = new Color(0f, 0.02f, 0.04f, 0.85f);
        wash.raycastTarget = false;

        column = new GameObject("Column", typeof(RectTransform)).GetComponent<RectTransform>();
        column.SetParent(go.transform, false);
        column.anchorMin = column.anchorMax = new Vector2(0f, 0.5f);
        column.pivot = new Vector2(0f, 0.5f);
        column.sizeDelta = new Vector2(900f, 900f);
        column.anchoredPosition = new Vector2(120f, 0f);

        var header = HoloStyle.Box(column, "Header", new Vector2(0f, 1f), Vector2.one, new Vector2(0f, -330f), new Vector2(0f, -40f), Color.clear);
        var small = HoloStyle.Label(header, $"<color={HoloStyle.AccentHex}>PROJECT</color>", 30, TextAlignmentOptions.TopLeft, new Vector2(6f, 0f), Vector2.zero);
        small.characterSpacing = 42f;
        var big = HoloStyle.Label(header, "ATLAS", 168, TextAlignmentOptions.TopLeft, new Vector2(0f, 0f), new Vector2(0f, -34f));
        big.characterSpacing = 30f;
        big.fontStyle = FontStyles.Bold;
        if (titleFont != null) small.font = big.font = titleFont;
        var tagline = HoloStyle.Label(header, "Quatro lugares, quatro épocas, e uma IA em pane em cada um.", 24,
            TextAlignmentOptions.BottomLeft, new Vector2(6f, 0f), Vector2.zero);
        tagline.color = new Color(0.78f, 0.88f, 0.9f, 0.9f);
        HoloStyle.Box(header, "Rule", Vector2.zero, new Vector2(0f, 0f), new Vector2(6f, -18f), new Vector2(206f, -16f), HoloStyle.Tint(HoloStyle.Accent, 0.8f));

        var mainRect = HoloStyle.Box(column, "Rows", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -900f), new Vector2(RowWidth, -390f), Color.clear);
        mainGroup = mainRect.gameObject.AddComponent<CanvasGroup>();
        AddRow(mainRect, "continue", () => AtlasProgress.HasSave, () => "Continuar", () => ContinueDetail(), () => selector.HideTitle());
        AddRow(mainRect, "new", () => true, () => "Novo jogo",
            () => AtlasProgress.HasSave ? "Apaga o progresso e volta ao Núcleo" : "Começa pelo Núcleo do Atlas", NewGame);
        AddRow(mainRect, "epilogue", () => AtlasProgress.EndingSeen, () => "Epílogo", () => "Rever o museu e os créditos",
            () => { shown = false; selector.LoadScene(AtlasProgress.EndingScene); });
        AddRow(mainRect, "credits", () => true, () => "Créditos", () => "Quem fez o Atlas", () => SetPanel(Panel.Credits));
        var volume = AddRow(mainRect, "volume", () => true,
            () => $"Música   <color={HoloStyle.DimHex}><</color>  {Mathf.RoundToInt(MusicDirector.UserVolume * 100f)}%  <color={HoloStyle.DimHex}>></color>",
            () => "A / D para ajustar", () => StepVolume(MusicDirector.UserVolume >= 0.999f ? -10 : 1));
        volume.adjust = StepVolume;
        AddRow(mainRect, "quit", () => true, () => "Sair", () => "Fecha o jogo", Quit);

        var footer = HoloStyle.Label(go.transform, "Unifor  •  Computação Gráfica e Realidade Virtual  •  2026.2", 16,
            TextAlignmentOptions.BottomLeft, new Vector2(120f, 30f), new Vector2(-120f, -1000f));
        footer.color = new Color(0.55f, 0.66f, 0.7f, 0.9f);
        hints = HoloStyle.Label(go.transform, "", 17, TextAlignmentOptions.BottomRight, new Vector2(120f, 30f), new Vector2(-60f, -1000f));
        hints.color = new Color(0.62f, 0.72f, 0.75f, 1f);

        BuildConfirm(go.transform);
        BuildCredits(go.transform);
        SetPanel(Panel.Main);
    }

    private string ContinueDetail()
    {
        if (selector == null) return "";
        if (selector.AllRegionsCompleted) return AtlasProgress.EndingSeen ? "O Atlas inteiro restaurado" : "Todas as regiões restauradas";
        return SaveSummary();
    }

    private Row AddRow(RectTransform parent, string id, Func<bool> visible, Func<string> label, Func<string> detail, Action confirm)
    {
        var row = new Row { id = id, visible = visible, label = label, detail = detail, confirm = confirm };
        row.rect = HoloStyle.Box(parent, "Row " + id, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -RowHeight), Vector2.zero, Color.clear);
        row.rect.pivot = new Vector2(0f, 1f);
        row.rect.sizeDelta = new Vector2(0f, RowHeight);
        row.rect.GetComponent<Image>().raycastTarget = true;
        row.fill = row.rect.GetComponent<Image>();
        row.bar = HoloStyle.Box(row.rect, "Bar", Vector2.zero, new Vector2(0f, 1f), Vector2.zero, new Vector2(4f, 0f), Color.clear).GetComponent<Image>();
        row.text = HoloStyle.Label(row.rect, "", 28, TextAlignmentOptions.TopLeft, new Vector2(26f, 4f), new Vector2(-12f, -8f));
        row.sub = HoloStyle.Label(row.rect, "", 15, TextAlignmentOptions.BottomLeft, new Vector2(27f, 7f), new Vector2(-12f, -4f));
        row.sub.color = new Color(0.62f, 0.78f, 0.82f, 1f);
        rows.Add(row);
        return row;
    }

    private void BuildConfirm(Transform root)
    {
        var box = HoloStyle.Box(root, "Confirm New Game", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(680f, -150f), new Vector2(1240f, 150f), Color.clear);
        confirmGroup = box.gameObject.AddComponent<CanvasGroup>();
        confirmGroup.blocksRaycasts = false;
        HoloStyle.Panel(box, HoloStyle.Accent, 1.5f, out var scan);
        scan.uvRect = new Rect(0f, 0f, 1f, 300f / 4f);
        confirmText = HoloStyle.Label(box, "", 26, TextAlignmentOptions.TopLeft, new Vector2(34f, 100f), new Vector2(-34f, -30f));
        var yes = new Row { id = "yes", confirm = StartNew };
        var no = new Row { id = "no", confirm = () => SetPanel(Panel.Main) };
        int i = 0;
        foreach (var (row, text) in new[] { (yes, "Apagar e começar"), (no, "Voltar") })
        {
            float x0 = 34f + i * 252f;
            row.rect = HoloStyle.Box(box, "Choice", Vector2.zero, Vector2.zero, new Vector2(x0, 28f), new Vector2(x0 + 236f, 78f), Color.clear);
            row.rect.GetComponent<Image>().raycastTarget = true;
            row.fill = row.rect.GetComponent<Image>();
            row.bar = HoloStyle.Box(row.rect, "Bar", Vector2.zero, new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 3f), Color.clear).GetComponent<Image>();
            row.text = HoloStyle.Label(row.rect, text, 22, TextAlignmentOptions.Center, Vector2.zero, Vector2.zero);
            confirmRows.Add(row);
            i++;
        }
    }

    private void BuildCredits(Transform root)
    {
        var box = HoloStyle.Box(root, "Credits", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(680f, -400f), new Vector2(1320f, 400f), Color.clear);
        creditsGroup = box.gameObject.AddComponent<CanvasGroup>();
        creditsGroup.blocksRaycasts = false;
        HoloStyle.Panel(box, HoloStyle.Accent, 1.5f, out var scan);
        scan.uvRect = new Rect(0f, 0f, 1f, 800f / 4f);
        creditsViewport = HoloStyle.Box(box, "Viewport", Vector2.zero, Vector2.one, new Vector2(30f, 30f), new Vector2(-30f, -30f), Color.clear);
        creditsViewport.gameObject.AddComponent<RectMask2D>();
        creditsScroll = new GameObject("Roll", typeof(RectTransform)).GetComponent<RectTransform>();
        creditsScroll.SetParent(creditsViewport, false);
        creditsScroll.anchorMin = new Vector2(0f, 1f);
        creditsScroll.anchorMax = new Vector2(1f, 1f);
        creditsScroll.pivot = new Vector2(0.5f, 1f);
        var label = HoloStyle.Label(creditsScroll, AtlasCredits.RichText(HoloStyle.AccentHex, HoloStyle.DimHex), 22, TextAlignmentOptions.Top, Vector2.zero, Vector2.zero);
        label.rectTransform.anchorMin = new Vector2(0f, 1f);
        label.rectTransform.anchorMax = new Vector2(1f, 1f);
        label.rectTransform.pivot = new Vector2(0.5f, 1f);
        label.ForceMeshUpdate();
        float height = label.preferredHeight + 20f;
        label.rectTransform.sizeDelta = new Vector2(0f, height);
        creditsScroll.sizeDelta = new Vector2(0f, height);
    }

    private static Texture2D HorizontalRamp()
    {
        var texture = new Texture2D(64, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int x = 0; x < 64; x++)
        {
            float t = x / 63f;
            texture.SetPixel(x, 0, new Color(1f, 1f, 1f, 1f - t * t));
        }
        texture.Apply();
        return texture;
    }
}
