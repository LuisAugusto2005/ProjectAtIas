using System.Collections;
using TMPro;
using UnityEngine;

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

    private Vector3 followVelocity;

    private Coroutine thinkingRoutine;

    private Camera cam;
    private float visibility;
    private Coroutine fadeRoutine;

    private void Awake()
    {
        cam = Camera.main;
        Apply(0f);
    }

    private void LateUpdate()
    {
        if (cam == null) return;

        transform.rotation = cam.transform.rotation;

        if (followTarget != null)
        {
            Vector3 desired = followTarget.position + cam.transform.rotation * cameraSpaceOffset;
            transform.position = Vector3.SmoothDamp(transform.position, desired, ref followVelocity, followSmoothTime);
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
        panel.localScale = Vector3.one * Mathf.Lerp(0.02f, 0.2f, v);
    }
}