using UnityEngine;

[CreateAssetMenu(menuName = "Navigator/Point of Interest", fileName = "NewPOI")]
public class PointOfInterestData : ScriptableObject
{
    public string id = "poi_001";
    public string displayName = "Templo";

    [Tooltip("Verified facts that the model may rephrase in the character's voice without inventing information.")]
    [TextArea(4, 10)] public string facts;

    [Tooltip("Authored narration used when Gemini is unconfigured or a request fails.")]
    [TextArea(2, 5)] public string fallbackText;

    public bool onlyOnce = true;

    [Tooltip("Quest node that must be reached before this place counts. Empty: always (a stale quest POI is gated, not deleted).")]
    public string requiresNode = "";
}
