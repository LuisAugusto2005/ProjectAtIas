using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using Debug = UnityEngine.Debug;

/// <summary>
/// Sobe/encerra o servidor Ollama e expõe Chat() (versão meio que refatorada do NPCOllamaClient)
/// </summary>
public class OllamaService : MonoBehaviour
{
    public static OllamaService Instance { get; private set; }
    public bool IsReady { get; private set; }
    public bool HasFailed { get; private set; }

    [Header("Servidor")]
    [SerializeField] private bool autoStartServer = true;
    [SerializeField] private string baseUrl = "http://localhost:11434";
    [SerializeField] private string modelName = "llama3.2:1b";
    [SerializeField] private string customExecutablePath = "";
    [SerializeField] private float serverStartTimeout = 20f;
    [SerializeField] private string keepAlive = "30m";

    [Header("Geração")]
    [SerializeField] private int maxTokens = 80;
    [SerializeField] private int contextSize = 1024; // prompts com fatos são maiores que 512
    [SerializeField] private float temperature = 0.6f;
    [SerializeField] private int requestTimeout = 30;

    private Process ollamaProcess;

    [Serializable] private class ChatMessage { public string role; public string content; }
    [Serializable] private class ModelOptions { public int num_predict; public int num_ctx; public float temperature; }
    [Serializable] private class ChatPayload { public string model; public ChatMessage[] messages; public bool stream; public string keep_alive; public ModelOptions options; }
    [Serializable] private class PreloadPayload { public string model; public string keep_alive; }
    [Serializable] private class ChatResponse { public ChatMessage message; }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        transform.SetParent(null); // DontDestroyOnLoad exige objeto raiz (o navegador atravessa as fases)
        DontDestroyOnLoad(gameObject);
    }

    private void Start() => StartCoroutine(Initialize());

    private IEnumerator Initialize()
    {
        bool up = false;
        yield return CheckHealth(ok => up = ok);

        if (!up && autoStartServer && StartProcess())
        {
            float deadline = Time.realtimeSinceStartup + serverStartTimeout;
            while (!up && Time.realtimeSinceStartup < deadline)
            {
                if (ollamaProcess.HasExited) break;
                yield return new WaitForSecondsRealtime(0.5f);
                yield return CheckHealth(ok => up = ok);
            }
        }

        if (!up) { HasFailed = true; Debug.LogWarning("[Ollama] Servidor indisponível. O navegador usará os textos de fallback."); yield break; }

        string err = null;
        yield return Preload(e => err = e);
        if (err != null) { HasFailed = true; yield break; }

        IsReady = true;
        Debug.Log("[Ollama] Pronto.");
    }

    /// <summary>
    /// onDone com a resposta, ou null em caso de erro
    /// </summary>
    public IEnumerator Chat(string system, string user, Action<string> onDone)
    {
        var payload = new ChatPayload
        {
            model = modelName,
            stream = false,
            keep_alive = keepAlive,
            messages = new[]
            {
                new ChatMessage { role = "system", content = system },
                new ChatMessage { role = "user",   content = user }
            },
            options = new ModelOptions { num_predict = maxTokens, num_ctx = contextSize, temperature = temperature }
        };

        using (UnityWebRequest req = CreateJsonPost(baseUrl + "/api/chat", JsonUtility.ToJson(payload)))
        {
            req.timeout = requestTimeout;
            yield return req.SendWebRequest();

            string reply = null;
            if (req.result == UnityWebRequest.Result.Success)
                reply = JsonUtility.FromJson<ChatResponse>(req.downloadHandler.text)?.message?.content?.Trim();
            else
                Debug.LogWarning("[Ollama] Erro no chat: " + req.error);

            onDone(string.IsNullOrEmpty(reply) ? null : reply);
        }
    }

    private IEnumerator CheckHealth(Action<bool> onResult)
    {
        using (UnityWebRequest req = UnityWebRequest.Get(baseUrl))
        {
            req.timeout = 2;
            yield return req.SendWebRequest();
            onResult(req.result == UnityWebRequest.Result.Success);
        }
    }

    private IEnumerator Preload(Action<string> onError)
    {
        string json = JsonUtility.ToJson(new PreloadPayload { model = modelName, keep_alive = keepAlive });
        using (UnityWebRequest req = CreateJsonPost(baseUrl + "/api/generate", json))
        {
            yield return req.SendWebRequest();
            if (req.responseCode == 404)
            {
                Debug.LogError($"[Ollama] Modelo '{modelName}' não instalado. Rode: ollama pull {modelName}");
                onError("404");
            }
            
            else if (req.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError("[Ollama] Falha ao carregar modelo: " + req.error);
                onError(req.error);
            }
        }
    }

    private bool StartProcess()
    {
        string exe = ResolveExecutablePath();
        try
        {
            ollamaProcess = Process.Start(new ProcessStartInfo
            {
                FileName = exe, Arguments = "serve", UseShellExecute = false, CreateNoWindow = true
            });
            Debug.Log($"[Ollama] Servidor iniciado ({exe}, PID {ollamaProcess.Id}).");
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogError($"[Ollama] Erro ao iniciar '{exe}': {ex.Message}");
            ollamaProcess = null;
            return false;
        }
    }

    private string ResolveExecutablePath()
    {
        if (!string.IsNullOrEmpty(customExecutablePath))
            return Path.IsPathRooted(customExecutablePath) ? customExecutablePath : Path.Combine(Application.streamingAssetsPath, customExecutablePath);

        string[] candidates;
        switch (Application.platform)
        {
            case RuntimePlatform.WindowsPlayer:
            case RuntimePlatform.WindowsEditor:
                string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                candidates = new[] { Path.Combine(local, "Programs", "Ollama", "ollama.exe") };
                break;
            case RuntimePlatform.OSXPlayer:
            case RuntimePlatform.OSXEditor:
                candidates = new[] { "/usr/local/bin/ollama", "/opt/homebrew/bin/ollama", "/Applications/Ollama.app/Contents/Resources/ollama" };
                break;
            default:
                candidates = new[] { "/usr/local/bin/ollama", "/usr/bin/ollama" };
                break;
        }
        foreach (string p in candidates) if (File.Exists(p)) return p;
        return "ollama";
    }

    private static UnityWebRequest CreateJsonPost(string url, string json)
    {
        var r = new UnityWebRequest(url, "POST")
        {
            uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json)),
            downloadHandler = new DownloadHandlerBuffer()
        };
        r.SetRequestHeader("Content-Type", "application/json");
        return r;
    }

    private void OnApplicationQuit() => StopProcess();

    private void StopProcess()
    {
        if (ollamaProcess == null) return;
        try
        {
            if (!ollamaProcess.HasExited)
            {
                bool win = Application.platform == RuntimePlatform.WindowsPlayer || Application.platform == RuntimePlatform.WindowsEditor;
                using (Process.Start(new ProcessStartInfo
                {
                    FileName = win ? "taskkill" : "kill",
                    Arguments = win ? $"/PID {ollamaProcess.Id} /T /F" : $"-TERM {ollamaProcess.Id}",
                    UseShellExecute = false, CreateNoWindow = true
                })) { }
                if (!ollamaProcess.WaitForExit(3000)) ollamaProcess.Kill();
            }
        }
        catch (Exception ex) { Debug.LogError("[Ollama] Falha ao encerrar: " + ex.Message); }
        finally { ollamaProcess.Dispose(); ollamaProcess = null; }
    }
}
