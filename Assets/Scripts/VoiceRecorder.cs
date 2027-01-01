using System.IO;
using System.Text;
using UnityEngine;

// Enregistre la voix de l'utilisateur avec le micro (PC ou casque) et la convertit en WAV.
public class VoiceRecorder : MonoBehaviour
{
    public int maxSeconds = 12;

    AudioClip clip;
    string device;
    bool recording;

    public bool IsRecording { get { return recording; } }

    public bool Begin(out string error)
    {
        error = null;
        if (Microphone.devices.Length == 0) { error = "Aucun micro détecté."; return false; }
#if UNITY_ANDROID && !UNITY_EDITOR
        if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Microphone))
        {
            UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.Microphone);
            error = "Autorise le micro, puis réessaie.";
            return false;
        }
#endif
        device = Microphone.devices[0];
        clip = Microphone.Start(device, false, maxSeconds, 16000);
        recording = clip != null;
        if (!recording) error = "Impossible de démarrer le micro.";
        return recording;
    }

    // Arrête l'enregistrement et renvoie un fichier WAV (ou null si rien d'audible).
    public byte[] End()
    {
        if (!recording) return null;
        recording = false;
        int pos = Microphone.GetPosition(device);
        Microphone.End(device);
        if (clip == null || pos <= 0) return null;
        float[] data = new float[pos * clip.channels];
        clip.GetData(data, 0);
        float peak = 0f;
        for (int i = 0; i < data.Length; i++) peak = Mathf.Max(peak, Mathf.Abs(data[i]));
        if (peak < 0.01f) return null;   // silence
        return WavUtil.Encode(data, clip.channels, clip.frequency);
    }
}

public static class WavUtil
{
    // Convertit des échantillons float en fichier WAV 16 bits.
    public static byte[] Encode(float[] samples, int channels, int rate)
    {
        using (MemoryStream ms = new MemoryStream())
        using (BinaryWriter w = new BinaryWriter(ms))
        {
            int dataSize = samples.Length * 2;
            w.Write(Encoding.ASCII.GetBytes("RIFF"));
            w.Write(36 + dataSize);
            w.Write(Encoding.ASCII.GetBytes("WAVE"));
            w.Write(Encoding.ASCII.GetBytes("fmt "));
            w.Write(16);
            w.Write((short)1);
            w.Write((short)channels);
            w.Write(rate);
            w.Write(rate * channels * 2);
            w.Write((short)(channels * 2));
            w.Write((short)16);
            w.Write(Encoding.ASCII.GetBytes("data"));
            w.Write(dataSize);
            for (int i = 0; i < samples.Length; i++)
                w.Write((short)(Mathf.Clamp(samples[i], -1f, 1f) * 32767f));
            w.Flush();
            return ms.ToArray();
        }
    }
}
