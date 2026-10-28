using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

/// <summary>
/// Balão world space: sempre de frente para a camera, com fade e efeito máquina de escrever
/// </summary>
public class SpeechBubble : MonoBehaviour
{
    [SerializeField] private RectTransform panel; // fundo do balão (escala no fade)
    [SerializeField] private CanvasGroup group;
    [SerializeField] private TextMeshProUGUI label;
    [SerializeField] private float charsPerSecond = 35f;
    [SerializeField] private float secondsPerChar = 0.045f;
    [SerializeField] private Vector2 holdRange = new Vector2(2.5f, 8f);
    [SerializeField] private float fadeSpeed = 6f;
    [SerializeField] private float dotInterval = 0.35f;

    [Header("Posicionamento")]
    [Tooltip("Objeto que o balão acompanha (o Visual do Navi).")]
    [SerializeField] private Transform followTarget;
    [Tooltip("X = direita da tela, Y = acima na tela, Z = para frente, mede do Visual até a BASE do balão")]
    [SerializeField] private Vector3 cameraSpaceOffset = new Vector3(0.1f, 0.3f, 0f);
    [SerializeField] private float followSmoothTime = 0.08f;

    [Header("Legibilidade")]
    [Tooltip("Mantém o balão sempre do mesmo tamanho na tela, não importa a distância da câmera.")]
    [SerializeField] private bool constantScreenSize = true;
    [Tooltip("Altura da fonte na tela, em pixels de uma tela 1080p (acompanha a resolução). Com Auto Size, vale para o tamanho máximo.")]
    [SerializeField] private float fontPixelsAt1080p = 32f;
    [Tooltip("Desenha o balão por cima de paredes e objetos em vez de ser escondido por eles.")]
    [SerializeField] private bool alwaysOnTop = true;
    [Tooltip("Contorno escuro no texto, para dar contraste em cima de qualquer fundo. 0 = sem contorno.")]
    [SerializeField, Range(0f, 0.5f)] private float outlineWidth = 0.2f;
    [SerializeField] private Color outlineColor = new Color(0.04f, 0.07f, 0.1f, 1f);

    private static readonly int ZTestModeId = Shader.PropertyToID("unity_GUIZTestMode");

    private Vector3 followVelocity;
    private Vector3 panelBaseScale;   // escala "cheia" do painel, definida na cena
    private float labelToRootScale;   // quanto 1 unidade do texto vale em unidades do Canvas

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

    private void Start() => SetupReadability(); // no Start para o TMP já ter se inicializado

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
    /// Escala o Canvas pela distância até a câmera, para a fonte ocupar sempre fontPixelsAt1080p na tela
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

        // Canvas world space respeita a profundidade por padrão, então paredes cobrem o balão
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
        label.text = "..."; // sempre 3 pontos no layout, . .. ...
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
        label.maxVisibleCharacters = 0;
        yield return FadeTo(1f);

        float shown = 0f;
        while (shown < text.Length)
        {
            shown += Time.deltaTime * charsPerSecond;
            label.maxVisibleCharacters = Mathf.FloorToInt(shown);
            yield return null;
        }
        label.maxVisibleCharacters = text.Length;

        yield return new WaitForSeconds(Mathf.Clamp(text.Length * secondsPerChar, holdRange.x, holdRange.y));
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
        panel.localScale = panelBaseScale * Mathf.Lerp(0.1f, 1f, v); // antes era 0.02→0.2 fixo, ignorando a escala da cena
    }
}
