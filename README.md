# Solar Explorer VR

Application éducative de **réalité virtuelle** (Unity 6 + Blender) pour explorer le système solaire : on observe le Soleil et les 8 planètes, on pointe une planète avec la manette pour lire sa fiche, on voyage jusqu'à elle, on affiche les orbites, on compare deux planètes, et un **assistant vocal (Astra)** raconte l'histoire de l'espace et répond aux questions, à l'écrit ou à l'oral.

- **Version d'Unity : 6000.6.0f1** (Unity 6, modèle VR, URP, XR Interaction Toolkit 3.x, OpenXR)
- **Blender** 4.x (modélisation des objets 3D)

## Fonctionnalités

| Fonctionnalité | Description |
|---|---|
| Système solaire animé | Soleil, 8 planètes texturées, nuages de la Terre, halo du Soleil, anneaux de Saturne, cercles d'orbites (affichables / masquables) |
| Déplacement en VR | Vol libre au joystick (casque + manettes) et voyage guidé vers une planète (bouton Visiter), retour à la vue générale |
| Fiches scientifiques | Pointer une planète ouvre sa fiche (diamètre, distance au Soleil, révolution, fait marquant) |
| Narration audio | Bouton « Écouter la fiche » : la fiche est lue à voix haute |
| Comparaison | L'utilisateur choisit deux planètes : elles apparaissent côte à côte à leurs tailles relatives, avec un texte de comparaison |
| Guide vocal (optionnel) | Interrupteur « Guide vocal OUI / NON » : raconte l'histoire de l'espace, propose de découvrir une planète, puis raconte l'histoire de la planète choisie |
| Assistant IA | Questions par texte, par la voix (micro) ou par boutons rapides ; l'IA répond (et parle) ; « emmène-moi sur Mars » déclenche le voyage |
| Objets Blender | Planète, Saturne et anneaux, satellite, station spatiale, ceinture d'astéroïdes |

## Installation (5 minutes)

1. Installer **Git** + **Git LFS** (`git lfs install`), **Unity Hub** et **Unity 6000.6.0f1**.
2. `git clone https://github.com/aya-aitelcadi/SolarExplorerRV.git`
3. Unity Hub > *Add > Add project from disk* > choisir le dossier (la première ouverture est longue).
4. Ouvrir `Assets/Scenes/SolarSystem.unity` et cliquer sur **Play**.

## Activer l'assistant IA (facultatif)

Sans clé, le projet fonctionne : les narrations enregistrées et les réponses locales restent disponibles.
Pour l'IA en ligne :

1. Créer une clé gratuite sur <https://aistudio.google.com/apikey>.
2. Dans `Assets/StreamingAssets/`, copier `ai_config.example.json` en `ai_config.json` et remplacer `COLLE_TA_CLE_ICI` par la clé. **Ce fichier est ignoré par Git : ne jamais l'envoyer sur GitHub.**
3. Si Google a renommé un modèle (erreur 404), mettre à jour `chatModel` / `ttsModel` dans ce fichier (liste des modèles dans Google AI Studio).

## Générer les voix de narration

```
python tools/generate_narration.py              # voix Gemini (utilise la clé)
python tools/generate_narration.py --engine edge  # voix gratuites, sans clé (pip install edge-tts)
```

Les fichiers audio sont créés dans `Assets/Resources/Narration/` (18 fichiers). Textes modifiables dans `Assets/Resources/narration_fr.json`.

## Structure du projet

```
Assets/
├── Scripts/    PlanetInfo, PlanetMotion, TravelManager, SolarSystemManager,
│               AssistantController, GeminiClient, VoiceRecorder, NarrationLibrary, SimpleRotator
├── Editor/     SolarExplorerBuilder.cs : construit toute la scène (menu Solar Explorer)
├── Models/     modèles FBX créés avec Blender
├── Textures/   textures 2K des planètes (Solar System Scope, CC BY 4.0)
├── Resources/  narration_fr.json + Narration/*.wav (voix)
├── StreamingAssets/ ai_config.example.json
└── Scenes/SolarSystem.unity
BlenderSources/   make_models.py, make_extras.py, fichiers .blend
tools/            generate_narration.py
Rapport/          parties du rapport (une par personne) et captures
```

**Reconstruire la scène :** menu *Solar Explorer > 1 - Construire la scène* (détruit et recrée la scène à partir du code). Vérification : menu *2 - Vérifier le projet*.

## Utilisation (VR)

- **Pointer + gâchette** : choisir une planète (fiche + éventuellement son histoire si le guide vocal est activé).
- **Joystick gauche** : voler dans la direction du regard.
- **Panneau central** : Visiter, Vue générale, Orbites, Comparer.
- **Panneau de droite (Astra)** : Guide vocal, Parler (micro), question écrite, questions rapides, Écouter la fiche, Arrêter la voix.

## Crédits

Voir [CREDITS.md](CREDITS.md).
