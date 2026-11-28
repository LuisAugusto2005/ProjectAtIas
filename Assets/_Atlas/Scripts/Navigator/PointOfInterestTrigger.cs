using UnityEngine;

[RequireComponent(typeof(Collider))]
public class PointOfInterestTrigger : MonoBehaviour
{
    [SerializeField] private PointOfInterestData data;
    public PointOfInterestData Data => data;
    [SerializeField] private string playerTag = "Player";

    private void Reset() => GetComponent<Collider>().isTrigger = true;

    private void OnTriggerEnter(Collider other)
    {
        if (data == null || Atlas.Core.BattleStatus.InBattle || !IsPlayer(other)) return;
        var session = Atlas.Core.LevelSession.Current;
        if (!string.IsNullOrEmpty(data.requiresNode) && session != null && !session.State.HasReached(data.requiresNode)) return;
        session?.VisitPoi(data.id, data.displayName, data.facts);

        if (NavigatorBrain.Instance == null)
        {
            Debug.LogWarning($"[POI] '{name}' was triggered, but no NavigatorBrain is active in the scene.", this);
            return;
        }
        NavigatorBrain.Instance.OnPointOfInterestEntered(data);
    }

    // The player tag is only a scene override on the FBX instance and is easy to lose in new scenes,
    // so a PlayerController also counts as the player.
    private bool IsPlayer(Collider other)
    {
        if (other.CompareTag(playerTag)) return true;
        if (other.GetComponentInParent<PlayerController>() == null) return false;

        Debug.LogWarning($"[POI] Player '{other.name}' is missing the '{playerTag}' tag. Matched by PlayerController; fix the tag.", other);
        return true;
    }

    private void OnDrawGizmos()
    {
        var col = GetComponent<Collider>();
        if (col == null) return;
        Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.35f);
        Gizmos.DrawCube(col.bounds.center, col.bounds.size);
    }
}
