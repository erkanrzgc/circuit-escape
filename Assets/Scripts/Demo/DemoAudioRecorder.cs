using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// Records the final audio mix of the AudioListener on this GameObject to a 16-bit WAV file.
/// Used only by the autoplay demo, so the gameplay video can carry the game's own sound.
/// </summary>
public sealed class DemoAudioRecorder : MonoBehaviour
{
    readonly List<short> samples = new List<short>(48000 * 2 * 60);
    readonly object gate = new object();
    int sampleRate, channels = 2;
    volatile bool recording;
    string path;
    bool written;

    public void Begin(string wavPath)
    {
        path = wavPath;
        sampleRate = AudioSettings.outputSampleRate;
        recording = true;
    }

    void OnAudioFilterRead(float[] data, int count)
    {
        if (!recording) return;
        lock (gate)
        {
            channels = count;
            foreach (float value in data)
                samples.Add((short)(Mathf.Clamp(value, -1f, 1f) * short.MaxValue));
        }
    }

    public void Finish()
    {
        recording = false;
        if (written || string.IsNullOrEmpty(path)) return;
        written = true;
        short[] copy;
        lock (gate) copy = samples.ToArray();
        try
        {
            using (var writer = new BinaryWriter(File.Create(path)))
            {
                int bytes = copy.Length * 2;
                writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
                writer.Write(36 + bytes);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
                writer.Write(16);
                writer.Write((short)1);
                writer.Write((short)channels);
                writer.Write(sampleRate);
                writer.Write(sampleRate * channels * 2);
                writer.Write((short)(channels * 2));
                writer.Write((short)16);
                writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));
                writer.Write(bytes);
                foreach (short s in copy) writer.Write(s);
            }
            Debug.Log($"DEMO AUDIO WRITTEN {path} {copy.Length / channels / (float)sampleRate:0.0}s");
        }
        catch (IOException e)
        {
            Debug.LogError("Cannot write demo audio: " + e.Message);
        }
    }

    void OnApplicationQuit() => Finish();
}
