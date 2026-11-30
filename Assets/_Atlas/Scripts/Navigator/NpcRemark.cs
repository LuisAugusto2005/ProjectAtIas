using System;
using Atlas.Core;
using UnityEngine;

/// <summary>
/// What this person says without being asked. A quest node is reached — the player walks into the
/// Eanna forecourt and the gate slams — and the NPC speaks it over the player's shoulder through
/// <see cref="WorldSpeech"/>, then reaches a node of its own, so the speech can close a quest step.
/// <para>
/// It fires on the event, never on a node that was already reached when the scene loaded: a remark is
/// a thing that happens to you, and replaying it on load would be a ghost repeating itself.
/// </para>
/// <para>
/// Pressing E on the same NPC still opens their dialogue; the remark is not a replacement for it but
/// the reason to walk up. Content comes from the setup menu, never from hand edits in the scene.
/// </para>
/// </summary>
public sealed class NpcRemark : MonoBehaviour
{
    [Serializable]
    public sealed class Remark
    {
        [Tooltip("Id do QuestNodeDefinition que faz esta pessoa falar.")]
        public string onNode = "";
        [Tooltip("Uma bolha por linha, em ordem.")]
        public string[] lines = Array.Empty<string>();
        [Tooltip("Id do QuestNodeDefinition alcançado quando ela termina de falar (opcional).")]
        public string reachesNode = "";
        [Tooltip("Desmarcar para a fala poder repetir se o nó for alcançado de novo.")]
        public bool once = true;

        [NonSerialized] public bool Said;
    }

    public Remark[] remarks = Array.Empty<Remark>();

    [Tooltip("Altura da boca, em metros, de onde a bolha sai.")]
    [Min(0f)] public float headHeight = 1.8f;

    private LevelSession session;
    private Transform mouth;

    private void Start()
    {
        session = LevelSession.Current;
        if (session == null || remarks.Length == 0) return;
        session.State.NodeReached += OnNodeReached;
    }

    private void OnDestroy()
    {
        if (session?.State != null) session.State.NodeReached -= OnNodeReached;
    }

    private void OnNodeReached(string id)
    {
        foreach (var remark in remarks)
        {
            if (remark == null || remark.onNode != id) continue;
            if (remark.once && remark.Said) continue;
            remark.Said = true;
            Speak(remark);
        }
    }

    private void Speak(Remark remark)
    {
        string reaches = remark.reachesNode;
        Action then = string.IsNullOrEmpty(reaches)
            ? (Action)null
            : () => LevelSession.Current?.ReachNode(reaches);

        if (WorldSpeech.Instance == null)
        {
            // No bubble in the scene: the remark is lost, but the quest step it carries must not be,
            // or the level would stall on a line nobody can hear.
            Debug.LogWarning($"[Fala] '{name}' tinha o que dizer em '{remark.onNode}', mas a cena não " +
                             "tem WorldSpeech. Rode Atlas > Mesopotamia > Setup Systems.", this);
            then?.Invoke();
            return;
        }
        WorldSpeech.Instance.Say(Mouth(), remark.lines, then);
    }

    /// <summary>A child at mouth height, so the tail points at the face and not at the sandals.</summary>
    private Transform Mouth()
    {
        if (mouth != null) return mouth;
        if (headHeight <= 0f) return transform;
        var found = transform.Find("Fala");
        mouth = found != null ? found : new GameObject("Fala").transform;
        mouth.SetParent(transform, false);
        mouth.localPosition = new Vector3(0f, headHeight, 0f);
        return mouth;
    }
}
