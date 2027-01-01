# Guide final (24 h) : terminer Solar Explorer VR

Ce guide suit l'ordre à respecter. Les durées sont indicatives. Les codes complets sont déjà dans ce kit : tu n'as qu'à copier les fichiers, lancer deux scripts et tester.

> Honnêteté : ces fichiers n'ont pas pu être lancés dans Unity chez moi (seulement vérifiés pour la syntaxe). Si une erreur rouge apparaît dans la Console d'Unity, copie le message complet : on le corrige.

## Ce que contient le kit

| Fichier | État | Rôle |
|---|---|---|
| `Assets/Scripts/SolarSystemManager.cs` | **MODIFIÉ** (remplace l'ancien) | Fiches, boutons, orbites, comparaison de 2 planètes avec texte, placement des 2 panneaux, voyage par la voix |
| `Assets/Scripts/AssistantController.cs` | NOUVEAU | Assistant Astra : guide vocal, narration, questions texte/voix/boutons, réponses locales |
| `Assets/Scripts/GeminiClient.cs` | NOUVEAU | Appels à l'IA Gemini : réponse à une question (texte ou audio) et synthèse vocale |
| `Assets/Scripts/VoiceRecorder.cs` | NOUVEAU | Micro du PC ou du casque, conversion en WAV |
| `Assets/Scripts/NarrationLibrary.cs` | NOUVEAU | Lit les textes `narration_fr.json` et les fichiers audio |
| `Assets/Scripts/SimpleRotator.cs` | NOUVEAU | Fait tourner le satellite, la station, la ceinture d'astéroïdes |
| `Assets/Editor/SolarExplorerBuilder.cs` | **MODIFIÉ** (remplace l'ancien) | Construit aussi le panneau Astra, les objets Blender et vérifie la narration/la clé |
| `Assets/Resources/narration_fr.json` | NOUVEAU | 18 textes : intro, choix, histoire et fiche de chaque planète |
| `Assets/StreamingAssets/ai_config.example.json` | NOUVEAU | Modèle du fichier de clé API |
| `tools/generate_narration.py` | NOUVEAU | Crée les 18 voix (moteur Gemini ou gratuit Edge) |
| `BlenderSources/make_extras.py` | NOUVEAU | Crée Satellite, Station, Asteroide (FBX) et des images de contrôle |
| `.gitignore` | **MODIFIÉ** | Ajoute la protection de la clé API |
| `README.md` | **MODIFIÉ** | README final du dépôt |
| `Rapport/p1/Partie-P1.md` | NOUVEAU | Brouillon de ta partie du rapport |

## Planning conseillé

| Heure | Étape |
|---|---|
| H0 à H1 | Phases 0, 1, 2 : fusionner, copier le kit, clé API |
| H1 à H2 | Phase 3 : voix de narration (le script tourne seul pendant que tu fais la phase 4) |
| H1 à H3 | Phase 4 : objets Blender |
| H3 à H4 | Phases 5 et 6 : construire la scène et tester |
| H4 à H5 | Phase 7 : envoyer sur GitHub (une première fois dès que ça marche, puis à la fin) |
| H5 à H8 | Phase 8 (casque, facultatif) |
| H8 à H20 | Phase 9 : rapport et vidéo |
| H20 à H24 | Marge, test de fraîcheur, dernier push |

Ordre des priorités si tu manques de temps : (1) scène complète avec textures, (2) objets Blender, (3) narration et guide vocal, (4) questions à l'IA, (5) build casque, (6) rapport et vidéo (toujours garder 4 h minimum).

---

## Phase 0 : préparer (10 min)

1. Sur GitHub (dépôt SolarExplorerRV) : onglet **Pull requests**.
   - Ouvre la PR **#7** (`p3/visibilite`) puis **Merge pull request**.
   - Ouvre la PR **#6** et clique **Close pull request** (son seul changement est déjà dans la #7).
2. Dans un terminal, dans le dossier du projet :
   ```
   git switch main
   git pull
   git switch -c p1/assistant-final
   ```
3. Ouvre le projet dans Unity (version 6000.6.0f1), attends l'import, regarde la Console (onglet en bas) : note s'il y a des erreurs rouges.

## Phase 1 : copier le kit (10 min)

1. Décompresse le zip du kit.
2. Copie **tout son contenu** à la racine du projet (à côté des dossiers `Assets`, `Packages`...). Accepte de **remplacer** les fichiers existants (SolarSystemManager.cs, SolarExplorerBuilder.cs, .gitignore, README.md).
3. Reviens dans Unity : il compile (barre de progression en bas à droite).
4. Regarde la Console : **aucune erreur rouge** ne doit rester. Sinon copie le message complet.
5. Le menu **Solar Explorer** doit avoir 2 commandes (1 - Construire, 2 - Vérifier).

## Phase 2 : clé API gratuite (10 min)

1. Va sur <https://aistudio.google.com/apikey>, connecte-toi avec un compte Google, clique **Create API key** (ou *Get API key*) et copie la clé.
2. Dans `Assets/StreamingAssets/`, **copie** `ai_config.example.json` et nomme la copie `ai_config.json`.
3. Ouvre `ai_config.json` et remplace `COLLE_TA_CLE_ICI` par ta clé (garde les guillemets).
4. Vérifie dans le terminal : `git status`. Le fichier `ai_config.json` **ne doit pas apparaître**. S'il apparaît, ne fais pas de commit et dis-le-moi.
5. Si plus tard une erreur 404 indique qu'un modèle n'existe plus : ouvre Google AI Studio, regarde les noms de modèles actuels (un modèle « flash » pour `chatModel` et un modèle « tts » pour `ttsModel`) et modifie ces deux lignes.

> Tout ce que tu dis au micro est envoyé à Google. Ne dis rien de personnel pendant les tests.

## Phase 3 : créer les voix de narration (20 min)

1. Installe Python 3 si besoin (python.org, coche « Add Python to PATH »). Vérifie : `python --version`.
2. Dans le dossier du projet :
   ```
   python tools/generate_narration.py
   ```
   Le script crée 18 fichiers dans `Assets/Resources/Narration/` (environ 10 minutes). Si certains échouent (quota, erreur temporaire), **relance la même commande** : les fichiers déjà faits sont sautés.
3. **Plan B gratuit sans clé** (si Gemini refuse la voix) :
   ```
   pip install edge-tts
   python tools/generate_narration.py --engine edge
   ```
4. Écoute 2 ou 3 fichiers pour vérifier la qualité. Pour refaire un fichier : `python tools/generate_narration.py --only intro --force`.
5. Dans Unity, attends l'import des fichiers audio.

## Phase 4 : objets Blender (45 min)

1. Installe **Blender 4.x** (blender.org) si ce n'est pas fait.
2. Lance le script des planètes (s'il n'a pas déjà été lancé par un camarade) : Blender > onglet **Scripting** > **Open** > `BlenderSources/make_models.py` > triangle **Run Script**. Il crée `Planete.fbx` et `Saturne.fbx`.
3. Lance ensuite `BlenderSources/make_extras.py` de la même façon : il crée `Satellite.fbx`, `Station.fbx`, `Asteroide.fbx` et 3 images `.png` de contrôle.
4. Les fichiers sont dans le dossier **SolarExplorer_Models sur ton Bureau**. Copie les 5 `.fbx` dans `Assets/Models` du projet. Copie les `.png` dans `Rapport/p2/` (captures pour le rapport).
5. Dans Blender, pour le rapport : fais des captures d'écran de la sphère, de son dépliage UV (onglet UV Editing), de l'anneau de Saturne et des 3 objets. Enregistre aussi le fichier `.blend` (File > Save As) dans `BlenderSources/`.
6. Si un script Blender affiche une erreur, copie le message complet (fenêtre *System Console* ou onglet Scripting) et envoie-le-moi. Plan B : modéliser à la main un satellite avec des cubes (Add > Mesh > Cube, touches G R S), l'exporter en FBX (Selected Objects + Apply Transform) sous le nom `Satellite.fbx`, avec des matériaux nommés Corps et Panneau.
7. Si une planète ou un objet est géant ou minuscule dans Unity : clique sur le FBX, dans l'Inspector règle **Scale Factor**.

## Phase 5 : construire la scène (15 min)

1. Menu **Solar Explorer > 2 - Vérifier le projet** : une fenêtre liste ce qui est présent (OK) ou absent. Tout doit être OK (sauf éventuellement les voix ou les FBX que tu n'as pas encore faits).
2. Menu **Solar Explorer > 1 - Construire la scène**. Si Unity propose d'importer TextMeshPro, clique Import puis relance.
3. Clique sur **Play**. Tu dois voir : le système solaire texturé, le panneau d'infos au centre, le panneau **Assistant Astra** à sa droite, le satellite autour de la Terre, la station, la ceinture d'astéroïdes entre Mars et Jupiter.

## Phase 6 : tester (45 min)

**Sans casque :** Window > Package Manager > *In Project* > **XR Interaction Toolkit** > onglet **Samples** > **Import** à côté de *XR Device Simulator*. Glisse son prefab dans la scène (pour tester seulement) et clique Play. Les touches s'affichent à l'écran.

Coche chaque test :

1. Pointer une planète + gâchette : la fiche s'affiche, le panneau est lisible.
2. Visiter : voyage jusqu'à la planète ; Vue générale : retour.
3. Orbites : les cercles disparaissent puis réapparaissent.
4. Choisir 2 planètes puis Comparer : 2 planètes apparaissent à leurs tailles relatives et le texte compare le diamètre, la distance et l'année. 2e clic : elles disparaissent.
5. Écouter la fiche : la voix lit la fiche de la planète choisie.
6. Guide vocal : OUI : Astra raconte l'histoire de l'espace puis propose de découvrir une planète.
7. Avec le guide actif, pointer Mars : l'histoire de Mars est racontée ; la musique baisse pendant que la voix parle.
8. Guide vocal : NON : plus rien ne se déclenche seul.
9. Question rapide (« Plus grande planète ? ») : une réponse s'affiche et est lue.
10. Question écrite (clavier du PC) : réponse affichée et lue si le guide est actif.
11. Parler (micro) : tu dis « emmène-moi sur Saturne », tu appuies sur Envoyer : Astra répond puis le voyage démarre.
12. Arrêter la voix : coupe le son immédiatement.
13. Sans clé API (renomme temporairement `ai_config.json`) : le projet fonctionne encore avec réponses locales et voix pré-enregistrées.
14. Aucune erreur rouge dans la Console pendant ces tests.

**Si le pointage ne marche pas** : dans la Hierarchy, sous XR Origin > Camera Offset, vérifie qu'une manette possède un *Near-Far Interactor* ou un *Ray Interactor*. Sinon envoie-moi une capture de la Hierarchy et de l'Inspector de la manette.

## Phase 7 : envoyer sur GitHub (15 min)

Dans le terminal, dans le dossier du projet :

```
git status
```
Relis la liste : tu dois voir des fichiers de `Assets/` (scripts, Resources, Models, Materials, Scenes...), `tools/`, `BlenderSources/`, `Rapport/`, `README.md`, `.gitignore`. Tu ne dois **pas** voir `ai_config.json`.

```
git add Assets ProjectSettings tools BlenderSources Rapport README.md .gitignore
git commit -m "Assistant Astra : guide vocal, narration, questions texte et voix, comparaison, objets Blender"
git push -u origin p1/assistant-final
```

Puis sur GitHub : **Compare & pull request > Create pull request > Merge pull request**. Ensuite :

```
git switch main
git pull
```

Vérifie sur GitHub que le dépôt contient bien les fichiers, que `ai_config.json` n'y est pas, et que les fichiers audio sont présents (marqués « Stored with Git LFS »).

> Si `git push` refuse un gros fichier : vérifie que `.gitattributes` existe et que tu as fait `git lfs install`. Si le quota LFS (1 Go par mois, gratuit) est dépassé, dis-le-moi : on réduit la taille des audios.

**Test de fraîcheur (à faire à la fin)** : clone le dépôt dans un nouveau dossier, ouvre-le avec Unity 6000.6.0f1, ajoute ton `ai_config.json`, ouvre la scène et lance Play.

## Phase 8 : casque Meta Quest (facultatif, 1 h 30 à 2 h)

À tenter seulement quand tout marche en Play.

1. Unity Hub > Installs > ta version > **Add modules** : *Android Build Support* avec OpenJDK et Android SDK.
2. **File > Build Profiles** > plateforme **Android** > **Switch Platform**. Ajoute la scène SolarSystem dans la liste.
3. **Edit > Project Settings > XR Plug-in Management** > onglet Android : coche **OpenXR**. Dans OpenXR : active le profil **Oculus Touch Controller** et la fonction **Meta Quest Support** (s'il manque, installe le paquet *Unity OpenXR: Meta* dans le Package Manager). Utilise **Project Validation** > *Fix All* si Unity en propose.
4. **Player Settings > Other Settings** : *Scripting Backend* = IL2CPP, architecture **ARM64**, *Internet Access* = **Require**, *Minimum API Level* = 29 ou plus.
5. Sur le casque : active le **mode développeur** (application Meta Horizon sur le téléphone), branche le casque en USB et accepte l'autorisation.
6. **Build And Run** (Build Profiles). Au premier clic sur Parler, le casque demande l'autorisation du micro : accepte.
7. La saisie au clavier n'est pas pratique dans le casque : utilise la **voix** et les **questions rapides**.
8. Sans build : tu peux aussi tester avec un câble **Meta Quest Link** (casque connecté au PC) et le bouton Play d'Unity.

## Phase 9 : rapport et vidéo

**Rapport** : rassemble les parties dans `Rapport/` : P1 (brouillon fourni), P2 (Blender : à écrire avec tes captures), P3 (déjà commencée), P4 (interface : tableau de tests à remplir avec tes tests de la phase 6). Complète la partie « Difficultés » avec de vrais problèmes rencontrés. Plan conseillé : introduction, architecture, Blender, textures et lumière, interface et interactions, assistant IA et voix, tests, difficultés, conclusion, annexes (crédits).

**Crédits** : ajoute dans `CREDITS.md` :
- Google Gemini API (assistant et voix), lien <https://ai.google.dev>, conditions d'utilisation de l'API ;
- le moteur de voix éventuellement utilisé (Edge TTS) ;
- tes objets Blender (créés par l'équipe).

**Vidéo (2 minutes)** : vue d'ensemble avec orbites, fiche d'une planète, voyage vers Saturne, comparaison Terre / Jupiter, guide vocal qui raconte l'histoire, question orale à Astra, retour vue générale, puis une phrase sur Blender et une sur Unity.

## Problèmes fréquents

| Problème | Solution |
|---|---|
| Erreur rouge après la copie du kit | Copie le message complet de la Console et envoie-le-moi |
| « HTTP 404 » dans le statut d'Astra | Nom de modèle changé : mets à jour `chatModel` / `ttsModel` dans `ai_config.json` |
| « HTTP 429 » | Trop de demandes : attends une minute et réessaie (quota gratuit) |
| « HTTP 400/403 » | Clé incorrecte ou non activée : recrée-la dans AI Studio |
| Astra répond mais ne parle pas | La voix en ligne n'est pas disponible : les narrations enregistrées parlent quand même ; relance `generate_narration.py` si des fichiers manquent |
| Le micro ne marche pas | Vérifie le micro par défaut de Windows ; sur casque, accepte la permission |
| Les planètes sont grises | Textures manquantes ou noms incorrects : menu 2 puis menu 1 |
| Un objet FBX est énorme | Règle Scale Factor dans l'Inspector du FBX |
| Mes changements ont disparu après le menu 1 | Normal : la scène est reconstruite. Modifie le code du robot, pas la scène |
