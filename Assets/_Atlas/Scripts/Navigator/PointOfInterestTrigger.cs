using UnityEngine;

[RequireComponent(typeof(Collider))]
public class PointOfInterestTrigger : MonoBehaviour
{
    [SerializeField] private PointOfInterestData data;
    [SerializeField] private string playerTag = "Player";

    private void Reset() => GetComponent<Collider>().isTrigger = true;

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag(playerTag) || data == null) return;
        NavigatorBrain.Instance?.OnPointOfInterestEntered(data);
    }

    private void OnDrawGizmos()
    {
        var col = GetComponent<Collider>();
        if (col == null) return;
        Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.35f);
        Gizmos.DrawCube(col.bounds.center, col.bounds.size);
    }
}
