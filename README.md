# Solar_Explorer_RV

## Textures, lumière et son (Personne 3)

- **Textures** : 2K de Solar System Scope (CC BY 4.0, d'après la NASA), dans `Assets/Textures`. Le constructeur les applique par leur nom : ne jamais glisser une image directement sur un objet.
- **Lumière** : Soleil en lumière ponctuelle (intensité 1000), lumière ambiante 0,55, légère auto-illumination des planètes (`PlanetGlow` = 0,3), brouillard du modèle VR désactivé.
- **Effets** : halo du Soleil (Bloom, objet « Halo », à désactiver si un casque autonome manque de fluidité) et nuages de la Terre (sphère transparente `Nuages`).
- **Son** : `Assets/Audio/ambiance.mp3` joué en boucle (volume 0,4) par l'objet `Managers`.
- **Réglages** : en haut de `Assets/Editor/SolarExplorerBuilder.cs` (`PlanetGlow`, `SunGlow`), puis menu Solar Explorer → 1 - Construire la scène.
- **Crédits complets** : `CREDITS.md`. Détails : `Rapport/p3/Partie-P3.md`.
