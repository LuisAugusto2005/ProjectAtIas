using Atlas.Core;
using UnityEngine;

/// <summary>
/// Moves this object to <see cref="target"/> when a quest node is reached: the Priestess into the courtyard
/// on <c>eanna_gate</c>, Gilgamesh and the Boatman onto the ziggurat's top terrace beside the portal on <c>battle</c>. Keeps the target's yaw only,
/// so a tilted marker never tilts a person. A session loaded past the node starts there.
/// </summary>
public sealed class QuestNodeRelocator : MonoBehaviour
{
    [Tooltip("Id do QuestNodeDefinition que move este objeto.")]
    public string movesOnNode = "";
    [Tooltip("Ponto de destino (posição e rotação em Y).")]
    public Transform target;
    [Tooltip("Invisível e sem colisão até mudar de lugar: alguém que só aparece lá.")]
    public bool hiddenUntilMoved;

    public bool Moved { get; private set; }

    private LevelSession session;

    private void Start()
    {
        session = LevelSession.Current;
        if (session == null || string.IsNullOrEmpty(movesOnNode)) return;
        if (session.State.HasReached(movesOnNode))
        {
            Move();
            return;
        }
        if (hiddenUntilMoved) SetPresent(false);
        session.State.NodeReached += OnNodeReached;
    }

    private void OnDestroy()
    {
        if (session?.State != null) session.State.NodeReached -= OnNodeReached;
    }

    private void OnNodeReached(string id)
    {
        if (id == movesOnNode) Move();
    }

    public void Move()
    {
        if (Moved) return;
        Moved = true;
        if (session?.State != null) session.State.NodeReached -= OnNodeReached;
        if (target != null)
            transform.SetPositionAndRotation(target.position, Quaternion.Euler(0f, target.eulerAngles.y, 0f));
        SetPresent(true);
    }

    // Renderers and colliders, not the GameObject: an inactive object could not listen for its node.
    private void SetPresent(bool present)
    {
        foreach (var r in GetComponentsInChildren<Renderer>(true)) r.enabled = present;
        foreach (var c in GetComponentsInChildren<Collider>(true)) c.enabled = present;
    }
}
