using System.Collections;
using System.Collections.Generic;
using Atlas.Gemini;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Optional free text NPC conversation using the shared Gemini service.
/// </summary>
public class NPCGeminiClient : MonoBehaviour
{
    [Header("Personality")]
    [TextArea(4, 10)]
    [SerializeField] private string systemPrompt =
        "You play Bronn, the gate guard of Valdor in a role playing game.\n" +
        "Keep intruders out and allow entry only if they pay 10 gold coins or present the Iron Pass.\n" +
        "Speak as Bronn in first person, in Brazilian Portuguese.\n" +
        "Answer directly in at most 300 characters.\n" +
        "If the player wants to enter, demand the Iron Pass or 10 gold coins.\n" +
        "Dismiss nonsense or irrelevant topics with a gruff response.";

    [Tooltip("Number of completed player and NPC message pairs retained between requests.")]
    [Min(0)]
    [SerializeField] private int maxHistoryPairs = 2;

    [Header("Interface")]
    [SerializeField] private TMP_InputField playerInput;
    [SerializeField] private TextMeshProUGUI npcDialogueText;
    [SerializeField] private Button sendButton;

    private readonly List<GeminiMessage> conversationHistory = new List<GeminiMessage>();
    private bool isWaitingResponse;
    private bool initialized;

    private void Start()
    {
        if (sendButton != null) sendButton.onClick.AddListener(OnSendClicked);
        initialized = true;
        RefreshAvailability();
    }

    private void OnEnable()
    {
        GeminiSettings.Changed += OnSettingsChanged;
        if (initialized) RefreshAvailability();
    }

    private void OnDisable()
    {
        GeminiSettings.Changed -= OnSettingsChanged;
        StopAllCoroutines();
        if (isWaitingResponse) RemovePendingUserMessage();
        isWaitingResponse = false;
        SetInteractable(false);
    }

    private void OnDestroy()
    {
        if (sendButton != null) sendButton.onClick.RemoveListener(OnSendClicked);
    }

    private void RefreshAvailability()
    {
        bool configured = GeminiService.EnsureInstance().IsConfigured;
        SetLabel(configured
            ? "Bronn stands with his arms crossed, watching you."
            : "Configure a Gemini API key to speak with Bronn.");
        SetInteractable(configured);
    }

    private void OnSettingsChanged()
    {
        if (initialized && !isWaitingResponse) RefreshAvailability();
    }

    public void OnSendClicked()
    {
        if (!isActiveAndEnabled || isWaitingResponse || playerInput == null ||
            string.IsNullOrWhiteSpace(playerInput.text)) return;

        var service = GeminiService.EnsureInstance();
        if (!service.IsConfigured)
        {
            SetLabel("Configure a Gemini API key to speak with Bronn.");
            return;
        }

        string userText = playerInput.text.Trim();
        playerInput.text = string.Empty;
        TrimHistory();
        var history = conversationHistory.ToArray();
        conversationHistory.Add(new GeminiMessage("user", userText));
        StartCoroutine(SendDialogueRequest(service, userText, history));
    }

    private IEnumerator SendDialogueRequest(GeminiService service, string userText, GeminiMessage[] history)
    {
        isWaitingResponse = true;
        SetInteractable(false);
        SetLabel("Thinking...");

        string reply = null;
        yield return service.Chat(systemPrompt, userText, history, result => reply = result);

        if (!string.IsNullOrWhiteSpace(reply))
        {
            reply = reply.Trim();
            SetLabel(reply);
            conversationHistory.Add(new GeminiMessage("model", reply));
            TrimHistory();
        }
        else
        {
            RemovePendingUserMessage();
            SetLabel("The guard did not respond. Try again.");
        }

        isWaitingResponse = false;
        SetInteractable(service.IsConfigured);
    }

    private void RemovePendingUserMessage()
    {
        if (conversationHistory.Count > 0 && conversationHistory[conversationHistory.Count - 1].role == "user")
            conversationHistory.RemoveAt(conversationHistory.Count - 1);
    }

    private void TrimHistory()
    {
        int retainedMessages = Mathf.Max(0, maxHistoryPairs) * 2;
        if (conversationHistory.Count > retainedMessages)
            conversationHistory.RemoveRange(0, conversationHistory.Count - retainedMessages);
    }

    private void SetLabel(string text)
    {
        if (npcDialogueText != null) npcDialogueText.text = text;
    }

    private void SetInteractable(bool value)
    {
        if (sendButton != null) sendButton.interactable = value;
        if (playerInput != null) playerInput.interactable = value;
    }
}
