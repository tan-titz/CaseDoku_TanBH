using UnityEditor;
using UnityEngine;

// One import setup for every sound, so a file dropped into the folder needs no clicking in the Inspector.
//   Audio/Sfx   short effects: mono, decoded into memory at load and preloaded, so the first play has no
//               delay and playing costs no CPU (they are small: all of them together are about 1-2 MB decoded).
//   Audio/Music long tracks: stereo, streamed from disk, so a 2-minute track never sits whole in memory.
public class AudioImportRules : AssetPostprocessor
{
    private const string SfxFolder = "Assets/_Project/Audio/Sfx/";
    private const string MusicFolder = "Assets/_Project/Audio/Music/";

    private void OnPreprocessAudio()
    {
        var importer = (AudioImporter)assetImporter;
        bool sfx = assetPath.StartsWith(SfxFolder);
        bool music = assetPath.StartsWith(MusicFolder);
        if (!sfx && !music) return;

        AudioImporterSampleSettings s = importer.defaultSampleSettings;
        s.compressionFormat = AudioCompressionFormat.Vorbis;
        s.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
        if (sfx)
        {
            importer.forceToMono = true;
            importer.loadInBackground = false;
            s.loadType = AudioClipLoadType.DecompressOnLoad;
            s.preloadAudioData = true;
            s.quality = 0.7f;
        }
        else
        {
            importer.forceToMono = false;
            importer.loadInBackground = true;
            s.loadType = AudioClipLoadType.Streaming;
            s.preloadAudioData = false;
            s.quality = 0.5f;
        }
        importer.defaultSampleSettings = s;
    }
}
