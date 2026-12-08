using Atlas.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// The way out of a level: a trigger that, once its node is reached (<c>ending</c>), loads
/// <see cref="LevelDefinition.levelSelectScene"/> when the player walks in. Until then it is inert and
/// its visuals are hidden.
/// </summary>
[RequireComponent(typeof(Collider))]
public sealed class LevelExitPortal : MonoBehaviour
{
    [Tooltip("Id do QuestNodeDefinition que liga o portal.")]
    public string enabledOnNode = "ending";
    [Tooltip("Objetos mostrados só quando o portal está ligado (o brilho, a luz).")]
    public GameObject[] showWhenOpen = new GameObject[0];
    [SerializeField] private string playerTag = "Player";

    public bool IsOpen { get; private set; }

    private LevelSession session;
    private bool leaving;

    private void Reset() => GetComponent<Collider>().isTrigger = true;

    private void Start()
    {
        session = LevelSession.Current;
        // The setups build a plain glowing panel; the visual turns it into the portal (same object, same toggling).
        foreach (var go in showWhenOpen)
            if (go != null && go.TryGetComponent(out MeshRenderer _) && !go.TryGetComponent(out LevelExitPortalVisual _))
                go.AddComponent<LevelExitPortalVisual>();
        SetOpen(session != null && session.State.HasReached(enabledOnNode));
        if (session != null && !IsOpen) session.State.NodeReached += OnNodeReached;
    }

    private void OnDestroy()
    {
        if (session?.State != null) session.State.NodeReached -= OnNodeReached;
    }

    private void OnNodeReached(string id)
    {
        if (id != enabledOnNode) return;
        session.State.NodeReached -= OnNodeReached;
        SetOpen(true);
    }

    private void SetOpen(bool open)
    {
        IsOpen = open;
        foreach (var go in showWhenOpen)
            if (go != null) go.SetActive(open);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!IsOpen || leaving || BattleStatus.InBattle || session == null || session.Definition == null) return;
        if (!other.CompareTag(playerTag) && other.GetComponentInParent<PlayerController>() == null) return;
        leaving = true;
        string next = session.Definition.levelSelectScene;
        LevelExit.Leave(() =>
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(next);
        });
    }
}
