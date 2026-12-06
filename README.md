# VR World Tour

Projet Unity d'expérience VR immersive pour un parcours guidé entre plusieurs destinations et une scène 3D interactive.

## Parcours prévu

1. **NASA – Space Walk (360°)** : première vidéo immersive.
2. **New York (360°)** : deuxième vidéo immersive.
3. **Interactive 3D World** : scène 3D développée avec le collaborateur du projet.

Les boutons **Previous**, **Play / Pause** et **Next** pilotent les vidéos. Le dernier bouton **Next** ouvre la scène interactive.

> Une vidéo 360° permet de regarder autour de soi en tournant la tête, mais ne permet pas de marcher librement dans la vidéo. Le déplacement libre sera disponible dans la scène 3D interactive.

## Environnement cible

- Unity Editor : **6000.3.10f1**.
- Cible VR : **Meta Quest / Android**.
- Runtime XR : **OpenXR**.
- Tests sans casque : **Meta XR Simulator** autonome.

Les versions exactes des packages XR seront ajoutées et vérifiées dans Unity avant d'être figées dans le dépôt.

## Structure du dépôt

```text
VR-World-Tour/
├── docs/
└── UnityProject/          <- ouvrir ce dossier dans Unity Hub
    ├── Assets/
    │   └── VRWorldTour/
    │       ├── Scenes/
    │       ├── Scripts/
    │       ├── Prefabs/
    │       ├── Materials/
    │       ├── UI/
    │       └── Media/
    │           └── 360Videos/
    ├── Packages/
    └── ProjectSettings/
```

## Médias 360°

- Préférer **MP4 avec vidéo H.264** pour la compatibilité et le décodage matériel sur les appareils cibles.
- Vérifier chaque fichier dans Unity Editor puis sur la cible Android/Quest.
- Ne pas pousser les vidéos volumineuses dans Git. Le dossier local des vidéos est ignoré par Git, sauf son fichier README.
- Garder les fichiers source et leurs informations de licence.

## Démarrage

1. Cloner ce dépôt avec GitHub Desktop.
2. Dans Unity Hub, choisir **Add > Add project from disk** et sélectionner le dossier local `UnityProject`.
3. Ouvrir avec Unity **6000.3.10f1**.
4. Installer les modules Android nécessaires depuis Unity Hub si ce n'est pas déjà fait.
5. Configurer OpenXR pour la cible Quest en suivant le guide officiel Meta.
6. Tester le démarrage XR avec Meta XR Simulator avant d'ajouter les scènes et les interactions.

Consulter [docs/PROJECT_PLAN.md](docs/PROJECT_PLAN.md) et [docs/TECHNICAL_DECISIONS.md](docs/TECHNICAL_DECISIONS.md).

## État du projet

Le dépôt contient le squelette Unity et les règles de départ. Les scènes, scripts et packages XR seront ajoutés progressivement après validation de chaque étape dans Unity.
