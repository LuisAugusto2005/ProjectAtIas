using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using TMPro;
using UnityEngine.UI;
using Debug = UnityEngine.Debug;

public class NPCOllamaClient : MonoBehaviour
{
    [Header("Configurações do Servidor")]
    [SerializeField] private bool autoStartServer = true;
    // [WINDOWS] Porta
    [SerializeField] private string baseUrl = "http://localhost:11434";
    [SerializeField] private string modelName = "llama3.2:1b";
    [Tooltip("Opcional. Caminho do executável do Ollama. Se relativo, é resolvido a partir de StreamingAssets.")]
    [SerializeField] private string customExecutablePath = "";
    // [WINDOWS] Lentidão
    [SerializeField] private float serverStartTimeout = 20f;
    [Tooltip("Tempo que o modelo fica carregado na memória após a última requisição (ex: \"30m\", \"-1\" = sempre).")]
    [SerializeField] private string keepAlive = "30m";

    [Header("Personalidade e Parâmetros")]
    [TextArea(4, 10)]
    [SerializeField] private string systemPrompt =
        "Você interpreta Bronn, o guarda dos portões de Valdor em um RPG.\n" +
        "Seu objetivo é barrar intrusos e só liberar a passagem se pagarem 10 moedas de ouro ou apresentarem o Passe de Ferro.\n\n" +
        "Regras:\n" +
        "- Fale como Bronn em primeira pessoa.\n" +
        "- Responda de forma direta com no maximo 300 characteres.\n" +
        "- Se o jogador quiser entrar, exija o Passe de Ferro ou 10 moedas de ouro.\n" +
        "- Se o jogador falar bobagens ou coisas fora de contexto, dispense-o com grosseria.";

    [Header("Ajustes de Performance")]
    [SerializeField] private int maxTokens = 80;
    [SerializeField] private int contextSize = 512;
    [SerializeField] private float temperature = 0.5f;
    [Tooltip("Quantidade de pares (jogador + NPC) mantidos no histórico, além do system prompt.")]
    [SerializeField] private int maxHistoryPairs = 2;

    [Header("Interface (UI)")]
    [SerializeField] private TMP_InputField playerInput;
    [SerializeField] private TextMeshProUGUI npcDialogueText;
    [SerializeField] private Button sendButton;

    private const float HealthCheckInterval = 0.5f;

    private readonly List<ChatMessage> conversationHistory = new List<ChatMessage>();
    private bool isReady;
    private bool isWaitingResponse;
    private Process ollamaProcess;

    private string ChatUrl => baseUrl + "/api/chat";
    private string GenerateUrl => baseUrl + "/api/generate";

    [Serializable]
    public class ChatMessage
    {
        public string role;
        public string content;
    }

    [Serializable]
    public class ModelOptions
    {
        public int num_predict;
        public int num_ctx;
        public float temperature;
    }

    [Serializable]
    private class ChatPayload
    {
        public string model;
        public ChatMessage[] messages;
        public bool stream;
        public string keep_alive;
        public ModelOptions options;
    }

    [Serializable]
    private class PreloadPayload
    {
        public string model;
        public string keep_alive;
    }

    [Serializable]
    private class ChatResponse
    {
        public ChatMessage message;
    }

    private void Start()
    {
        if (sendButton != null)
            sendButton.onClick.AddListener(OnSendClicked);

        conversationHistory.Add(new ChatMessage { role = "system", content = systemPrompt });
        SetInteractable(false);

        StartCoroutine(InitializeRoutine());
    }

    private IEnumerator InitializeRoutine()
    {
        npcDialogueText.text = "A verificar servidor Ollama...";

        bool serverUp = false;
        yield return CheckServerHealth(ok => serverUp = ok);

        if (!serverUp && autoStartServer && StartOllamaProcess())
        {
            npcDialogueText.text = "A iniciar servidor Ollama...";

            float deadline = Time.realtimeSinceStartup + serverStartTimeout;
            while (!serverUp && Time.realtimeSinceStartup < deadline)
            {
                if (ollamaProcess.HasExited)
                {
                    Debug.LogError($"[Ollama] Processo encerrou prematuramente (código {ollamaProcess.ExitCode}).");
                    break;
                }

                yield return new WaitForSecondsRealtime(HealthCheckInterval);
                yield return CheckServerHealth(ok => serverUp = ok);
            }
        }

        if (!serverUp)
        {
            npcDialogueText.text = "Falha ao ligar ao Ollama. Verifique se está instalado.";
            yield break;
        }

        // Pré-carregamento
        npcDialogueText.text = "A carregar modelo...";
        string preloadError = null;
        yield return PreloadModel(err => preloadError = err);

        if (preloadError != null)
        {
            npcDialogueText.text = preloadError;
            yield break;
        }

        isReady = true;
        npcDialogueText.text = "Bronn está de braços cruzados observando você.";
        SetInteractable(true);
    }

    private IEnumerator CheckServerHealth(Action<bool> onResult)
    {
        using (UnityWebRequest req = UnityWebRequest.Get(baseUrl))
        {
            req.timeout = 2;
            yield return req.SendWebRequest();
            onResult(req.result == UnityWebRequest.Result.Success);
        }
    }

    private IEnumerator PreloadModel(Action<string> onError)
    {
        string json = JsonUtility.ToJson(new PreloadPayload { model = modelName, keep_alive = keepAlive });

        using (UnityWebRequest req = CreateJsonPost(GenerateUrl, json))
        {
            yield return req.SendWebRequest();

            if (req.responseCode == 404)
            {
                Debug.LogError($"[Ollama] Modelo '{modelName}' não encontrado. Execute: ollama pull {modelName}");
                onError($"Modelo '{modelName}' não instalado.");
            }
            else if (req.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError("[Ollama] Falha ao carregar modelo: " + req.error);
                onError("Falha ao carregar o modelo.");
            }
        }
    }

    private bool StartOllamaProcess()
    {
        string executable = ResolveExecutablePath();

        try
        {
            // [WINDOWS] Ambiente
            ollamaProcess = Process.Start(new ProcessStartInfo
            {
                FileName = executable,
                Arguments = "serve",
                UseShellExecute = false,
                CreateNoWindow = true
            });
            // [WINDOWS] Órfão
            Debug.Log($"[Ollama] Servidor iniciado pelo jogo ({executable}, PID {ollamaProcess.Id}).");
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogError($"[Ollama] Erro ao iniciar '{executable}': {ex.Message}");
            ollamaProcess = null;
            return false;
        }
    }

    private string ResolveExecutablePath()
    {
        if (!string.IsNullOrEmpty(customExecutablePath))
        {
            return Path.IsPathRooted(customExecutablePath)
                ? customExecutablePath
                : Path.Combine(Application.streamingAssetsPath, customExecutablePath);
        }

        string[] candidates;
        switch (Application.platform)
        {
            case RuntimePlatform.WindowsPlayer:
            case RuntimePlatform.WindowsEditor:
                // [WINDOWS] Embutir
                string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                candidates = new[] { Path.Combine(localAppData, "Programs", "Ollama", "ollama.exe") };
                break;
            case RuntimePlatform.OSXPlayer:
            case RuntimePlatform.OSXEditor:
                candidates = new[] { "/usr/local/bin/ollama", "/opt/homebrew/bin/ollama", "/Applications/Ollama.app/Contents/Resources/ollama" };
                break;
            default:
                candidates = new[] { "/usr/local/bin/ollama", "/usr/bin/ollama" };
                break;
        }

        foreach (string path in candidates)
        {
            if (File.Exists(path))
                return path;
        }

        return "ollama"; // PATH
    }

    public void OnSendClicked()
    {
        if (!isReady || isWaitingResponse || string.IsNullOrWhiteSpace(playerInput.text))
            return;

        string userText = playerInput.text.Trim();
        playerInput.text = "";

        conversationHistory.Add(new ChatMessage { role = "user", content = userText });
        StartCoroutine(SendDialogueRequest());
    }

    private IEnumerator SendDialogueRequest()
    {
        isWaitingResponse = true;
        SetInteractable(false);
        npcDialogueText.text = "Pensando...";

        string json = JsonUtility.ToJson(new ChatPayload
        {
            model = modelName,
            stream = false,
            keep_alive = keepAlive,
            messages = conversationHistory.ToArray(),
            options = new ModelOptions
            {
                num_predict = maxTokens,
                num_ctx = contextSize,
                temperature = temperature
            }
        });

        using (UnityWebRequest request = CreateJsonPost(ChatUrl, json))
        {
            yield return request.SendWebRequest();

            ChatResponse response = request.result == UnityWebRequest.Result.Success
                ? JsonUtility.FromJson<ChatResponse>(request.downloadHandler.text)
                : null;

            if (response?.message != null)
            {
                string npcReply = response.message.content.Trim();
                npcDialogueText.text = npcReply;
                conversationHistory.Add(new ChatMessage { role = "assistant", content = npcReply });
                TrimHistory();
            }
            else
            {
                Debug.LogError("[Ollama] Erro no chat: " + (request.error ?? request.downloadHandler.text));
                npcDialogueText.text = "... (O guarda ignorou você)";
                // Alinhamento
                conversationHistory.RemoveAt(conversationHistory.Count - 1);
            }
        }

        isWaitingResponse = false;
        SetInteractable(true);
    }

    private void TrimHistory()
    {
        int maxCount = 1 + maxHistoryPairs * 2;
        if (conversationHistory.Count > maxCount)
            conversationHistory.RemoveRange(1, conversationHistory.Count - maxCount);
    }

    private static UnityWebRequest CreateJsonPost(string url, string json)
    {
        var request = new UnityWebRequest(url, "POST")
        {
            uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json)),
            downloadHandler = new DownloadHandlerBuffer()
        };
        request.SetRequestHeader("Content-Type", "application/json");
        return request;
    }

    private void SetInteractable(bool value)
    {
        if (sendButton != null) sendButton.interactable = value;
        if (playerInput != null) playerInput.interactable = value;
    }

    private void OnApplicationQuit()
    {
        StopOllamaProcess();
    }

    // Encerramento
    private void StopOllamaProcess()
    {
        if (ollamaProcess == null)
            return;

        try
        {
            if (!ollamaProcess.HasExited)
            {
                bool isWindows = Application.platform == RuntimePlatform.WindowsPlayer ||
                                 Application.platform == RuntimePlatform.WindowsEditor;

                // [WINDOWS] Árvore
                var stopInfo = new ProcessStartInfo
                {
                    FileName = isWindows ? "taskkill" : "kill",
                    Arguments = isWindows ? $"/PID {ollamaProcess.Id} /T /F" : $"-TERM {ollamaProcess.Id}",
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                using (Process.Start(stopInfo)) { }

                if (!ollamaProcess.WaitForExit(3000))
                    ollamaProcess.Kill();
            }

            Debug.Log("[Ollama] Servidor encerrado.");
        }
        catch (Exception ex)
        {
            Debug.LogError("[Ollama] Falha ao encerrar servidor: " + ex.Message);
        }
        finally
        {
            ollamaProcess.Dispose();
            ollamaProcess = null;
        }
    }
}