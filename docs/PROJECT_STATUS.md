# État d'avancement — VR World Tour

Dernière mise à jour : 7 décembre 2026.

Ce document distingue ce qui est enregistré dans GitHub de ce qui a été réellement testé dans Unity ou sur un casque.

## 1. Déjà préparé dans GitHub

- [x] Projet Unity `UnityProject/`, version `6000.3.24f1`.
- [x] Packages XR enregistrés : Meta XR All `210.0.0`, Input System `1.20.0`, XR Management `4.7.0`, OpenXR `1.16.1`.
- [x] Module Unity Video `com.unity.modules.video` `1.0.0` ajouté au manifeste et au lock file.
- [x] Scène `MainMenu` et cinq scènes `Experience01` à `Experience05`.
- [x] Les six scènes sont inscrites dans `EditorBuildSettings.asset`.
- [x] Routeur persistant `ExperienceSceneRouter.cs` attaché aux six scènes.
- [x] Menu visuel World Space généré automatiquement par `MainMenuUIController.cs`, avec cinq cartes/boutons.
- [x] Bouton `BACK TO MAIN MENU` généré dans chacune des cinq scènes via `ExperienceSceneReturnUI.cs`.
- [x] Contrôleur vidéo 360° optionnel : `Video360ExperienceController.cs`.
- [x] Configuration Android enregistrée avec GameActivity seule (`androidApplicationEntry: 2`).

## 2. Validation locale

- [x] L'utilisateur a confirmé que les erreurs de compilation précédentes avaient disparu après l'activation du module Video.
- [ ] Synchroniser le dernier commit avec GitHub Desktop (`Fetch origin`, puis `Pull origin`).
- [ ] Laisser Unity compiler les nouveaux scripts de menu et de navigation.
- [ ] Vérifier la Console : aucune nouvelle erreur rouge.
- [ ] Ouvrir `Assets/Scenes/MainMenu.unity` et lancer Play Mode.
- [ ] Confirmer que les cinq cartes apparaissent.
- [ ] Cliquer sur chaque carte avec la souris et confirmer que la scène correspondante s'ouvre.
- [ ] Vérifier que `BACK TO MAIN MENU` retourne à `MainMenu`.

**Important :** les scripts et les références sont enregistrés dans GitHub, mais l'apparence réelle et les transitions doivent encore être confirmées dans Unity Editor. Le clic souris est le premier test de l'interface ; l'interaction par rayons des contrôleurs VR reste à valider séparément.

## 3. À terminer après validation

### Interface et VR
- [ ] Ajuster la taille et la position du menu après observation dans Game View et dans le simulateur.
- [ ] Connecter et tester l'interaction des contrôleurs VR avec le Canvas en utilisant une seule méthode Meta XR compatible.
- [ ] Vérifier XR Rig / suivi de tête et OpenXR sur Android/Quest.

### Contenu
- [ ] Choisir le contenu des cinq expériences.
- [ ] Importer les vidéos ou assets 3D nécessaires.
- [ ] Configurer le contrôleur vidéo 360° uniquement pour les scènes vidéo.
- [ ] Intégrer les scènes 3D interactives si elles sont choisies.

### Livraison
- [ ] Tester un Build Android.
- [ ] Vérifier les cinq expériences sur l'appareil cible.
- [ ] Préparer la démonstration finale.

## 4. Prochaine action

La prochaine étape est simple : récupérer le dernier commit, ouvrir `MainMenu` et vérifier que le menu se construit et que les cinq boutons changent de scène. Une fois cela confirmé, on s'occupe du pointeur VR et du contenu des expériences.

Aucun lieu ou type de contenu n'est imposé aux cinq expériences.
