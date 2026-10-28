using UnityEngine;

[RequireComponent(typeof(Collider))]
public class PointOfInterestTrigger : MonoBehaviour
{
    [SerializeField] private PointOfInterestData data;
    [SerializeField] private string playerTag = "Player";

    private void Reset() => GetComponent<Collider>().isTrigger = true;

    private void OnTriggerEnter(Collider other)
    {
        if (data == null || !IsPlayer(other)) return;

        if (NavigatorBrain.Instance == null)
        {
            Debug.LogWarning($"[POI] '{name}' foi ativado, mas não há NavigatorBrain ativo na cena.", this);
            return;
        }
        NavigatorBrain.Instance.OnPointOfInterestEntered(data);
    }

    // A tag do jogador é só um override na cena (o jogador é instância do FBX), então se perde fácil
    // ao montar cenas novas, por isso também aceita quem tem PlayerController
    private bool IsPlayer(Collider other)
    {
        if (other.CompareTag(playerTag)) return true;
        if (other.GetComponentInParent<PlayerController>() == null) return false;

        Debug.LogWarning($"[POI] O jogador '{other.name}' não tem a tag '{playerTag}'. Funcionou pelo PlayerController, mas vale corrigir a tag.", other);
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
