using System;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class GenerateSilentStreamingAudio
{
    private const int SampleRate = 44100;
    private const short Channels = 2;
    private const short BitsPerSample = 16;

    [MenuItem("Word Scramble/StreamingAssets/Generate Silent phase1+phase2 WAV")]
    public static void Generate()
    {
        string audioDir = Path.Combine(Application.dataPath, "StreamingAssets", "Audio");
        Directory.CreateDirectory(audioDir);

        string phase1Path = Path.Combine(audioDir, "phase1.wav");
        string phase2Path = Path.Combine(audioDir, "phase2.wav");

        WriteSilentWavIfMissing(phase1Path, seconds: 1.0f);
        WriteSilentWavIfMissing(phase2Path, seconds: 1.0f);

        AssetDatabase.Refresh();
        Debug.Log($"[StreamingAssets] Silent audio ready:\n- {phase1Path}\n- {phase2Path}");
    }

    private static void WriteSilentWavIfMissing(string path, float seconds)
    {
        if (File.Exists(path))
        {
            Debug.Log($"[StreamingAssets] Exists, skipped: {path}");
            return;
        }

        seconds = Mathf.Clamp(seconds, 0.1f, 10f);
        int totalSamplesPerChannel = Mathf.CeilToInt(SampleRate * seconds);
        int blockAlign = Channels * (BitsPerSample / 8);
        int byteRate = SampleRate * blockAlign;
        int dataSize = totalSamplesPerChannel * blockAlign;

        using var fs = new FileStream(path, FileMode.Create, FileAccess.Write);
        using var bw = new BinaryWriter(fs);

        // RIFF header
        bw.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
        bw.Write(36 + dataSize);
        bw.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));

        // fmt chunk
        bw.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
        bw.Write(16); // PCM
        bw.Write((short)1); // AudioFormat = PCM
        bw.Write(Channels);
        bw.Write(SampleRate);
        bw.Write(byteRate);
        bw.Write((short)blockAlign);
        bw.Write(BitsPerSample);

        // data chunk
        bw.Write(System.Text.Encoding.ASCII.GetBytes("data"));
        bw.Write(dataSize);

        // Silence samples (all zeros)
        byte[] silence = new byte[dataSize];
        bw.Write(silence);

        bw.Flush();
    }
}

