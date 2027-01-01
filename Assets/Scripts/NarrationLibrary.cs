using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable] public class NarrationEntry { public string key; public string text; }
[Serializable] public class NarrationFile { public NarrationEntry[] entries; }

// Bibliothèque des narrations : les TEXTES viennent de Assets/Resources/narration_fr.json,
// les VOIX (fichiers audio) de Assets/Resources/Narration/<clé>.wav ou .mp3.
public static class NarrationLibrary
{
    static Dictionary<string, string> texts;

    static void Load()
    {
        if (texts != null) return;
        texts = new Dictionary<string, string>();
        TextAsset ta = Resources.Load<TextAsset>("narration_fr");
        if (ta == null) { Debug.LogWarning("NarrationLibrary : narration_fr.json introuvable dans Assets/Resources."); return; }
        NarrationFile f = JsonUtility.FromJson<NarrationFile>(ta.text);
        if (f == null || f.entries == null) return;
        foreach (NarrationEntry e in f.entries) texts[e.key] = e.text;
    }

    public static string Text(string key)
    {
        Load();
        string t;
        return texts.TryGetValue(key, out t) ? t : null;
    }

    public static AudioClip Clip(string key)
    {
        return Resources.Load<AudioClip>("Narration/" + key);
    }

    // "Vénus" -> "venus" (clé utilisée dans le JSON et pour les noms de fichiers audio)
    public static string PlanetKey(string planetName)
    {
        return planetName.ToLowerInvariant().Replace("é", "e").Replace("è", "e").Replace("ê", "e");
    }
}
