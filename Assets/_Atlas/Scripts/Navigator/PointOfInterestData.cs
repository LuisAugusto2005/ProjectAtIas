using UnityEngine;

[CreateAssetMenu(menuName = "Navegador/Ponto de Interesse", fileName = "NovoPOI")]
public class PointOfInterestData : ScriptableObject
{
    public string id = "poi_001";
    public string displayName = "Templo";

    [Tooltip("Fatos REAIS e verificados, a IA só reformula isso no tom da personagem, não inventa")]
    [TextArea(4, 10)] public string facts;

    [Tooltip("Texto usado se o Ollama estiver off/lento, também serve como um meio de garantia de qualidade")]
    [TextArea(2, 5)] public string fallbackText;

    public bool onlyOnce = true;
}
