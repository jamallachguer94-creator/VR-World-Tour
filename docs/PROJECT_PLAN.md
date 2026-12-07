# Plan du projet VR World Tour

## 1. Objectif

Construire une application VR Meta Quest avec un menu d'accueil et sept emplacements indépendants. Six emplacements utilisent actuellement une vidéo 360° ; le septième reste un emplacement `Coming Soon` jusqu'au choix d'un contenu approprié.

## 2. Organisation

| Scène | Contenu / état |
|---|---|
| `MainMenu` | Menu à sept cartes |
| `Experience01` | NASA — Space Walk |
| `Experience02` | Train suisse — Luzern–Interlaken |
| `Experience03` | It — projection à vérifier |
| `Experience04` | BBC Spacewalk — projection à vérifier |
| `Experience05` | Krusty Krab |
| `Experience06` | Granny VR |
| `Experience07` | Coming Soon — sans lecteur vidéo |

Le script Editor `WorldTourSevenExperienceSetup` crée les scènes 06/07 à partir de la scène 05 locale afin de préserver la configuration Meta XR et le bouton de retour. Il met aussi à jour le routeur, le menu et les Editor Build Settings.

## 3. Séquence de réalisation

### Étape A — Synchronisation

- Mettre à jour le dépôt via GitHub Desktop.
- Ouvrir `UnityProject/` avec Unity Editor `6000.3.24f1`.
- Laisser Unity terminer l'import des packages et vérifier la Console.

### Étape B — Créer les scènes 06/07

Dans le menu supérieur **VR World Tour**, exécuter :

`Create Experience06-07 and Update Seven-Experience Menu`

Vérifier que les deux scènes sont créées et que le menu possède sept cartes. Experience07 reste un placeholder sans vidéo.

### Étape C — Configurer les six vidéos

1. Importer les six MP4/H.264 dans `Assets/VRWorldTour/Media/360Videos`.
2. Exécuter `Repair Audio Import for All 360 Videos`.
3. Exécuter `Configure 360 Video Players in 6 Populated Scenes`.
4. Confirmer que les six lecteurs ont un VideoClip, une RenderTexture, un matériau panoramique et un AudioSource.
5. Tester chaque scène dans Meta XR Simulator puis sur le casque.

### Étape D — Meta XR et navigation

- Vérifier le rig `OVRCameraRig`, le Canvas retour et le `Surface` Meta Ray dans les sept scènes.
- Garder un seul EventSystem/PointableCanvasModule par scène.
- Vérifier que le menu revient puis permet d'ouvrir une autre expérience sans réappliquer manuellement les Quick Actions.

### Étape E — Corriger les projections

Les sources doivent être identifiées individuellement avant de choisir le Mapping 360°/180°, Mono/Stereo ou Cubemap. Une simple modification de la taille de RenderTexture ne convertit pas une projection.

### Étape F — Audit et Build

- Exécuter `VR World Tour > Audit Seven-Experience Project`.
- Corriger tous les Errors et examiner les Warnings.
- Vérifier manuellement que les huit scènes figurent dans le Scene List du profil Meta Quest actif.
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
- Les six vidéos affichent une seule image panoramique cohérente et jouent leur audio.
- Experience07 affiche son placeholder et son bouton retour.
- Le Build Android démarre sans erreur et fonctionne sur le casque Meta Quest.
