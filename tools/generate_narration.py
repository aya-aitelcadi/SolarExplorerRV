#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
Génère les voix de la narration (18 fichiers audio) à partir de Assets/Resources/narration_fr.json.

Deux moteurs au choix :
  --engine gemini   (défaut) voix Gemini TTS. Utilise ta clé de Assets/StreamingAssets/ai_config.json
                    (ou la variable d'environnement GEMINI_API_KEY). Sortie : .wav
  --engine edge     voix gratuites de Microsoft Edge, sans clé. Demande : pip install edge-tts. Sortie : .mp3

Exemples :
  python tools/generate_narration.py
  python tools/generate_narration.py --engine edge
  python tools/generate_narration.py --only intro --force
"""
import argparse, base64, json, os, re, sys, time, wave
import urllib.request, urllib.error

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
JSON_PATH = os.path.join(ROOT, "Assets", "Resources", "narration_fr.json")
OUT_DIR = os.path.join(ROOT, "Assets", "Resources", "Narration")
CFG_PATH = os.path.join(ROOT, "Assets", "StreamingAssets", "ai_config.json")


def load_cfg():
    cfg = {"apiKey": os.environ.get("GEMINI_API_KEY", ""), "ttsModel": "gemini-3.8-flash-tts", "voice": "Kore"}
    if os.path.exists(CFG_PATH):
        with open(CFG_PATH, encoding="utf-8") as f:
            data = json.load(f)
        for k in ("apiKey", "ttsModel", "voice"):
            if data.get(k) and not (k == "apiKey" and cfg["apiKey"]):
                cfg[k] = data[k]
    return cfg


def gemini_tts(text, cfg):
    url = "https://generativelanguage.googleapis.com/v1beta/models/%s:generateContent" % cfg["ttsModel"]
    prompt = "Lis ce texte en français, d'une voix chaleureuse et claire de guide scientifique : " + text
    body = {
        "contents": [{"parts": [{"text": prompt}]}],
        "generationConfig": {
            "responseModalities": ["AUDIO"],
            "speechConfig": {"voiceConfig": {"prebuiltVoiceConfig": {"voiceName": cfg["voice"]}}},
        },
    }
    req = urllib.request.Request(url, data=json.dumps(body).encode("utf-8"),
                                 headers={"Content-Type": "application/json", "x-goog-api-key": cfg["apiKey"]})
    with urllib.request.urlopen(req, timeout=180) as r:
        data = json.loads(r.read().decode("utf-8"))
    for cand in data.get("candidates", []):
        for part in cand.get("content", {}).get("parts", []):
            inl = part.get("inlineData") or part.get("inline_data")
            if inl and inl.get("data"):
                mime = inl.get("mimeType") or inl.get("mime_type") or ""
                m = re.search(r"rate=(\d+)", mime)
                return base64.b64decode(inl["data"]), (int(m.group(1)) if m else 24000)
    raise RuntimeError("réponse sans audio : " + json.dumps(data)[:300])


def save_wav(path, pcm, rate):
    with wave.open(path, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(rate)
        w.writeframes(pcm)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--engine", choices=["gemini", "edge"], default="gemini")
    ap.add_argument("--only", help="ne générer que cette clé (ex : histoire_mars)")
    ap.add_argument("--force", action="store_true", help="refaire même si le fichier existe")
    ap.add_argument("--voice", default="fr-FR-DeniseNeural", help="voix pour le moteur edge")
    args = ap.parse_args()

    with open(JSON_PATH, encoding="utf-8") as f:
        entries = json.load(f)["entries"]
    os.makedirs(OUT_DIR, exist_ok=True)
    cfg = load_cfg()
    if args.engine == "gemini" and (not cfg["apiKey"] or cfg["apiKey"].startswith("COLLE")):
        sys.exit("Pas de clé API : remplis Assets/StreamingAssets/ai_config.json (voir ai_config.example.json) "
                 "ou utilise --engine edge.")

    done = failed = 0
    for e in entries:
        key, text = e["key"], e["text"]
        if args.only and key != args.only:
            continue
        ext = ".wav" if args.engine == "gemini" else ".mp3"
        out = os.path.join(OUT_DIR, key + ext)
        if os.path.exists(out) and not args.force:
            print("déjà fait :", key)
            continue
        ok = False
        for attempt in range(1, 6):
            try:
                if args.engine == "gemini":
                    pcm, rate = gemini_tts(text, cfg)
                    save_wav(out, pcm, rate)
                else:
                    import asyncio, edge_tts
                    asyncio.run(edge_tts.Communicate(text, args.voice).save(out))
                ok = True
                break
            except urllib.error.HTTPError as err:
                wait = 15 * attempt
                print("  %s : erreur HTTP %s, nouvel essai dans %ss" % (key, err.code, wait))
                if err.code in (400, 401, 403, 404):
                    print("  (clé ou nom de modèle incorrect ? détail : %s)" % err.read().decode("utf-8", "ignore")[:200])
                    break
                time.sleep(wait)
            except Exception as err:  # noqa
                print("  %s : %s" % (key, err))
                time.sleep(5 * attempt)
        if ok:
            done += 1
            print("OK :", key, "->", os.path.relpath(out, ROOT))
            time.sleep(3 if args.engine == "gemini" else 0.5)
        else:
            failed += 1
            print("ÉCHEC :", key)
    print("\nTerminé : %d fichier(s) créé(s), %d échec(s)." % (done, failed))
    if failed:
        print("Relance la commande : les fichiers déjà faits sont sautés.")


if __name__ == "__main__":
    main()
