using UnityEngine;

/// <summary>
/// Uma região do globo. Precisa ser FILHA do planeta na hierarquia para girar junto com ele.
/// A posição vem de latitude/longitude reais: Atlas > Globe Menu > Setup Regions coloca o objeto
/// no ponto da malha do globo onde a textura mostra essas coordenadas.
/// </summary>
public class RegionHotspot : MonoBehaviour
{
    [Header("Dados da região")]
    public string regionName = "Nome da Região";

    [Tooltip("Época e lugar, mostrado abaixo do nome")]
    public string subtitle;

    [TextArea(3, 6)]
    public string description = "Descrição da região...";

    [Tooltip("Nome da cena carregada ao clicar em 'Entrar'")]
    public string sceneToLoad;

    [Tooltip("Ícone opcional (não usado pelo painel atual)")]
    public Sprite regionIcon;

    [Tooltip("Região ainda não implementada: aparece no globo como 'Em breve' e não pode ser acessada")]
    public bool locked;

    [Header("Posição real")]
    [Tooltip("Latitude em graus, norte positivo")]
    public float latitude;
    [Tooltip("Longitude em graus, leste positivo")]
    public float longitude;

    [Header("Ajuste fino de câmera (opcional)")]
    [Tooltip("Distância da câmera até este ponto durante o foco; se 0, usa o valor padrão do RegionSelector")]
    public float customFocusDistance = 0f;

    /// <summary>Restored by the player: the story of this region is told, and it does not open again.</summary>
    public bool Completed => Atlas.Core.AtlasProgress.IsCompleted(sceneToLoad);

    public bool CanEnter => !locked && !Completed && !string.IsNullOrEmpty(sceneToLoad);
}
