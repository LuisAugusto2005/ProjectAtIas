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

    /// <summary>Same Navin persona as the pause menu chat, plus the rules for a short spoken line.</summary>
    public const string SystemPrompt = Atlas.Core.NavigatorPersona.Prompt + "\n" + NarrationRules;

    private readonly Queue<PointOfInterestData> queue = new Queue<PointOfInterestData>();
    // Fixed lines (QuestNodeDefinition.navigatorLine) go first and are never dropped by a newer POI.
    private readonly Queue<string> lines = new Queue<string>();
    private Atlas.Core.LevelSession session;
    private readonly HashSet<string> visited = new HashSet<string>();
    private readonly Dictionary<string, string> cache = new Dictionary<string, string>();
    private bool busy;
    private PlayerController player;

    private bool PlayerBusy
    {
        get
        {
            if (player == null) player = FindFirstObjectByType<PlayerController>();
            return player != null && (player.IsDialogueActive || player.ScriptedControl);
        }
    }

    /// <summary>
    /// Navin gives way to the people of the level: when the porter stops the player at the gate, two
    /// bubbles at once would be two voices over each other, and his is the one that can wait. The wait
    /// is one-way on purpose — <c>WorldSpeech</c> never waits for Navin, so neither can block the other.
    /// </summary>
    private static bool WorldTalking => WorldSpeech.Instance != null && WorldSpeech.Instance.IsSpeaking;

    private void Awake()
    {
        Instance = this;
        GeminiService.EnsureInstance();
    }

    /// <summary>
    /// Talking to someone cuts Navin off at once. He already waits before starting a line, but a line
    /// already in the air used to run on over the dialogue box — two voices, one of them nobody asked
    /// for. Hiding the bubble is enough to stop it: the running Say gives up as soon as the bubble is
    /// on its way out, and the queue picks up again when the player is free.
    /// </summary>
    private void Update()
    {
        if (PlayerBusy && bubble != null && bubble.IsShowing) bubble.Hide();
    }

    /// <summary>
    /// Says the fixed line of every node already reached (the intro on <c>start</c>), then of each node as it
    /// is reached. Start, not Awake: LevelSession reaches <c>start</c> in its own Awake.
    /// </summary>
    private void Start()
    {
        session = Atlas.Core.LevelSession.Current;
        if (session == null || session.Definition == null) return;
        foreach (var node in session.Definition.nodes)
            if (session.State.HasReached(node.id)) SayFixed(node.NavigatorBubbles());
        session.State.NodeReached += OnNodeReached;
    }

    private void OnNodeReached(string id) => SayFixed(session.Definition.FindNode(id)?.NavigatorBubbles());

    /// <summary>Queues fixed text (no Gemini) for the bubble, one bubble per entry, ahead of any POI narration.</summary>
    public void SayFixed(string[] bubbles)
    {
        if (bubbles == null || bubbles.Length == 0 || bubble == null || !isActiveAndEnabled) return;
        foreach (var text in bubbles)
            if (!string.IsNullOrWhiteSpace(text)) lines.Enqueue(text);
        if (!busy) StartCoroutine(Process());
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        queue.Clear();
        lines.Clear();
        busy = false;
        if (bubble != null && bubble.isActiveAndEnabled) bubble.Hide();
    }

    private void OnDestroy()
    {
        if (session?.State != null) session.State.NodeReached -= OnNodeReached;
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
        while (queue.Count > 0 || lines.Count > 0)
        {
            if (lines.Count > 0)
            {
                // Fixed lines wait while a dialogue or minigame owns the player (ScriptedControl covers both).
                yield return new WaitUntil(() => !PlayerBusy && !WorldTalking);
                yield return bubble.Say(lines.Dequeue());
                continue;
            }
            // POI narration used to wait only on WorldTalking, and so could start over an open dialogue
            // box. Now that a box cuts Navin off, starting there would not be rude, it would simply
            // lose the line: wait for the player to be free, the same as a fixed line does.
            yield return new WaitUntil(() => !WorldTalking && !PlayerBusy);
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
            else yield return bubble.Say(text, poi.displayName); // The location name is highlighted, Zelda style.
        }
        busy = false;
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
