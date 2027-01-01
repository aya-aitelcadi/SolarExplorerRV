# Partie P1 : architecture, Git, intégration et assistant

> Brouillon à relire et à compléter avec tes captures d'écran (dossier Rapport/p1/).

## 1. Architecture du projet
- Unity 6 (6000.6.0f1), modèle VR, rendu URP, XR Interaction Toolkit (rayons de pointage, interface en monde 3D), OpenXR.
- Une scène unique (`SolarSystem.unity`) construite automatiquement par `SolarExplorerBuilder.cs` : cela garantit que toute l'équipe obtient exactement la même scène, et permet de reconstruire le projet en un clic.
- Scripts : `PlanetInfo` (données d'une planète), `PlanetMotion` (rotation et orbite), `TravelManager` (voyage et vol libre), `SolarSystemManager` (fiches, boutons, comparaison), `AssistantController` (assistant), `GeminiClient` (API Google), `VoiceRecorder` (micro), `NarrationLibrary` (textes et voix), `SimpleRotator` (satellite, astéroïdes).
- Schéma : l'utilisateur pointe une planète, `PlanetInfo.OnSelected` prévient `SolarSystemManager`, qui affiche la fiche et prévient `AssistantController`, qui raconte l'histoire si le guide vocal est activé.

## 2. Travail en équipe avec Git
- Dépôt GitHub privé, branches par personne (p2/blender, p3/textures, p4/interface...), pull requests relues et fusionnées par la Personne 1.
- Git LFS pour les fichiers lourds (textures, modèles 3D, sons).
- Règle : seule la Personne 1 envoie la scène (elle est régénérée à chaque lancement du robot constructeur, ce qui provoquerait des conflits).
- La clé API n'est jamais envoyée sur GitHub (`.gitignore`).

## 3. L'assistant Astra
- **Guide vocal** (interrupteur) : introduction sur l'histoire de l'espace, proposition de découvrir une planète, histoire de chaque planète choisie.
- **Narration** : 18 textes (`narration_fr.json`) transformés en voix par `tools/generate_narration.py` ; les fichiers audio sont inclus dans le projet, donc la narration marche hors ligne.
- **Questions** : texte, voix (micro envoyé à l'IA Gemini qui transcrit et répond) ou boutons rapides. La réponse est affichée et lue à voix haute. Sans clé API ou sans internet, des réponses locales prennent le relais.
- **Commande vocale** : l'IA peut renvoyer un marqueur `[[VISITE:Mars]]` qui déclenche le voyage vers la planète.
- Choix de conception : voix pré-enregistrées pour la narration (fiable et gratuite en usage) et IA en ligne seulement pour les questions libres.

## 4. Difficultés rencontrées et solutions
(À compléter : au moins 3 problèmes réels et comment vous les avez résolus : gravité du joueur VR, brouillard du modèle VR, scène régénérée et conflits Git...)

## 5. Limites et améliorations possibles
- Saisie de texte au clavier non confortable en VR : la voix et les boutons rapides compensent.
- Clé API intégrée à l'application : acceptable pour un projet scolaire, à remplacer par un serveur intermédiaire pour une vraie diffusion.
