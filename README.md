# VR World Tour

Projet Unity d'expérience VR composé d'un menu d'accueil et de **cinq scènes d'expérience personnalisables**.

## Organisation

- `MainMenu` : menu d'accueil.
- `Experience01` à `Experience05` : cinq emplacements indépendants. Le contenu de chaque scène sera choisi plus tard.

Chaque emplacement pourra accueillir, selon le choix final, une vidéo 360° ou un environnement 3D interactif. Aucun lieu, aucune vidéo et aucun scénario ne sont imposés à ce stade.

## Environnement du projet

- Unity Editor : **6000.3.24f1**.
- Cible prévue : Meta Quest / Android.
- Base XR : OpenXR.
- Packages : Meta XR All 210.0.0, Input System 1.20.0, XR Management 4.7.0 et OpenXR 1.16.1.

## Scènes déjà enregistrées

Les six scènes sont présentes dans `Assets/Scenes/` et inscrites dans `ProjectSettings/EditorBuildSettings.asset` :

- `MainMenu`
- `Experience01`
- `Experience02`
- `Experience03`
- `Experience04`
- `Experience05`

Les cinq scènes d'expérience sont des bases neutres : leur contenu et l'interface seront créés ensuite dans Unity Editor.

## Scripts disponibles

- `ExperienceSceneRouter.cs` : navigation entre les cinq scènes et retour au menu.
- `Video360ExperienceController.cs` : contrôleur optionnel pour les scènes qui utiliseront une vidéo 360°.

Le module Unity Video est activé dans le manifeste et le lock file. La compilation locale doit encore être vérifiée dans Unity.

## Démarrage

1. Cloner ou mettre à jour le dépôt avec GitHub Desktop.
2. Dans Unity Hub, choisir **Add > Add project from disk**.
3. Sélectionner le dossier local `UnityProject`.
4. Ouvrir avec Unity **6000.3.24f1**.
5. Laisser Unity résoudre les packages puis vérifier la Console.

## Médias 360°

- Pour les scènes qui utiliseront une vidéo, privilégier un fichier MP4 avec vidéo H.264 pour le premier test.
- Tester chaque vidéo dans Unity Editor puis sur Android/Quest.
- Les vidéos volumineuses restent en local et ne sont pas poussées dans Git.
- Conserver les informations de source et de licence des médias.

## Suivi

Consulter [docs/PROJECT_STATUS.md](docs/PROJECT_STATUS.md) pour voir ce qui est déjà dans le dépôt, ce qui doit encore être testé et les prochaines étapes.


## Premier APK Meta Quest

Consulter [docs/ANDROID_BUILD_TEST.md](docs/ANDROID_BUILD_TEST.md) pour préparer Android Build Support, vérifier OpenXR, puis générer un APK de test.
