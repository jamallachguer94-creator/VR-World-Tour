# État du projet — VR World Tour

Dernière mise à jour : 8 décembre 2026.

Ce document distingue le code présent dans GitHub des opérations qui doivent encore être exécutées dans Unity sur l'ordinateur local.

## 1. Organisation cible : sept scènes vidéo

| Scène | Vidéo | Résolution | FPS | Débit vidéo / total | Audio |
|---|---|---:|---:|---:|---|
| Experience01 | NASA | 3840×2048 | 30 | 11891 / 12051 kbps | 159 kbps, stéréo, 44.1 kHz |
| Experience02 | Swiss Train | 3840×2160 | 59.94 | 18232 / 18393 kbps | 160 kbps, stéréo, 48 kHz |
| Experience03 | It | 1920×1080 | 30 | 2203 / 2362 kbps | 159 kbps, stéréo, 44.1 kHz |
| Experience04 | BBC Spacewalk | 3840×1920 | 29.97 | 3562 / 3723 kbps | 161 kbps, stéréo, 48 kHz |
| Experience05 | Krusty Krab | 1920×1080 | 24 | 578 / 706 kbps | 128 kbps, stéréo, 44.1 kHz |
| Experience06 | Granny VR | 3840×2048 | 24 | 10254 / 10379 kbps | 125 kbps, stéréo, 48 kHz |
| Experience07 | Anıtkabir360 | 3840×2048 | 25 | 15197 / 15321 kbps | 123 kbps, stéréo, 48 kHz |

Les durées et pistes audio visibles dans les captures Windows :
- NASA : 2:56, stéréo 44.1 kHz.
- Swiss Train : 2:58, stéréo 48 kHz.
- It : 4:33, stéréo 44.1 kHz.
- BBC : 6:23, stéréo 48 kHz.
- Krusty Krab : 5:16, stéréo 44.1 kHz.
- Granny : 3:30, stéréo 48 kHz.
- Anıtkabir : 4:41, stéréo 48 kHz.

Les captures Windows ne montrent pas le codec vidéo exact, les profils du codec, ni la disposition stéréo. Le ratio seul ne suffit pas à choisir le Mapping ou le 3D Layout.

## 2. Changements versionnés dans GitHub

- [x] Le menu comporte sept titres : NASA, Swiss Train, It, BBC Spacewalk, Krusty Krab, Granny VR et Anıtkabir 360.
- [x] L'outil de configuration associe Experience01–07 aux sept vidéos d'origine.
- [x] Le lecteur vidéo est configuré à partir de la résolution réelle du VideoClip ; la RenderTexture ne force pas un ratio 2:1.
- [x] L'outil configure la piste audio lorsqu'une piste importée est disponible et journalise résolution, FPS, nombre de pistes audio et layout.
- [x] L'audit attend maintenant sept scènes vidéo remplies et contrôle aussi les références de scripts manquants.
- [x] L'outil de création répare les scènes Experience06/07 et restaure leur lecteur vidéo depuis Experience05 si un ancien outil avait retiré le lecteur d'une scène.
- [x] Le réglage Side by Side d'Experience03 est conservé provisoirement, car le premier test a diminué le nombre de segments visibles.
- [x] Le plan et les outils utilisent les sept fichiers vidéo fournis par l'utilisateur.

## 3. Scènes à versionner

Les fichiers de scène Experience06.unity et Experience07.unity sont créés ou réparés localement par l'outil Editor. Après avoir exécuté l'outil, ouvrir GitHub Desktop et vérifier si ces deux fichiers ainsi que leurs fichiers .meta apparaissent comme nouveaux fichiers ou modifications. Les conserver et les committer dans le dépôt : ils font partie du projet final.

## 3. Médias locaux

Les vidéos MP4 sont exclues de Git par `.gitignore`. Vérifier la présence des sept clips importés dans :
`Assets/VRWorldTour/Media/360Videos`.

Noms ou tokens utilisés par l'outil :
- NASA : `nasa`
- Swiss Train : `nxvqgq7vsns`
- It : `3v15ib3pc94`
- BBC : `hedzv7d4cbq`
- Krusty Krab : `msi5vfpm mse`
- Granny : `w4vpgzjixui`
- Anıtkabir : `anitkabir360`

Le script cherche chaque vidéo de façon unique à partir du nom de fichier. Si un token correspond à zéro ou plusieurs clips, la scène concernée sera signalée en erreur et ne sera pas considérée comme configurée.

## 4. Paramètres de projection actuellement choisis

- Mapping : Latitude / Longitude pour les sources présumées panoramiques.
- Image Type : 360°.
- Experience03 : Side by Side conservé provisoirement après le test utilisateur.
- Experience01, 02, 04, 05, 06 et 07 : layout actuel conservé ; ne pas conclure qu'il est correct uniquement d'après les dimensions.
- Rotation : 0 au départ ; modifier seulement si l'orientation de la source l'exige.

Les réglages restent à valider visuellement dans Meta XR Simulator. Le contenu 360° et le contenu stéréoscopique sont deux propriétés différentes.

## 5. Opérations à faire dans Unity après Pull

1. Pull origin dans GitHub Desktop.
2. Attendre la fin de la compilation Unity et vérifier qu'il n'y a aucune erreur C#.
3. Lancer `VR World Tour > Create Experience06-07 and Update Seven-Experience Menu`. Cette version ne supprime plus le lecteur vidéo d'Experience07.
4. Vérifier que les sept MP4 sont importés dans Unity.
5. Lancer `Repair Audio Import for 7 Project Videos`.
6. Lancer `Configure 360 Video Players in 7 Populated Scenes`.
7. Lancer `Audit Seven-Experience Project`.

Résultat attendu du setup : `Scenes configured: 7 / 7`, `Scenes with errors: 0` et idéalement `Clips without audio: 0`.

Après l'audit, vérifier manuellement le Scene List du profil **File > Build Profiles > Meta Quest**. Il doit contenir MainMenu et Experience01–Experience07.

## 6. Android / Meta Quest

Vérifications du dépôt :
- OpenXR et les fonctionnalités Meta Quest sont présentes dans les réglages Android.
- Architecture Android ARM64.
- Une seule activité `UnityPlayerGameActivity`.
- Minimum SDK 32.
- Identifiant actuel `com.DefaultCompany.VRWORLDTOUR`, à remplacer avant toute distribution publique.

À vérifier dans le profil Build :
- [ ] IL2CPP.
- [ ] ARM64 uniquement.
- [ ] Huit scènes dans le Scene List.
- [ ] APK Debug sans erreur.
- [ ] Test de lecture des sept vidéos et de leur audio sur le casque.
- [ ] Test retour au menu puis réouverture d'une expérience.

## 7. Médias non utilisés

Aucun fichier MP4 n'est supprimé automatiquement par les outils de configuration. Les vidéos sources originales restent locales. Seuls les clips listés dans la configuration ci-dessus sont assignés aux sept scènes du parcours actuel.
