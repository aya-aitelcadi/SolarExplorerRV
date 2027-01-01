using System.Collections;
using System.Text.RegularExpressions;
using UnityEngine;
using TMPro;

// Astra, l'assistant du projet :
//  - guide vocal (activable / désactivable) : raconte l'histoire de l'espace puis celle de chaque planète choisie ;
//  - narration de la fiche scientifique d'une planète ;
//  - questions à l'IA, en tapant le texte, par la voix (micro) ou avec les boutons rapides ;
//  - sans clé API ou sans internet : réponses locales simples + narrations déjà enregistrées.
public class AssistantController : MonoBehaviour
{
    public static readonly string[] QuickLabels =
        { "Plus grande planète ?", "Combien de planètes ?", "Vie ailleurs ?" };
    public static readonly string[] QuickQuestions =
    {
        "Quelle est la plus grande planète du système solaire et pourquoi est-elle si grande ?",
        "Combien y a-t-il de planètes dans le système solaire, et pourquoi Pluton n'en fait-elle plus partie ?",
        "Existe-t-il de la vie ailleurs que sur Terre dans le système solaire ?"
    };

    public SolarSystemManager manager;
    public GeminiClient gemini;
    public VoiceRecorder recorder;
    public AudioSource voice;       // la voix de l'assistant
    public AudioSource ambient;     // la musique d'ambiance (baissée quand l'assistant parle)

    public TMP_Text answerText, statusText, guideLabel, micLabel;
    public TMP_InputField input;

    bool guideOn;
    bool busy;
    float ambientBase = 0.4f;
    Coroutine routine;

    void Start()
    {
        if (ambient != null) ambientBase = ambient.volume;
        RefreshLabels();
        ShowAnswer("Bonjour, je suis Astra. Active le guide vocal pour que je te raconte l'espace, ou pose-moi une question.");
        SetStatus("");
    }

    // ================= Boutons =================
    public void ToggleGuide()
    {
        guideOn = !guideOn;
        RefreshLabels();
        StopVoice();
        if (guideOn) routine = StartCoroutine(IntroRoutine());
        else SetStatus("Guide vocal désactivé.");
    }

    public void ToggleMic()
    {
        if (busy) return;
        if (!recorder.IsRecording)
        {
            StopVoice();
            string err;
            if (recorder.Begin(out err))
            {
                micLabel.text = "Envoyer";
                SetStatus("Je t'écoute... appuie sur Envoyer quand tu as fini.");
            }
            else SetStatus(err);
        }
        else
        {
            micLabel.text = "Parler (micro)";
            byte[] wav = recorder.End();
            if (wav == null) { SetStatus("Je n'ai rien entendu. Réessaie."); return; }
            routine = StartCoroutine(AskRoutine(null, wav, true));
        }
    }

    public void AskTyped()
    {
        if (busy || input == null) return;
        string q = input.text.Trim();
        if (q.Length == 0) { SetStatus("Écris ta question dans la zone de texte."); return; }
        input.text = "";
        AskText(q, true);
    }

    public void Quick1() { AskText(QuickQuestions[0], true); }
    public void Quick2() { AskText(QuickQuestions[1], true); }
    public void Quick3() { AskText(QuickQuestions[2], true); }

    public void ReadSheet()
    {
        PlanetInfo p = manager != null ? manager.SelectedPlanet : null;
        if (p == null) { SetStatus("Choisis d'abord une planète."); return; }
        StopVoice();
        routine = StartCoroutine(PlayNarration("fiche_" + NarrationLibrary.PlanetKey(p.planetName)));
    }

    public void StopVoiceButton() { StopVoice(); SetStatus("Voix arrêtée."); }

    // ================= Appelé par le chef d'orchestre =================
    public void OnPlanetSelected(PlanetInfo p)
    {
        if (!guideOn) return;
        StopVoice();
        routine = StartCoroutine(PlayNarration("histoire_" + NarrationLibrary.PlanetKey(p.planetName)));
    }

    public void OnCompare(PlanetInfo a, PlanetInfo b)
    {
        if (!guideOn) return;
        AskText("Compare en trois phrases simples " + a.planetName + " et " + b.planetName
                + " (taille, distance au Soleil, durée de l'année).", false);
    }

    // ================= Narration =================
    IEnumerator IntroRoutine()
    {
        yield return PlayNarration("intro");
        if (guideOn) yield return PlayNarration("choix");
    }

    IEnumerator PlayNarration(string key)
    {
        string text = NarrationLibrary.Text(key);
        if (text != null) ShowAnswer(text);
        AudioClip clip = NarrationLibrary.Clip(key);
        if (clip == null && text != null && gemini != null)
        {
            yield return gemini.WaitReady();
            if (gemini.HasKey)
            {
                SetStatus("Je prépare la voix...");
                AudioClip made = null;
                yield return gemini.Speak(text, (c, e) => { made = c; });
                clip = made;
            }
        }
        if (clip == null)
        {
            SetStatus(text == null ? "Narration introuvable : " + key : "Pas d'audio pour cette narration : lis le texte.");
            yield break;
        }
        yield return PlayClip(clip);
    }

    IEnumerator PlayClip(AudioClip clip)
    {
        if (voice == null) yield break;
        voice.Stop();
        voice.clip = clip;
        voice.Play();
        SetStatus("Je parle... (bouton Arrêter la voix)");
        Duck(true);
        while (voice != null && voice.isPlaying) yield return null;
        Duck(false);
        SetStatus("");
    }

    void StopVoice()
    {
        if (routine != null) { StopCoroutine(routine); routine = null; }
        busy = false;
        if (voice != null) voice.Stop();
        Duck(false);
    }

    void Duck(bool on)
    {
        if (ambient != null) ambient.volume = on ? ambientBase * 0.3f : ambientBase;
    }

    // ================= Questions à l'IA =================
    void AskText(string q, bool echo)
    {
        if (busy) return;
        StopVoice();
        routine = StartCoroutine(AskRoutine(q, null, echo));
    }

    IEnumerator AskRoutine(string question, byte[] wav, bool echo)
    {
        busy = true;
        SetStatus("Je réfléchis...");
        string answer = null;
        if (gemini != null)
        {
            yield return gemini.WaitReady();
            if (gemini.HasKey)
            {
                string err = null;
                string prompt = wav != null
                    ? "Ma question est dans l'enregistrement audio. Réponds exactement dans ce format : une ligne commençant par 'Q: ' avec la transcription de ma question, puis une ligne commençant par 'R: ' avec ta réponse."
                    : question;
                yield return gemini.Ask(SystemPrompt(), prompt, wav, (r, e) => { answer = r; err = e; });
                if (answer == null) SetStatus("IA indisponible (" + err + "). Réponse locale.");
            }
        }

        if (answer == null)
        {
            if (wav != null)
            {
                busy = false;
                SetStatus("Sans IA en ligne, je ne comprends pas la voix. Utilise le texte ou les questions rapides.");
                yield break;
            }
            answer = LocalAnswer(question);
        }

        string heard = null;
        string reply = answer;
        if (wav != null) heard = SplitVoiceAnswer(answer, out reply);
        string tag = ExtractVisitTag(reply, out reply);

        string shown = reply;
        if (echo && heard != null) shown = "Toi : " + heard + "\n\n" + reply;
        else if (echo && question != null) shown = "Toi : " + question + "\n\n" + reply;
        ShowAnswer(shown);
        busy = false;

        if (wav != null || guideOn) yield return SpeakText(reply);

        if (tag != null && manager != null)
        {
            PlanetInfo p = manager.FindPlanet(tag);
            if (p != null)
            {
                manager.VisitPlanet(p);
                if (guideOn)
                {
                    yield return new WaitForSeconds(manager.travel.duration + 0.5f);
                    yield return PlayNarration("histoire_" + NarrationLibrary.PlanetKey(p.planetName));
                }
            }
        }
    }

    IEnumerator SpeakText(string text)
    {
        if (gemini == null || !gemini.HasKey) { SetStatus(""); yield break; }
        SetStatus("Je prépare la voix...");
        AudioClip clip = null;
        string err = null;
        yield return gemini.Speak(text, (c, e) => { clip = c; err = e; });
        if (clip == null) { SetStatus("Voix indisponible (" + err + "). Lis la réponse."); yield break; }
        yield return PlayClip(clip);
    }

    string SystemPrompt()
    {
        string sel = (manager != null && manager.SelectedPlanet != null) ? manager.SelectedPlanet.planetName : "aucune";
        return "Tu es Astra, le guide scientifique d'une application de réalité virtuelle éducative sur le système solaire. "
            + "Réponds toujours en français, de façon simple, vivante et exacte, en trois phrases maximum (environ 60 mots). "
            + "Écris du texte brut, sans liste, sans titre, sans symbole de mise en forme, car ta réponse sera lue à voix haute. "
            + "N'invente jamais de chiffres : si tu ne sais pas, dis-le. "
            + "Si la question n'a aucun rapport avec l'astronomie ou l'espace, ramène poliment la conversation vers le système solaire. "
            + "Planète actuellement sélectionnée par l'utilisateur : " + sel + ". "
            + "Si l'utilisateur demande d'aller voir, de visiter ou de découvrir une planète, termine ta réponse par le marqueur [[VISITE:Nom]] "
            + "où Nom est exactement l'un de : Mercure, Vénus, Terre, Mars, Jupiter, Saturne, Uranus, Neptune.";
    }

    // Réponse "Q: ... R: ..." d'une question orale -> sépare la transcription et la réponse.
    static string SplitVoiceAnswer(string raw, out string reply)
    {
        reply = raw;
        Match m = Regex.Match(raw, @"Q:\s*(.*?)\s*[\r\n]+\s*R:\s*(.*)", RegexOptions.Singleline);
        if (!m.Success) return null;
        reply = m.Groups[2].Value.Trim();
        return m.Groups[1].Value.Trim();
    }

    static string ExtractVisitTag(string text, out string cleaned)
    {
        cleaned = text;
        Match m = Regex.Match(text, @"\[\[VISITE:\s*([^\]]+?)\s*\]\]");
        if (!m.Success) return null;
        cleaned = text.Replace(m.Value, "").Trim();
        return m.Groups[1].Value;
    }

    // Réponses simples sans internet : fiche de la planète citée ou quelques mots-clés.
    string LocalAnswer(string q)
    {
        string n = Norm(q);
        if (manager != null)
        {
            foreach (PlanetInfo p in manager.AllPlanets)
                if (n.Contains(Norm(p.planetName)))
                    return p.planetName + " : diamètre " + p.diameterKm.ToString("N0") + " km, à " + p.distanceMillionKm.ToString("N0")
                        + " millions de km du Soleil, une année dure " + p.revolution + ". " + p.fact;
        }
        if (n.Contains("plus grande") || n.Contains("plus grosse")) return "La plus grande planète est Jupiter : plus de mille trois cents Terres tiendraient dedans.";
        if (n.Contains("plus chaude")) return "La planète la plus chaude est Vénus, avec environ 465 degrés, à cause de son atmosphère très épaisse.";
        if (n.Contains("plus petite")) return "La plus petite planète est Mercure, aussi la plus proche du Soleil.";
        if (n.Contains("anneau")) return "Saturne est célèbre pour ses anneaux faits de glace et de roche.";
        if (n.Contains("combien")) return "Le système solaire compte huit planètes : Mercure, Vénus, la Terre, Mars, Jupiter, Saturne, Uranus et Neptune.";
        return "Je n'ai pas de connexion IA pour le moment. Pointe une planète pour lire sa fiche, ou demande-moi le nom d'une planète.";
    }

    static string Norm(string s)
    {
        return s.ToLowerInvariant().Replace("é", "e").Replace("è", "e").Replace("ê", "e").Replace("à", "a").Replace("ç", "c");
    }

    // ================= Affichage =================
    void RefreshLabels()
    {
        if (guideLabel != null) guideLabel.text = guideOn ? "Guide vocal : OUI" : "Guide vocal : NON";
        if (micLabel != null) micLabel.text = "Parler (micro)";
    }

    void SetStatus(string s) { if (statusText != null) statusText.text = s; }
    void ShowAnswer(string s) { if (answerText != null) answerText.text = s; }
}
