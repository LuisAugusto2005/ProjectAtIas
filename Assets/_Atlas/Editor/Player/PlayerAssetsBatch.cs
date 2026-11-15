namespace Atlas.EditorTools
{
    /// <summary>
    /// Batch entry after re-running the Blender builders:
    /// Unity.exe -batchmode -projectPath . -executeMethod Atlas.EditorTools.PlayerAssetsBatch.Rebuild -quit
    /// </summary>
    public static class PlayerAssetsBatch
    {
        public static void Rebuild() => PlayerCharacterAssets.EnsureAll(true);
    }
}
