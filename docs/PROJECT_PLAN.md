# Plan du projet VR World Tour

## 1. Objectif

Construire une application VR Meta Quest avec un menu d'accueil et sept expériences vidéo 360° indépendantes.

## 2. Organisation

| Scène | Contenu |
|---|---|
| `MainMenu` | Menu à sept cartes |
| `Experience01` | NASA — Astronaut Training / Space Walk |
| `Experience02` | Luzern–Interlaken Express — Train suisse |
| `Experience03` | It — 360° |
| `Experience04` | BBC Spacewalk |
| `Experience05` | SpongeBob — Krusty Krab |
| `Experience06` | Granny VR 360 |
| `Experience07` | Anıtkabir 360° Panorama |

Les sept scènes vidéo sont remplies. Experience07 n'est plus un placeholder. L'outil Editor crée ou répare Experience06/07 à partir de la scène 05 pour conserver le rig Meta XR, le lecteur vidéo et le bouton de retour.

## 3. Séquence de réalisation

### Étape A — Synchronisation

- Mettre à jour le dépôt via GitHub Desktop.
- Ouvrir `UnityProject/` avec Unity Editor `6000.3.24f1`.
- Laisser Unity terminer l'import des packages et vérifier la Console.

### Étape B — Créer/réparer les scènes 06/07

Dans le menu supérieur **VR World Tour**, exécuter :

`Create Experience06-07 and Update Seven-Experience Menu`

Vérifier que les scènes sont présentes, que les routeurs comportent sept noms et que les deux scènes possèdent un lecteur vidéo.

### Étape C — Configurer les sept vidéos

1. Vérifier les sept MP4 dans `Assets/VRWorldTour/Media/360Videos`.
2. Exécuter `Repair Audio Import for 7 Project Videos`.
3. Exécuter `Configure 360 Video Players in 7 Populated Scenes`.
4. Confirmer que les sept scènes possèdent un VideoClip, une RenderTexture, un matériau panoramique et un AudioSource.
5. Comparer les dimensions et FPS importés avec les propriétés Windows communiquées.
6. Tester chaque scène dans Meta XR Simulator puis sur le casque.

### Étape D — Meta XR et navigation

- Vérifier le rig `OVRCameraRig`, le Canvas retour et le `Surface` Meta Ray dans les sept scènes.
- Garder un seul EventSystem/PointableCanvasModule par scène.
- Vérifier que le menu revient puis permet d'ouvrir une autre expérience sans réappliquer manuellement les Quick Actions.

### Étape E — Corriger les projections

Les sources doivent être identifiées individuellement avant de choisir Mapping 360°/180°, Mono/Stereo ou Cubemap. Une simple modification de la taille de RenderTexture ne convertit pas une projection.

Experience03 conserve provisoirement Side by Side parce que le test utilisateur a réduit le fractionnement visible. Le rendu doit encore être validé. Ne pas changer les autres layouts sans contrôler l'image source.

### Étape F — Audit et Build

- Exécuter `VR World Tour > Audit Seven-Experience Project`.
- Corriger tous les Errors et examiner les Warnings.
- Vérifier manuellement que les huit scènes (MainMenu + Experience01–07) figurent dans le Scene List du profil Meta Quest actif.
- Vérifier IL2CPP et ARM64 dans le profil Quest.
- Générer un APK de test, puis valider l'application sur le casque.

## 4. Règles de travail

- Modifier les scènes dans Unity Editor, pas en écrivant leur YAML manuellement.
- Garder les gros fichiers vidéo hors de Git.
- Ne pas supposer qu'une vidéo lisible dans Windows fonctionnera automatiquement sur Android.
- Ne pas étirer une vidéo pour lui imposer une projection incorrecte.
- Garder les modifications regroupées en quelques commits.

## 5. Critères de validation

- Sept cartes visibles et cliquables.
- Chaque carte ouvre la scène correspondante.
- Le retour au menu permet de relancer immédiatement une expérience.
- Les sept vidéos affichent une image panoramique cohérente et jouent leur audio.
- Le Build Android démarre sans erreur et fonctionne sur le casque Meta Quest.
