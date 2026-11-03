using System.Collections;
using System.Collections.Generic;
using Atlas.Gemini;
using UnityEngine;

/// <summary>
/// Generates short point of interest narration and displays it in a world space bubble.
/// </summary>
public class NavigatorBrain : MonoBehaviour
{
    public static NavigatorBrain Instance { get; private set; }

    [SerializeField] private SpeechBubble bubble;
    [SerializeField] private int maxChars = 220;
    [Tooltip("Generate each point of interest response once and reuse it on later visits.")]
    [SerializeField] private bool cacheResponses = true;

    public const string NarrationRules =
        "Use only the supplied facts. Never invent dates, names, or numbers.\n" +
        "Write at most two short sentences and at most 200 characters.\n" +
        "Do not use emojis, quotation marks, or lists.";

    public const string DefaultSystemPrompt =
        "You are Navin, an upbeat and curious navigator spirit accompanying the player through Japan.\n" +
        "Speak in Brazilian Portuguese, in first person, with a friendly tone.\n" + NarrationRules;

    [TextArea(5, 12)]
    [SerializeField] private string systemPrompt = DefaultSystemPrompt;

    private readonly Queue<PointOfInterestData> queue = new Queue<PointOfInterestData>();
    private readonly HashSet<string> visited = new HashSet<string>();
    private readonly Dictionary<string, string> cache = new Dictionary<string, string>();
    private bool busy;

    private void Awake()
    {
        Instance = this;
        GeminiService.EnsureInstance();
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        queue.Clear();
        busy = false;
        if (bubble != null && bubble.isActiveAndEnabled) bubble.Hide();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void OnPointOfInterestEntered(PointOfInterestData poi)
    {
        if (poi == null || bubble == null || !isActiveAndEnabled) return;
        if (poi.onlyOnce && visited.Contains(poi.id)) return;
        visited.Add(poi.id);

        queue.Clear(); // Keep only the most recently entered location while narration is busy.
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
                var service = GeminiService.EnsureInstance();
                if (service.IsConfigured)
                    yield return service.Chat(SystemPrompt, BuildUserPrompt(poi), r => text = Sanitize(r));

                if (string.IsNullOrEmpty(text)) text = poi.fallbackText;
                else if (cacheResponses) cache[poi.id] = text;
            }

            if (string.IsNullOrEmpty(text)) bubble.Hide();
            else yield return bubble.Say(text);
        }
        busy = false;
    }

    // The level persona wins over the serialized prompt, so each level has its own Navigator.
    private string SystemPrompt
    {
        get
        {
            var level = Atlas.Core.LevelSession.Current != null ? Atlas.Core.LevelSession.Current.Definition : null;
            return level != null && !string.IsNullOrWhiteSpace(level.navigatorPersonaPrompt)
                ? level.navigatorPersonaPrompt.Trim() + "\n" + NarrationRules
                : systemPrompt;
        }
    }

    private static string BuildUserPrompt(PointOfInterestData poi) =>
        $"Location: {poi.displayName}\nFacts:\n{poi.facts}\n\nTell the player about this location in Brazilian Portuguese.";

    private string Sanitize(string raw)
    {
        if (string.IsNullOrEmpty(raw)) return null;
        string s = raw.Trim().Trim('"', '“', '”');
        int limit = Mathf.Max(1, maxChars);
        if (s.Length <= limit) return s;

        string cut = s.Substring(0, limit);
        int end = Mathf.Max(cut.LastIndexOf('.'), Mathf.Max(cut.LastIndexOf('!'), cut.LastIndexOf('?')));
        return end > limit / 2 ? cut.Substring(0, end + 1) : cut.Substring(0, limit - 1).TrimEnd() + "…";
    }
}
