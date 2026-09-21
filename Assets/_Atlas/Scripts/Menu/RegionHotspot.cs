using UnityEngine;

/// <summary>
/// Componente que vai estar em cada GameObject que representa uma região clicável no globo
/// Ele precisa ter um Collider (Sphere ou Box costuma bastar) para o Raycast do RegionSelector conseguir detectar
///
/// OBS: este objeto deve ser "FILHO" do planeta na hierarquia para girar junto com ele
/// </summary>
public class RegionHotspot : MonoBehaviour
{
    [Header("Dados da região")]
    public string regionName = "Nome da Região";

    [TextArea(3, 6)]
    public string description = "Descrição da região...";

    [Tooltip("Nome da cena que será carregada ao clicar em 'Entrar'")]
    public string sceneToLoad;

    [Tooltip("Ícone opcional para mostrar no painel de UI")]
    public Sprite regionIcon;

    [Header("Ajuste fino de câmera (opcional)")] // Legal para tipo, lugares que tem diferentes tamanhos para ajustar no foco dele
    [Tooltip("Distância da câmera até este ponto específico durante o foco, se 0, usa o valor padrão do RegionSelector")]
    public float customFocusDistance = 0f;
}
