using System.Collections;
using Atlas.Core;
using UnityEngine;

/// <summary>
/// A passage the quest state owns. Two things it can do, and a gate may do both:
/// <list type="bullet">
/// <item><b>open</b> on <see cref="opensOnNode"/> — the city gate on <c>city_gate</c>, the Eanna on
/// <c>eanna_gate</c>: blockers off, door slides out of the way;</item>
/// <item><b>close</b> on <see cref="closesOnNode"/> — the Eanna on <c>gilgamesh.door</c>. The gate
/// stands open (and walkable) until that node, then slams in front of the player. It is the beat
/// that starts the level: the king's door shutting in your face because you know nothing yet.</item>
/// </list>
/// A session loaded past either node takes that state at once, without the motion.
/// </summary>
public sealed class QuestGate : MonoBehaviour
{
    [Tooltip("Id do QuestNodeDefinition que abre esta passagem.")]
    public string opensOnNode = "";
    [Tooltip("Id do QuestNodeDefinition que FECHA esta passagem. Até lá ela fica aberta. Vazio: " +
             "começa fechada, como um portão comum.")]
    public string closesOnNode = "";
    [Tooltip("Colliders que bloqueiam. Vazio: todos os colliders não-trigger deste objeto e dos filhos.")]
    public Collider[] blockers = new Collider[0];
    [Tooltip("Parte visível que se move ao abrir (opcional).")]
    public Transform door;
    [Tooltip("Deslocamento local da porta ao abrir.")]
    public Vector3 openOffset = new Vector3(0f, -4f, 0f);
    [Min(0f)] public float openSeconds = 2f;
    [Tooltip("Quanto tempo a porta leva para fechar. 0: usa o tempo de abrir.")]
    [Min(0f)] public float closeSeconds = 0.7f;

    public bool IsOpen { get; private set; }

    private LevelSession session;
    private Vector3 shutPosition;
    private Coroutine moving;

    private void Start()
    {
        session = LevelSession.Current;
        if (door != null) shutPosition = door.localPosition;
        if (session == null) return;

        // The open node wins: past it the gate is open for good, whatever the closing node says.
        if (!string.IsNullOrEmpty(opensOnNode) && session.State.HasReached(opensOnNode))
        {
            Open(true);
            return;
        }
        if (WaitingToClose()) SetOpen(true, true);
        if (!string.IsNullOrEmpty(opensOnNode) || !string.IsNullOrEmpty(closesOnNode))
            session.State.NodeReached += OnNodeReached;
    }

    private void OnDestroy()
    {
        if (session?.State != null) session.State.NodeReached -= OnNodeReached;
    }

    /// <summary>True while a closing gate has not been closed yet: it stands open and lets the player through.</summary>
    private bool WaitingToClose() =>
        !string.IsNullOrEmpty(closesOnNode) && session != null && !session.State.HasReached(closesOnNode);

    private void OnNodeReached(string id)
    {
        if (id == opensOnNode) Open(false);
        else if (id == closesOnNode && !IsOpen) SetOpen(false, false);
    }

    public void Open(bool instant)
    {
        if (IsOpen) return;
        IsOpen = true;
        if (session?.State != null) session.State.NodeReached -= OnNodeReached;
        SetOpen(true, instant);
    }

    /// <summary>Blockers and door together, so the way through and the way it looks never disagree.</summary>
    private void SetOpen(bool open, bool instant)
    {
        var colliders = blockers != null && blockers.Length > 0 ? blockers : GetComponentsInChildren<Collider>();
        foreach (var c in colliders)
            if (c != null && !c.isTrigger) c.enabled = !open;

        if (door == null) return;
        Vector3 to = open ? shutPosition + openOffset : shutPosition;
        float seconds = open ? openSeconds : (closeSeconds > 0f ? closeSeconds : openSeconds);
        if (moving != null) { StopCoroutine(moving); moving = null; }
        if (instant || seconds <= 0f || !isActiveAndEnabled) door.localPosition = to;
        else moving = StartCoroutine(Slide(door.localPosition, to, seconds));
    }

    private IEnumerator Slide(Vector3 from, Vector3 to, float seconds)
    {
        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            door.localPosition = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / seconds));
            yield return null;
        }
        door.localPosition = to;
        moving = null;
    }
}
