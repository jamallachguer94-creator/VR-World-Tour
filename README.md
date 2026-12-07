# VR World Tour

Projet Unity VR destiné à Meta Quest, avec un menu d'accueil et **sept emplacements d'expérience**.

## Organisation actuelle

- `MainMenu` : menu d'accueil à sept cartes.
- `Experience01` à `Experience06` : six expériences vidéo 360°.
- `Experience07` : emplacement `Coming Soon`, sans vidéo assignée pour l'instant.

Répartition prévue des six vidéos actuellement raccordées :

| Scène | Contenu |
|---|---|
| `Experience01` | NASA — Astronaut Training / Space Walk |
| `Experience02` | Luzern–Interlaken Express — Switzerland |
| `Experience03` | Virtual Plant Cell — 360° éducatif |
| `Experience04` | Earth 360 — NASA/JPL, Groenland et récifs coralliens |
| `Experience05` | SpongeBob — Krusty Krab |
| `Experience06` | Anıtkabir — visite panoramique 360° |
| `Experience07` | Coming Soon |

Le menu et le routeur prennent en charge sept expériences. Les outils Editor créent les scènes 06/07 à partir de la scène 05, mettent à jour le menu et ajoutent les entrées aux Build Settings. Les deux scènes doivent ensuite être vérifiées dans le Scene List du profil Meta Quest.

## Environnement

- Unity Editor : **6000.3.24f1**.
- Cible : Meta Quest / Android.
- XR : OpenXR et Meta XR All 210.0.0.
- Input System : 1.20.0.
- XR Management : 4.7.0.
- OpenXR : 1.16.1.

## Ouvrir le projet

1. Mettre à jour le dépôt avec GitHub Desktop.
2. Dans Unity Hub, choisir **Add > Add project from disk**.
3. Sélectionner le dossier `UnityProject`.
4. Ouvrir avec Unity **6000.3.24f1**.
5. Attendre l'import des packages, puis vérifier la Console.

## Outils Editor VR World Tour

Depuis le menu supérieur **VR World Tour** :

- **Create Experience06-07 and Update Seven-Experience Menu** : crée les deux scènes manquantes, actualise les sept cartes et le routeur.
- **Configure 360 Video Players in 6 Populated Scenes** : crée et assigne le lecteur, l'audio, la RenderTexture et le Skybox pour les six scènes vidéo.
- **Repair Audio Import for All 360 Videos** : active et vérifie l'import des pistes audio.
- **Audit Seven-Experience Project** : vérifie les scènes, les Build Settings, le menu, les composants Meta XR et les références vidéo/audio.
- **Install Meta XR Camera Rig + UI in All 8 Scenes** : outil de réparation XR si une scène n'a pas le rig ou son Canvas.

Exécuter d'abord la création des scènes 06/07, puis la configuration des six lecteurs vidéo. Le rapport d'audit aide à repérer ce qui reste incomplet.

## Médias 360°

Les fichiers vidéo lourds restent dans `Assets/VRWorldTour/Media/360Videos` et sont volontairement ignorés par Git. Chaque machine qui clone le dépôt doit y importer ses propres fichiers MP4/H.264.

Pour les trois scènes remplacées, utiliser ces noms de fichiers exacts après conversion en MP4/H.264 :
- `VirtualPlantCell360.mp4` → Experience03.
- `Earth360CallOfScience.mp4` → Experience04.
- `Anitkabir360.mp4` → Experience06.

Les sources et crédits/licences sont documentés dans [docs/VIDEO_CREDITS.md](docs/VIDEO_CREDITS.md). Les trois sources originales sont publiées en WebM VP9/Opus et doivent être converties pour suivre le format MP4/H.264 déjà utilisé par le projet. Ne pas forcer un redimensionnement ni modifier le 3D Layout sans vérifier l'image source.

## Préparation Android

Consulter [docs/ANDROID_BUILD_TEST.md](docs/ANDROID_BUILD_TEST.md) pour vérifier le profil Meta Quest, les huit scènes, IL2CPP/ARM64 et générer un APK de test.

Consulter [docs/PROJECT_STATUS.md](docs/PROJECT_STATUS.md) pour distinguer les éléments présents dans GitHub, les validations locales et les tâches qui restent.
