# Décisions techniques

Ce document note les choix de départ et les points qui doivent être vérifiés dans Unity.

## Unity

- Version relevée dans le projet : Unity Editor `6000.3.24f1`.
- Le projet Unity est situé dans `UnityProject/`.
- Le manifeste contient Meta XR All `210.0.0`, Input System `1.20.0`, XR Management `4.7.0` et OpenXR `1.16.1`.
- Ne pas modifier les versions des packages sans vérifier leur compatibilité avec le projet existant.

## Organisation

- Une scène de navigation : `Assets/Scenes/MainMenu.unity` (déjà présente).
- Cinq scènes d'expérience : `Experience01` à `Experience05` (à créer).
- Le contenu des cinq expériences sera choisi plus tard.
- Les scènes Unity doivent être créées et sauvegardées par Unity Editor, pas écrites manuellement en YAML.

## XR et Meta Quest

- Chemin XR prévu : **Unity OpenXR**.
- Vérifier la configuration Android et OpenXR dans l'éditeur avec les packages actuellement installés.
- Meta XR Simulator est utilisé comme runtime autonome de simulation sur l'ordinateur.
- Pour les interactions, choisir une seule méthode après le premier test XR. Ne pas mélanger OVR Rig, Unity XR Interaction Toolkit et plusieurs modules de Canvas sans raison.

## Vidéo 360° (optionnelle)

- Le projet comprend un contrôleur générique basé sur Unity Video Player.
- Une scène vidéo doit fournir un VideoClip, une RenderTexture et un matériau panoramique 360° configuré dans l'Inspector.
- Préférer MP4/H.264 pour le premier test sur Android/Quest.
- Un fichier qui fonctionne dans Windows Editor doit quand même être vérifié sur Android : le décodage dépend des codecs disponibles sur l'appareil.
- Les scènes 3D interactives n'ont pas besoin du contrôleur vidéo.

## Médias et Git

- Les vidéos complètes sont stockées localement et ignorées par Git.
- Le dépôt conserve les instructions d'importation et les informations de source/licence.
- Les scripts, scènes, paramètres Unity et petits assets du projet sont suivis dans Git.

## Références officielles

- [Meta — Setting Up Interaction SDK](https://developers.meta.com/vr/documentation/unity/unity-isdk-setup/)
- [Meta — Simulate a VR Environment with Meta XR Simulator](https://developers.meta.com/vr/documentation/unity/unity-simulate-xrsim/)
- [Meta — Get Started with Meta XR Simulator](https://developers.meta.com/vr/documentation/unity/get-started-with-meta-xr-simulator/)
- [Unity — Video file compatibility with target platforms](https://docs.unity3d.com/Manual/video-sources-compatibility-target-platforms.html)
- [Unity — Video transcoding](https://docs.unity3d.com/Manual/video-transcoding.html)


## Android / Meta Quest — état du dépôt

- Le projet utilise UnityPlayerGameActivity comme activité Android unique. Ne pas ajouter une Activity supplémentaire.
- Le manifeste Android inclut l'intent launcher et la catégorie VR de Meta.
- L'identifiant de paquet est encore le modèle Unity com.DefaultCompany.UnityProject. Le nom d'affichage est VR WORLD TOUR. Confirmer l'identifiant final avant diffusion/publication.
- Android est configuré pour ARM64.
- L'asset XRGeneralSettingsPerBuildTarget associe le loader OpenXR à Android.
- Dans les paramètres OpenXR Android versionnés, Oculus Touch Controller Profile, Meta XR Feature et Meta XR Foveation sont activés.
- Un premier APK de test peut utiliser la signature Debug. Une clé personnalisée (keystore) sera requise pour les versions de publication, pas pour le test local.

Pour le processus de premier APK, consulter docs/ANDROID_BUILD_TEST.md.


## Build profile Meta Quest — confirmation locale

- L'utilisateur a confirmé avoir sélectionné le profil Meta Quest avec Switch Platform.
- Les six scènes sont visibles dans la Scene List du Build Profile.
- Unity Hub affiche Android Build Support, Android SDK & NDK Tools et OpenJDK comme installés pour 6000.3.24f1.
- Le Meta XR Project Setup Tool n'affiche plus le Required issue précédemment observé.
- Le profil Meta Quest préconfigure par défaut IL2CPP et ARM64 selon la documentation de Unity ; vérifier ces valeurs dans le profil Meta Quest actif avant le premier APK.
- La recommandation Target API 34 affichée par Meta concerne l'envoi au Meta Quest Store ; elle ne doit pas être appliquée aveuglément pour le seul test local.
