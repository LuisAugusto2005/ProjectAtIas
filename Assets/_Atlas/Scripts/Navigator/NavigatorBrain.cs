using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Recebe eventos de pontos de interesse, pede o texto ao Ollama e manda o balão falar
/// </summary>
public class NavigatorBrain : MonoBehaviour
{
    public static NavigatorBrain Instance { get; private set; }

    [SerializeField] private SpeechBubble bubble;
    [SerializeField] private int maxChars = 220;
    [SerializeField] private float maxWaitForOllama = 8f;
    [Tooltip("Se ligado, a fala de cada POI é gerada uma vez e reaproveitada nas próximas visitas.")]
    [SerializeField] private bool cacheResponses = true;

    [TextArea(5, 12)]
    [SerializeField] private string systemPrompt =
        "Você é Kaori, uma espírito navegadora que acompanha o jogador pelo Japão.\n" +
        "Fale em português do Brasil, em primeira pessoa, com tom simpático e curioso.\n" +
        "Regras:\n" +
        "- Use SOMENTE os fatos fornecidos. Nunca invente datas, nomes ou números.\n" +
        "- No máximo 2 frases curtas (até 200 caracteres).\n" +
        "- Sem emojis, sem aspas, sem listas.";

    private readonly Queue<PointOfInterestData> queue = new Queue<PointOfInterestData>();
    private readonly HashSet<string> visited = new HashSet<string>();
    private readonly Dictionary<string, string> cache = new Dictionary<string, string>();
    private bool busy;

    private void Awake() => Instance = this;

    public void OnPointOfInterestEntered(PointOfInterestData poi)
    {
        if (poi.onlyOnce && visited.Contains(poi.id)) return;
        visited.Add(poi.id);

        queue.Clear(); // o lugar mais recente vence, tenta evitar fila de falas atrasadas
        queue.Enqueue(poi);
        if (!busy) StartCoroutine(Process());
    }

    private IEnumerator Process()
    {
        busy = true;
        while (queue.Count > 0)
        {
            PointOfInterestData poi = queue.Dequeue();
            string text = null;

            if (!(cacheResponses && cache.TryGetValue(poi.id, out text)))
            {
                bubble.ShowThinking();
                yield return WaitForOllama();

                if (OllamaService.Instance != null && OllamaService.Instance.IsReady)
                    yield return OllamaService.Instance.Chat(systemPrompt, BuildUserPrompt(poi), r => text = Sanitize(r));

                if (string.IsNullOrEmpty(text)) text = poi.fallbackText;
                else if (cacheResponses) cache[poi.id] = text;
            }

            if (string.IsNullOrEmpty(text)) bubble.Hide();
            else yield return bubble.Say(text);
        }
        busy = false;
    }

    private IEnumerator WaitForOllama()
    {
        var svc = OllamaService.Instance;
        float t = 0f;
        while (svc != null && !svc.IsReady && !svc.HasFailed && t < maxWaitForOllama)
        {
            t += Time.deltaTime;
            yield return null;
        }
    }

    private static string BuildUserPrompt(PointOfInterestData poi) =>
        $"Local: {poi.displayName}\nFatos:\n{poi.facts}\n\nComente sobre este local para o jogador.";

    private string Sanitize(string raw)
    {
        if (string.IsNullOrEmpty(raw)) return null;
        string s = raw.Trim().Trim('"', '“', '”');
        if (s.Length <= maxChars) return s;

        string cut = s.Substring(0, maxChars);
        int end = Mathf.Max(cut.LastIndexOf('.'), Mathf.Max(cut.LastIndexOf('!'), cut.LastIndexOf('?')));
        return end > maxChars / 2 ? cut.Substring(0, end + 1) : cut.TrimEnd() + "…";
    }
}
