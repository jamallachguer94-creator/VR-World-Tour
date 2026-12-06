# VR World Tour

Projet Unity d'expérience VR composé d'un menu d'accueil et de **cinq scènes d'expérience personnalisables**.

## Organisation prévue

- `MainMenu` : menu d'accueil.
- `Experience01` à `Experience05` : cinq emplacements indépendants. Le contenu de chaque scène sera choisi plus tard.

Chaque emplacement pourra accueillir, selon le choix final, une vidéo 360° ou un environnement 3D interactif. Aucun lieu, aucune vidéo et aucun scénario ne sont imposés à ce stade.

## Environnement du projet

- Unity Editor : **6000.3.24f1** (version inscrite dans `ProjectSettings/ProjectVersion.txt`).
- Cible prévue : Meta Quest / Android.
- Base XR : OpenXR.
- Packages présents : Meta XR All 210.0.0, Input System 1.20.0, XR Management 4.7.0 et OpenXR 1.16.1.

## Démarrage

1. Cloner le dépôt avec GitHub Desktop.
2. Dans Unity Hub, choisir **Add > Add project from disk**.
3. Sélectionner le dossier local `UnityProject`.
4. Ouvrir avec Unity **6000.3.24f1**.
5. Vérifier l'import des packages et l'absence d'erreurs de compilation avant de continuer.

## Scènes

La scène `MainMenu` existe déjà dans `Assets/Scenes/MainMenu.unity`. Les cinq scènes d'expérience à créer sont :

- `Experience01`
- `Experience02`
- `Experience03`
- `Experience04`
- `Experience05`

Les six scènes doivent être ajoutées au Build Profile actif depuis Unity Editor après leur création.

## Médias 360°

- Pour les scènes qui utiliseront une vidéo, privilégier un fichier MP4 avec vidéo H.264 pour le premier test.
- Tester chaque vidéo dans Unity Editor puis sur Android/Quest.
- Les vidéos volumineuses restent en local et ne sont pas poussées dans Git.
- Conserver les informations de source et de licence des médias.

## État actuel

Le dépôt contient le projet Unity, la scène MainMenu déjà sauvegardée, un routeur générique vers cinq scènes d'expérience et un contrôleur optionnel de lecture 360°. Les cinq scènes d'expérience et leur contenu restent à créer et à choisir.
