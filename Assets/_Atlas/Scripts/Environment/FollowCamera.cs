using UnityEngine;

/// <summary>Mantém o objeto na posição da câmera (ex.: poeira no ar que sempre acompanha o jogador)</summary>
public class FollowCamera : MonoBehaviour
{
    [SerializeField] private Vector3 offset;

    private Transform cam;

    private void LateUpdate()
    {
        if (cam == null)
        {
            var main = Camera.main;
            if (main == null) return;
            cam = main.transform;
        }
        transform.position = cam.position + offset;
    }
}
