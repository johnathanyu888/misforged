using UnityEditor;
using UnityEngine;

public class SoundImport : AssetPostprocessor
{
    void OnPreprocessAudio()
    {
        if (!assetPath.StartsWith("Assets/Resources/Sounds/")) return; var im = (AudioImporter)assetImporter; string name = System.IO.Path.GetFileNameWithoutExtension(assetPath); bool song = name.StartsWith("music-") || name == "lost"; im.forceToMono = !song; var s = im.defaultSampleSettings; s.loadType = song ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad; s.compressionFormat = song ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM; s.quality = .6f; s.preloadAudioData = !song; im.defaultSampleSettings = s;
    }
}
