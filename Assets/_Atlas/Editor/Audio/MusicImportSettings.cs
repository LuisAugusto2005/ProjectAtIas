using UnityEditor;
using UnityEngine;

namespace Atlas.EditorTools
{
    /// <summary>
    /// Music dropped under Assets/_Atlas/Audio/Musics/ is imported for long tracks: streamed from disk
    /// (not decoded into memory) and Vorbis-compressed. Only applied the first time a file is imported,
    /// so later changes made in the Inspector are kept.
    /// </summary>
    public sealed class MusicImportSettings : AssetPostprocessor
    {
        public const string MusicFolder = "Assets/_Atlas/Audio/Musics";

        private void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(MusicFolder + "/")) return;
            if (!assetImporter.importSettingsMissing) return;

            var importer = (AudioImporter)assetImporter;
            importer.loadInBackground = true;
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.Streaming;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = 0.7f;
            importer.defaultSampleSettings = settings;
        }
    }
}
