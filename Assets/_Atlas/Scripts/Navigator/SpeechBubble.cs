using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

/// <summary>
/// A world space bubble that faces the camera and fades with a typewriter reveal.
/// </summary>
public class SpeechBubble : MonoBehaviour
{
    [SerializeField] private RectTransform panel; // Scale the bubble background while fading.
    [SerializeField] private CanvasGroup group;
    [SerializeField] private TextMeshProUGUI label;
    [SerializeField] private float charsPerSecond = 35f;
    [SerializeField] private float secondsPerChar = 0.045f;
    [SerializeField] private Vector2 holdRange = new Vector2(2.5f, 8f);
    [SerializeField] private float fadeSpeed = 6f;
    [SerializeField] private float dotInterval = 0.35f;

    [Header("Positioning")]
    [Tooltip("The navigator visual followed by this bubble.")]
    [SerializeField] private Transform followTarget;
    [Tooltip("Offset from the visual to the bubble base, using camera right, up, and forward.")]
    [SerializeField] private Vector3 cameraSpaceOffset = new Vector3(0.1f, 0.3f, 0f);
    [SerializeField] private float followSmoothTime = 0.08f;

    [Header("Readability")]
    [Tooltip("Keep the bubble the same size on screen regardless of camera distance.")]
    [SerializeField] private bool constantScreenSize = true;
    [Tooltip("On screen font height in 1080p pixels, scaled with resolution. With Auto Size, applies to the maximum size.")]
    [SerializeField] private float fontPixelsAt1080p = 32f;
    [Tooltip("Draw the bubble on top of walls and objects instead of being hidden by them.")]
    [SerializeField] private bool alwaysOnTop = true;
    [Tooltip("Dark text outline for contrast on any background. 0 disables it.")]
    [SerializeField, Range(0f, 0.5f)] private float outlineWidth = 0.2f;
    [SerializeField] private Color outlineColor = new Color(0.04f, 0.07f, 0.1f, 1f);

    private static readonly int ZTestModeId = Shader.PropertyToID("unity_GUIZTestMode");

    private Vector3 followVelocity;
    private Vector3 panelBaseScale;   // Full panel scale as set in the scene.
    private float labelToRootScale;   // Label units per canvas root unit.

    private Coroutine thinkingRoutine;

    private Camera cam;
    private float visibility;
    private Coroutine fadeRoutine;

    private void Awake()
    {
        cam = Camera.main;
        panelBaseScale = panel.localScale;
        labelToRootScale = label.transform.lossyScale.y / transform.lossyScale.y;
        Apply(0f);
    }

    private void Start() => SetupReadability(); // In Start so TMP has initialized.

    private void LateUpdate()
    {
        if (cam == null) cam = Camera.main;
        if (cam == null) return;

        transform.rotation = cam.transform.rotation;

        if (followTarget != null)
        {
            Vector3 desired = followTarget.position + cam.transform.rotation * cameraSpaceOffset;
            transform.position = Vector3.SmoothDamp(transform.position, desired, ref followVelocity, followSmoothTime);
        }

        if (constantScreenSize) KeepScreenSize();
    }

    /// <summary>
    /// Scales the canvas by camera distance so the font always covers fontPixelsAt1080p on screen.
    /// </summary>
    private void KeepScreenSize()
    {
        float depth = Mathf.Max(Vector3.Dot(transform.position - cam.transform.position, cam.transform.forward), cam.nearClipPlane);
        float worldScreenHeight = cam.orthographic
            ? cam.orthographicSize * 2f
            : 2f * depth * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);

        float designFontSize = label.enableAutoSizing ? label.fontSizeMax : label.fontSize;
        float worldFontHeight = fontPixelsAt1080p / 1080f * worldScreenHeight;
        float worldScale = worldFontHeight / (designFontSize * labelToRootScale);

        float parentScale = transform.parent != null ? transform.parent.lossyScale.y : 1f;
        transform.localScale = Vector3.one * (worldScale / parentScale);
    }

    private void SetupReadability()
    {
        if (outlineWidth > 0f)
        {
            label.outlineWidth = outlineWidth;
            label.outlineColor = outlineColor;
        }

        if (!alwaysOnTop) return;

        // World space canvases are depth tested by default, so walls would hide the bubble.
        label.fontMaterial.SetInt(ZTestModeId, (int)CompareFunction.Always);
        foreach (Graphic g in GetComponentsInChildren<Graphic>(true))
        {
            if (g is TMP_Text) continue;
            var mat = new Material(g.material);
            mat.SetInt(ZTestModeId, (int)CompareFunction.Always);
            g.material = mat;
        }
    }

    public void ShowThinking()
    {
        StopThinking();
        label.text = "..."; // Reserve space for all three dots throughout the thinking animation.
        label.maxVisibleCharacters = 1;
        thinkingRoutine = StartCoroutine(ThinkingRoutine());
        FadeTo(1f);
    }

    private IEnumerator ThinkingRoutine()
    {
        int dots = 1;
        while (true)
        {
            label.maxVisibleCharacters = dots;
            dots = dots % 3 + 1;
            yield return new WaitForSeconds(dotInterval);
        }
    }

    private void StopThinking()
    {
        if (thinkingRoutine == null) return;
        StopCoroutine(thinkingRoutine);
        thinkingRoutine = null;
    }

    public IEnumerator Say(string text)
    {
        StopThinking();
        label.text = text;
        label.ForceMeshUpdate();
        int characterCount = label.textInfo.characterCount;
        label.maxVisibleCharacters = 0;
        yield return FadeTo(1f);

        float shown = 0f;
        while (shown < characterCount)
        {
            shown += Time.deltaTime * Mathf.Max(1f, charsPerSecond);
            label.maxVisibleCharacters = Mathf.FloorToInt(shown);
            yield return null;
        }
        label.maxVisibleCharacters = characterCount;

        yield return new WaitForSeconds(Mathf.Clamp(characterCount * secondsPerChar, holdRange.x, holdRange.y));
        yield return FadeTo(0f);
    }

    public void Hide()
    {
        StopThinking();
        FadeTo(0f);
    }

    private Coroutine FadeTo(float target)
    {
        if (fadeRoutine != null) StopCoroutine(fadeRoutine);
        fadeRoutine = StartCoroutine(FadeRoutine(target));
        return fadeRoutine;
    }

    private IEnumerator FadeRoutine(float target)
    {
        while (!Mathf.Approximately(visibility, target))
        {
            visibility = Mathf.MoveTowards(visibility, target, Time.deltaTime * fadeSpeed);
            Apply(visibility);
            yield return null;
        }
    }

    private void Apply(float v)
    {
        group.alpha = v;
        panel.localScale = panelBaseScale * Mathf.Lerp(0.1f, 1f, v);
    }
}
