using System;
using System.Collections;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Networking;

// Client minimal de l'API Gemini (Google AI Studio) :
//  - Ask   : une question en texte OU en audio (WAV) -> réponse en texte
//  - Speak : un texte -> voix (synthèse vocale)
// La clé est lue dans Assets/StreamingAssets/ai_config.json (fichier NON envoyé sur GitHub).
public class GeminiClient : MonoBehaviour
{
    [Serializable] class Config
    {
        public string apiKey = "";
        public string chatModel = "gemini-flash-latest";
        public string ttsModel = "gemini-3.8-flash-tts";
        public string voice = "Kore";
    }

    [Serializable] class GInline { public string mimeType; public string data; }
    [Serializable] class GPart { public string text; public GInline inlineData; }
    [Serializable] class GContent { public GPart[] parts; }
    [Serializable] class GCandidate { public GContent content; }
    [Serializable] class GError { public int code; public string message; }
    [Serializable] class GResponse { public GCandidate[] candidates; public GError error; }

    const string Base = "https://generativelanguage.googleapis.com/v1beta/models/";

    Config config = new Config();
    bool loaded;

    public bool HasKey
    {
        get { return loaded && !string.IsNullOrEmpty(config.apiKey) && !config.apiKey.StartsWith("COLLE"); }
    }

    IEnumerator Start()
    {
        string path = System.IO.Path.Combine(Application.streamingAssetsPath, "ai_config.json");
        if (!path.Contains("://")) path = "file://" + path;
        using (UnityWebRequest req = UnityWebRequest.Get(path))
        {
            yield return req.SendWebRequest();
            if (req.result == UnityWebRequest.Result.Success)
            {
                try { JsonUtility.FromJsonOverwrite(req.downloadHandler.text, config); }
                catch (Exception e) { Debug.LogWarning("GeminiClient : ai_config.json illisible : " + e.Message); }
            }
            else Debug.LogWarning("GeminiClient : pas de ai_config.json -> assistant en mode hors ligne.");
        }
        loaded = true;
        Debug.Log("GeminiClient : clé API " + (HasKey ? "trouvée." : "absente (mode hors ligne)."));
    }

    public IEnumerator WaitReady()
    {
        while (!loaded) yield return null;
    }

    // ---------- Question (texte ou audio) ----------
    // done(reponse, erreur) : l'un des deux est null.
    public IEnumerator Ask(string systemPrompt, string question, byte[] wav, Action<string, string> done)
    {
        yield return WaitReady();
        if (!HasKey) { done(null, "pas de clé API"); yield break; }

        StringBuilder sb = new StringBuilder();
        sb.Append("{\"systemInstruction\":{\"parts\":[{\"text\":").Append(Q(systemPrompt)).Append("}]},");
        sb.Append("\"contents\":[{\"role\":\"user\",\"parts\":[{\"text\":").Append(Q(question)).Append("}");
        if (wav != null)
            sb.Append(",{\"inlineData\":{\"mimeType\":\"audio/wav\",\"data\":\"").Append(Convert.ToBase64String(wav)).Append("\"}}");
        sb.Append("]}]}");

        string raw = null, err = null;
        yield return Post(Base + config.chatModel + ":generateContent", sb.ToString(), (r, e) => { raw = r; err = e; });
        if (err != null) { done(null, err); yield break; }

        GResponse resp = Parse(raw);
        if (resp == null) { done(null, "réponse illisible"); yield break; }
        if (resp.error != null && !string.IsNullOrEmpty(resp.error.message)) { done(null, resp.error.message); yield break; }

        StringBuilder text = new StringBuilder();
        if (resp.candidates != null)
            foreach (GCandidate c in resp.candidates)
                if (c != null && c.content != null && c.content.parts != null)
                    foreach (GPart p in c.content.parts)
                        if (p != null && !string.IsNullOrEmpty(p.text)) text.Append(p.text);
        if (text.Length == 0) { done(null, "réponse vide"); yield break; }
        done(text.ToString().Trim(), null);
    }

    // ---------- Synthèse vocale ----------
    public IEnumerator Speak(string text, Action<AudioClip, string> done)
    {
        yield return WaitReady();
        if (!HasKey) { done(null, "pas de clé API"); yield break; }

        string prompt = "Lis ce texte en français, d'une voix chaleureuse et claire de guide scientifique : " + text;
        string body = "{\"contents\":[{\"parts\":[{\"text\":" + Q(prompt) + "}]}],"
            + "\"generationConfig\":{\"responseModalities\":[\"AUDIO\"],\"speechConfig\":{\"voiceConfig\":"
            + "{\"prebuiltVoiceConfig\":{\"voiceName\":" + Q(config.voice) + "}}}}}";

        string raw = null, err = null;
        yield return Post(Base + config.ttsModel + ":generateContent", body, (r, e) => { raw = r; err = e; });
        if (err != null) { done(null, err); yield break; }

        GResponse resp = Parse(raw);
        if (resp == null) { done(null, "réponse illisible"); yield break; }
        if (resp.error != null && !string.IsNullOrEmpty(resp.error.message)) { done(null, resp.error.message); yield break; }

        if (resp.candidates != null)
            foreach (GCandidate c in resp.candidates)
                if (c != null && c.content != null && c.content.parts != null)
                    foreach (GPart p in c.content.parts)
                        if (p != null && p.inlineData != null && !string.IsNullOrEmpty(p.inlineData.data))
                        {
                            done(PcmToClip(p.inlineData.data, p.inlineData.mimeType), null);
                            yield break;
                        }
        done(null, "pas d'audio dans la réponse");
    }

    // ---------- Outils ----------
    IEnumerator Post(string url, string body, Action<string, string> cb)
    {
        using (UnityWebRequest req = new UnityWebRequest(url, "POST"))
        {
            req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");
            req.SetRequestHeader("x-goog-api-key", config.apiKey);
            req.timeout = 60;
            yield return req.SendWebRequest();
            string text = req.downloadHandler != null ? req.downloadHandler.text : null;
            if (req.result != UnityWebRequest.Result.Success)
            {
                string detail = string.IsNullOrEmpty(text) ? req.error : text;
                if (detail != null && detail.Length > 160) detail = detail.Substring(0, 160);
                cb(null, "HTTP " + req.responseCode + " " + detail);
            }
            else cb(text, null);
        }
    }

    static GResponse Parse(string raw)
    {
        try { return JsonUtility.FromJson<GResponse>(raw); }
        catch (Exception) { return null; }
    }

    // Les voix Gemini arrivent en PCM 16 bits mono (24 000 Hz) encodé en base64.
    static AudioClip PcmToClip(string base64, string mime)
    {
        int rate = 24000;
        if (!string.IsNullOrEmpty(mime))
        {
            Match m = Regex.Match(mime, @"rate=(\d+)");
            if (m.Success) int.TryParse(m.Groups[1].Value, out rate);
        }
        byte[] pcm = Convert.FromBase64String(base64);
        int n = pcm.Length / 2;
        float[] f = new float[n];
        for (int i = 0; i < n; i++)
        {
            short s = (short)(pcm[2 * i] | (pcm[2 * i + 1] << 8));
            f[i] = s / 32768f;
        }
        AudioClip clip = AudioClip.Create("gemini_tts", n, 1, rate, false);
        clip.SetData(f, 0);
        return clip;
    }

    // Met un texte entre guillemets JSON (échappe les caractères spéciaux).
    static string Q(string s)
    {
        if (s == null) s = "";
        StringBuilder sb = new StringBuilder("\"");
        foreach (char c in s)
        {
            switch (c)
            {
                case '\\': sb.Append("\\\\"); break;
                case '"': sb.Append("\\\""); break;
                case '\n': sb.Append("\\n"); break;
                case '\r': sb.Append("\\r"); break;
                case '\t': sb.Append("\\t"); break;
                default:
                    if (c < ' ') sb.Append("\\u").Append(((int)c).ToString("x4"));
                    else sb.Append(c);
                    break;
            }
        }
        return sb.Append('"').ToString();
    }
}
