using System.Collections;
using Atlas.Core;
using UnityEngine;

/// <summary>
/// Blocks a passage until a quest node is reached (the city gate on <c>city_gate</c>, the Eanna gate on
/// <c>eanna_gate</c>), then turns its blockers off and slides the door out of the way.
/// A session loaded past the node opens at once, without the motion.
/// </summary>
public sealed class QuestGate : MonoBehaviour
{
    [Tooltip("Id do QuestNodeDefinition que abre esta passagem.")]
    public string opensOnNode = "";
    [Tooltip("Colliders que bloqueiam. Vazio: todos os colliders não-trigger deste objeto e dos filhos.")]
    public Collider[] blockers = new Collider[0];
    [Tooltip("Parte visível que se move ao abrir (opcional).")]
    public Transform door;
    [Tooltip("Deslocamento local da porta ao abrir.")]
    public Vector3 openOffset = new Vector3(0f, -4f, 0f);
    [Min(0f)] public float openSeconds = 2f;

    public bool IsOpen { get; private set; }

    private LevelSession session;

    private void Start()
    {
        session = LevelSession.Current;
        if (session == null || string.IsNullOrEmpty(opensOnNode)) return;
        if (session.State.HasReached(opensOnNode)) Open(true);
        else session.State.NodeReached += OnNodeReached;
    }

    private void OnDestroy()
    {
        if (session?.State != null) session.State.NodeReached -= OnNodeReached;
    }

    private void OnNodeReached(string id)
    {
        if (id == opensOnNode) Open(false);
    }

    public void Open(bool instant)
    {
        if (IsOpen) return;
        IsOpen = true;
        if (session?.State != null) session.State.NodeReached -= OnNodeReached;

        var colliders = blockers != null && blockers.Length > 0 ? blockers : GetComponentsInChildren<Collider>();
        foreach (var c in colliders)
            if (c != null && !c.isTrigger) c.enabled = false;

        if (door == null) return;
        Vector3 to = door.localPosition + openOffset;
        if (instant || openSeconds <= 0f || !isActiveAndEnabled) door.localPosition = to;
        else StartCoroutine(Slide(door.localPosition, to));
    }

    private IEnumerator Slide(Vector3 from, Vector3 to)
    {
        for (float t = 0f; t < openSeconds; t += Time.deltaTime)
        {
            door.localPosition = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / openSeconds));
            yield return null;
        }
        door.localPosition = to;
    }
}
