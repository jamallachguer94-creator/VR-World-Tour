# VR World Tour

Projet Unity VR destiné à Meta Quest, avec **six expériences vidéo 360° et une expérience Backrooms interactive** et un menu principal.

## Les sept expériences

| Scène | Vidéo |
|---|---|
| `Experience01` | NASA — Astronaut Training / Space Walk |
| `Experience02` | Luzern–Interlaken Express — Switzerland |
| `Experience03` | THE BACKROOMS — labyrinthe VR interactif |
| `Experience04` | BBC — Spacewalk |
| `Experience05` | SpongeBob — Take a 360° VR Tour of the Krusty Krab |
| `Experience06` | Granny VR 360 |
| `Experience07` | Anıtkabir 360° Panorama |

Six scènes d'expérience utilisent des MP4 locaux ; Experience03 est une expérience VR interactive sans vidéo. `Experience07` n'est plus un emplacement Coming Soon : l'outil de création restaure aussi son objet vidéo si une ancienne copie locale l'avait supprimé.

## Métadonnées vidéo communiquées

Ces informations sont relevées dans l'onglet **Propriétés > Détails** de Windows. Elles décrivent les fichiers source ; vérifier les valeurs finales exposées par Unity après import.

| Scène | Résolution | FPS | Durée | Débit vidéo | Débit total | Audio |
|---|---:|---:|---:|---:|---:|---|
| Experience01 — NASA | 3840×2048 | 30 | 2:56 | 11891 kbps | 12051 kbps | 159 kbps, stéréo, 44.1 kHz |
| Experience02 — Swiss Train | 3840×2160 | 59.94 | 2:58 | 18232 kbps | 18393 kbps | 160 kbps, stéréo, 48 kHz |
| Experience03 — It | 1920×1080 | 30 | 4:33 | 2203 kbps | 2362 kbps | 159 kbps, stéréo, 44.1 kHz |
| Experience04 — BBC | 3840×1920 | 29.97 | 6:23 | 3562 kbps | 3723 kbps | 161 kbps, stéréo, 48 kHz |
| Experience05 — Krusty Krab | 1920×1080 | 24 | 5:16 | 578 kbps | 706 kbps | 128 kbps, stéréo, 44.1 kHz |
| Experience06 — Granny | 3840×2048 | 24 | 3:30 | 10254 kbps | 10379 kbps | 125 kbps, stéréo, 48 kHz |
| Experience07 — Anıtkabir | 3840×2048 | 25 | 4:41 | 15197 kbps | 15321 kbps | 123 kbps, stéréo, 48 kHz |

Les captures Windows ne donnent pas le codec vidéo exact ni le layout stéréoscopique. Ne pas déduire Mono/SBS/Over Under à partir du seul ratio d'image. L'outil crée une RenderTexture à la taille native du VideoClip, plafonnée à 4096 pixels sur le côté le plus long ; il n'étire pas le fichier source.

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

- **Create Experience06-07 and Update Seven-Experience Menu** : crée ou répare les scènes 06/07 sans charger plusieurs OVRCameraRig en même temps, veille à ce qu'elles conservent un VideoPlayer et un AudioSource, synchronise les sept routeurs et reconstruit les cartes.
- **Repair Audio Import for 6 Project Videos** : active et vérifie l'import des pistes audio.
- **Configure 360 Video Players in 6 Video Scenes** : assigne les six VideoClips, AudioSources, RenderTextures et Skybox Materials en fonction des dimensions réellement importées.
- **Audit Seven-Experience Project** : vérifie les six vidéos, les scènes, le menu, le routage, les composants Meta XR et la scène Backrooms.
- **Create 3D Portal Hub** : remplace les sept cartes du menu par un auditorium fermé avec un dôme LED animé, sept portails, des plaques descriptives, des effets d'énergie colorés et un déplacement au joystick. Le modèle Ancient Portal Frame de Sketchfab est ajusté automatiquement au sol et à une hauteur cible.

Pour créer le hub, importer le modèle GLB, créer un prefab Unity puis suivre [docs/PORTAL_HUB_SETUP.md](docs/PORTAL_HUB_SETUP.md). Aucun téléchargement d'environnement supplémentaire n'est nécessaire : la salle, le toit animé, la texture et les matériaux sont générés dans Unity.

Ordre conseillé : créer/réparer les scènes 06/07 → vérifier l'import audio des six vidéos → configurer les six lecteurs → lancer l'audit → créer le hub 3D → lancer Replace Experience03 With Backrooms → tester les sept scènes et les interactions sur Meta XR Simulator puis sur casque.

## Médias 360°

Les fichiers vidéo restent dans `Assets/VRWorldTour/Media/360Videos` et sont volontairement ignorés par Git. Chaque MP4 doit être présent localement dans ce dossier. Experience03 n'a plus de MP4 associé. Le script identifie les clips par les noms de fichiers ou leurs identifiants présents dans les noms.

Ne pas recadrer ni étirer les vidéos pour leur imposer un ratio 2:1. Experience03 a été convertie en تجربة Backrooms تفاعلية وتستعمل حركة الجلوس والـsnap turning والوحوش المراقبة والباب الذي يعيد اللاعب إلى الـHub.

## Préparation Android

Consulter [docs/ANDROID_BUILD_TEST.md](docs/ANDROID_BUILD_TEST.md) pour vérifier le profil Meta Quest, les huit scènes, IL2CPP/ARM64 et générer un APK de test.

Consulter [docs/PROJECT_STATUS.md](docs/PROJECT_STATUS.md) pour distinguer les changements versionnés, les vérifications locales et les tâches restantes.


## Experience03 — THE BACKROOMS

Experience03 is now a seated first-person VR maze for Meta Quest 3, not a 360 video. Pull the project branch, allow Unity to compile, then run **VR World Tour > Replace Experience03 With Backrooms** once. The tool replaces old video/environment content while preserving the existing OVRCameraRig, tracked controller/hand visuals, router and Meta ray UI infrastructure.

Controls: left thumbstick moves, right thumbstick snap-turns, headset tracking controls looking, and the right controller A button activates BACK near the exit. In Editor Play Mode use WASD, hold right mouse button to look, and press E near the exit. The watchers do not chase or attack; they only look toward the player.

See [docs/BACKROOMS_EXPERIENCE03.md](docs/BACKROOMS_EXPERIENCE03.md) for the complete setup and validation sequence.
