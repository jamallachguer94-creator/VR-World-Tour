# Scripts

## ExperienceSceneRouter.cs

Gère les transitions entre le menu et les cinq scènes d'expérience. Dans l'Inspector, renseigner les noms exacts des scènes puis relier les boutons :
- `OpenExperience01` à `OpenExperience05` pour les cinq expériences ;
- `ReturnToMainMenu` pour revenir au menu.

Toutes les scènes doivent être présentes dans le Build Profile actif. Le routeur affiche une erreur claire si une scène n'y figure pas.

## Video360ExperienceController.cs

Contrôleur optionnel pour une scène qui utilise une vidéo 360°. Il fonctionne avec les composants intégrés `VideoPlayer`, `VideoClip`, `RenderTexture` et un matériau panoramique configuré avec le shader `Skybox/Panoramic`. Les boutons peuvent appeler ses méthodes publiques `Play`, `Pause`, `TogglePlayback` et `StopPlayback`.

Ne pas ajouter ce contrôleur aux scènes 3D qui n'utilisent pas de vidéo.
