# Décisions techniques

Ce document note les choix de départ et les points qui doivent être vérifiés dans Unity.

## Unity

- Version de travail : Unity Editor `6000.3.10f1`.
- Le projet Unity sera situé dans `UnityProject/` pour séparer les documents du projet Unity.
- Les packages seront ajoutés depuis Package Manager et leurs versions seront conservées dans `UnityProject/Packages/manifest.json` après validation.

## XR et Meta Quest

- Le chemin XR retenu est **Unity OpenXR**.
- La documentation Meta actuelle indique Unity 6000.0.66f2 ou ultérieur pour son flux de configuration OpenXR : notre version de travail est plus récente.
- Meta XR Simulator est utilisé comme runtime autonome de simulation sur l'ordinateur. Ne pas ajouter l'ancien package `com.meta.xr.simulator` au nouveau projet.
- Pour les interactions, choisir une seule méthode après le premier test XR. Ne pas mélanger OVR rig, Unity XR Interaction Toolkit et plusieurs modules de Canvas sans raison.

## Vidéo 360°

- Utiliser Unity Video Player pour le prototype.
- Utiliser un rendu panoramique 360° adapté au format de la vidéo.
- Préférer MP4/H.264 pour le premier test sur Android/Quest.
- Un fichier qui fonctionne dans Windows Editor doit quand même être vérifié sur Android : le décodage dépend des codecs disponibles sur l'appareil.
- Ne pas figer la résolution/qualité avant d'avoir mesuré le résultat dans le casque cible.

## Médias et Git

- Les vidéos complètes sont stockées localement hors du suivi Git par défaut.
- Le dépôt conserve les noms attendus, les consignes d'importation et les informations de source/licence.
- Les scripts, scènes, paramètres Unity et petits assets du projet sont suivis dans Git.

## Références officielles

- [Meta — Setting Up Interaction SDK](https://developers.meta.com/vr/documentation/unity/unity-isdk-setup/)
- [Meta — Simulate a VR Environment with Meta XR Simulator](https://developers.meta.com/vr/documentation/unity/unity-simulate-xrsim/)
- [Meta — Get Started with Meta XR Simulator](https://developers.meta.com/vr/documentation/unity/get-started-with-meta-xr-simulator/)
- [Unity — Video file compatibility with target platforms](https://docs.unity3d.com/Manual/video-sources-compatibility-target-platforms.html)
- [Unity — Video transcoding](https://docs.unity3d.com/Manual/video-transcoding.html)
