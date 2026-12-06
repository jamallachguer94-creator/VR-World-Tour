# VR World Tour

Projet d'expérience VR immersive construit avec Unity pour une visite guidée entre plusieurs destinations et une scène 3D interactive.

## Parcours prévu

1. **NASA – Space Walk (360°)** : première vidéo immersive.
2. **New York (360°)** : deuxième vidéo immersive.
3. **Interactive 3D World** : scène 3D développée avec le collaborateur du projet.

Les boutons **Previous**, **Play / Pause** et **Next** pilotent les vidéos. Le dernier bouton **Next** ouvre la scène interactive.

> Une vidéo 360° permet de regarder autour de soi en tournant la tête, mais ne permet pas de marcher librement dans la vidéo. Le déplacement libre sera disponible dans la scène 3D interactive.

## Environnement cible

- Unity Editor : **6000.3.10f1** (version utilisée pour démarrer le projet).
- Cible VR : **Meta Quest / Android**.
- Runtime XR : **OpenXR**.
- Tests sans casque : **Meta XR Simulator** autonome.
- Contrôle : casque et contrôleurs simulés pendant le développement.

Les versions exactes des packages Unity seront choisies et vérifiées dans l'éditeur avant de les figer dans le dépôt.

## Architecture Unity visée

```text
Assets/
└── VRWorldTour/
    ├── Scenes/
    │   ├── MainMenu.unity
    │   ├── VideoJourney.unity
    │   └── InteractiveExperience.unity
    ├── Scripts/
    ├── Prefabs/
    ├── Materials/
    ├── UI/
    └── Media/
        └── 360Videos/
```

Cette structure décrit la cible. Les scènes Unity seront créées et testées dans l'éditeur avant d'être ajoutées au dépôt.

## Médias 360°

- Préférer **MP4 avec vidéo H.264** pour la compatibilité et le décodage matériel sur les appareils cibles.
- Vérifier chaque fichier dans Unity Editor puis sur la cible Android/Quest.
- Ne pas pousser les vidéos volumineuses dans Git. Conserver les médias localement ou utiliser un stockage adapté avec les autorisations nécessaires.
- Garder les fichiers source et leurs informations de licence.

## Démarrage

1. Cloner ce dépôt avec GitHub Desktop.
2. Créer le projet Unity avec **Unity 6000.3.10f1** dans le dossier local du dépôt.
3. Installer les modules Android nécessaires depuis Unity Hub si ce n'est pas déjà fait.
4. Configurer OpenXR pour la cible Quest en suivant le guide officiel Meta.
5. Tester le démarrage XR avec Meta XR Simulator avant d'ajouter les scènes et les interactions.

Consulter [docs/PROJECT_PLAN.md](docs/PROJECT_PLAN.md) pour les étapes détaillées.

## État du projet

Le dépôt contient actuellement le socle documentaire. Les scènes, scripts et packages seront ajoutés progressivement après validation de chaque étape dans Unity.
