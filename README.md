# VR World Tour

Projet Unity VR destiné à Meta Quest, avec **sept expériences vidéo 360°** et un menu principal.

## Les sept expériences

| Scène | Vidéo |
|---|---|
| `Experience01` | NASA — Astronaut Training / Space Walk |
| `Experience02` | Luzern–Interlaken Express — Switzerland |
| `Experience03` | It — 360° |
| `Experience04` | BBC — Spacewalk |
| `Experience05` | SpongeBob — Take a 360° VR Tour of the Krusty Krab |
| `Experience06` | Granny VR 360 |
| `Experience07` | Anıtkabir 360° Panorama |

Les sept scènes d'expérience sont alimentées par sept MP4 locaux. `Experience07` n'est plus un emplacement Coming Soon : l'outil de création restaure aussi son objet vidéo si une ancienne copie locale l'avait supprimé.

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

- **Create Experience06-07 and Update Seven-Experience Menu** : crée ou répare les scènes 06/07, veille à ce qu'elles conservent un lecteur vidéo, synchronise les sept routeurs et reconstruit les cartes.
- **Repair Audio Import for 7 Project Videos** : active et vérifie l'import des pistes audio.
- **Configure 360 Video Players in 7 Populated Scenes** : assigne les sept VideoClips, AudioSources, RenderTextures et Skybox Materials en fonction des dimensions réellement importées.
- **Audit Seven-Experience Project** : vérifie les sept vidéos, les scènes, le menu, le routage, les composants Meta XR et les références audio.
- **Create 3D Portal Hub** : remplace les sept cartes du menu par un auditorium fermé avec un dôme LED animé, sept portails, des plaques descriptives, des effets d'énergie colorés et un déplacement au joystick. Le modèle Ancient Portal Frame de Sketchfab peut être assigné dans l'assistant ; sa hauteur et son alignement au sol sont calculés automatiquement. Des portails provisoires sont générés si aucun modèle n'est fourni.

Pour créer le nouveau hub, importer d'abord le modèle Sketchfab, créer un prefab Unity puis suivre [docs/PORTAL_HUB_SETUP.md](docs/PORTAL_HUB_SETUP.md). La création du hub modifie la scène locale MainMenu ; vérifier et committer ensuite les fichiers de scène et les assets générés si vous souhaitez les partager dans Git.

Ordre conseillé : créer/réparer les scènes 06/07 → vérifier l'import audio → configurer les sept lecteurs → lancer l'audit → créer le hub 3D → tester les sept scènes et les interactions sur Meta XR Simulator puis sur casque.

## Médias 360°

Les fichiers vidéo restent dans `Assets/VRWorldTour/Media/360Videos` et sont volontairement ignorés par Git. Chaque MP4 doit être présent localement dans ce dossier. Le script identifie les clips par les noms de fichiers ou leurs identifiants présents dans les noms.

Ne pas recadrer ni étirer les vidéos pour leur imposer un ratio 2:1. Le matériau `Experience03_360Skybox` conserve provisoirement le layout Side by Side, car le premier essai a réduit le fractionnement observé, mais le rendu final doit encore être validé. Les autres matériaux gardent leurs layouts actuels jusqu'à confirmation visuelle.

## Préparation Android

Consulter [docs/ANDROID_BUILD_TEST.md](docs/ANDROID_BUILD_TEST.md) pour vérifier le profil Meta Quest, les huit scènes, IL2CPP/ARM64 et générer un APK de test.

Consulter [docs/PROJECT_STATUS.md](docs/PROJECT_STATUS.md) pour distinguer les changements versionnés, les vérifications locales et les tâches restantes.
