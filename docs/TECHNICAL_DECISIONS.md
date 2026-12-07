# Décisions techniques — VR World Tour

## Version et packages

- Unity Editor : `6000.3.24f1`.
- Meta XR All : `210.0.0`.
- Input System : `1.20.0`.
- XR Management : `4.7.0`.
- OpenXR : `1.16.1`.
- Ne pas modifier les versions sans vérifier la compatibilité avec le projet existant.

## Organisation

- `MainMenu` contient sept cartes.
- `Experience01` à `Experience06` sont les six emplacements vidéo.
- `Experience07` reste un emplacement `Coming Soon` sans VideoPlayer.
- Les scènes 06/07 sont créées dans Unity Editor depuis la scène 05 configurée, afin de préserver les objets Meta XR existants.

## XR / Meta Quest

- Chemin XR : Unity OpenXR et Meta XR Interaction SDK.
- Garder un seul `OVRCameraRig`, un EventSystem et un PointableCanvasModule par scène.
- Le helper Canvas `Surface` est une dépendance de l'interaction ray et doit être conservé lors de toute reconstruction du menu.
- Le routeur est persistant pendant les transitions ; les scènes d'expérience contiennent un routeur de secours qui se détruit si l'instance persistante existe déjà.
- Android utilise `UnityPlayerGameActivity` comme activité unique. Ne pas ajouter de deuxième Activity.

## Vidéo 360° et audio

- Les six scènes vidéo utilisent Unity VideoPlayer, VideoClip, RenderTexture, un matériau `Skybox/Panoramic` et un AudioSource 2D.
- Préférer MP4/H.264 pour les tests Android/Quest.
- La présence d'une piste audio importée doit être vérifiée dans le VideoClip, pas seulement dans le fichier source.
- Le mapping/panorama est spécifique au format du média. Ne pas imposer 2:1 ou 360° à une source sans identifier sa projection.
- Experience03 (3840×1080) a un ratio non standard pour un mono equirectangular 360° ; sa projection reste à identifier.
- Experience04 (3840×1920) a un ratio 2:1, mais la projection doit tout de même être vérifiée.
- L'exposition Skybox est actuellement définie à 0.5 pour réduire la luminosité excessive.

## Git et médias

- Les gros MP4 du dossier `Assets/VRWorldTour/Media/360Videos` sont ignorés par Git.
- Garder les fichiers vidéo locaux ; committer les scènes, scripts, paramètres et petits assets.
- Conserver séparément les sources et licences des médias.

## Android

- AndroidMinSdkVersion versionné : 32.
- AndroidTargetSdkVersion : automatique dans les paramètres versionnés.
- ARM64 : configuré.
- Package identifier actuel : `com.DefaultCompany.VRWORLDTOUR`, temporaire.
- IL2CPP et Scene List du profil Meta Quest doivent être vérifiés dans l'éditeur avant le premier APK.
