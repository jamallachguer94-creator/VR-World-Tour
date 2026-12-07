# État d'avancement — VR World Tour

Dernière vérification du dépôt : 7 décembre 2026.

Ce document distingue les éléments présents dans GitHub de ceux qui ont encore besoin d'un test dans Unity Editor ou sur un casque.

## 1. Déjà présent dans GitHub

- [x] Projet Unity suivi dans `UnityProject/`.
- [x] Version Unity du dépôt : `6000.3.24f1`.
- [x] Packages XR présents : Meta XR All `210.0.0`, Input System `1.20.0`, XR Management `4.7.0`, OpenXR `1.16.1`.
- [x] Module Unity Video activé dans `manifest.json` et `packages-lock.json` (`com.unity.modules.video` `1.0.0`).
- [x] Une scène d'accueil : `Assets/Scenes/MainMenu.unity`.
- [x] Cinq fichiers de scènes d'expérience : `Experience01` à `Experience05`.
- [x] Les six scènes sont inscrites dans `ProjectSettings/EditorBuildSettings.asset`.
- [x] Script de navigation disponible : `ExperienceSceneRouter.cs`.
- [x] Contrôleur vidéo 360° optionnel disponible : `Video360ExperienceController.cs`.
- [x] Entrée Android enregistrée comme **GameActivity uniquement** (`androidApplicationEntry: 2`).

## 2. À faire maintenant — validation locale

- [ ] Dans GitHub Desktop, faire `Fetch origin`, puis `Pull origin`.
- [ ] Ouvrir le dossier `UnityProject` avec Unity `6000.3.24f1`.
- [ ] Laisser Unity terminer l'import et la résolution des packages.
- [ ] Vérifier la Console : aucune erreur rouge de compilation.
- [ ] Confirmer que l'erreur CS1069 liée à `UnityEngine.Video` a disparu après l'activation du module Video.

**Important :** la correction est enregistrée dans le dépôt, mais elle n'est pas considérée comme validée tant que Unity Editor n'a pas terminé la compilation sur l'ordinateur.

## 3. À construire ensuite

### Interface d'accueil
- [ ] Créer la vraie interface visuelle de `MainMenu`.
- [ ] Afficher cinq boutons d'expérience.
- [ ] Ajouter un retour au menu dans chaque expérience.

### Navigation
- [ ] Ajouter `ExperienceSceneRouter` à un objet de `MainMenu`.
- [ ] Relier chaque bouton à la bonne méthode `OpenExperience01` … `OpenExperience05`.
- [ ] Relier les boutons de retour à `ReturnToMainMenu`.
- [ ] Tester les six transitions dans Unity Play Mode.

### Réalité virtuelle
- [ ] Vérifier le XR Origin / rig et le suivi de tête.
- [ ] Vérifier OpenXR pour Android/Quest.
- [ ] Tester le suivi et l'interaction avec Meta XR Simulator.
- [ ] Valider que l'interface peut être utilisée en VR.

### Contenu des cinq expériences
- [ ] Choisir le contenu de chaque scène.
- [ ] Importer uniquement les médias nécessaires.
- [ ] Configurer la lecture 360° uniquement dans les scènes qui en ont besoin.
- [ ] Préparer les scènes 3D interactives si elles sont retenues.

### Livraison
- [ ] Tester un Build Android.
- [ ] Vérifier la navigation et le contenu sur l'appareil cible.
- [ ] Corriger les erreurs et préparer la démonstration.

## 4. Où nous en sommes

**État actuel : fondation du projet déposée, validation Unity locale en attente.**

Le travail immédiat est la synchronisation GitHub Desktop puis la vérification de la Console Unity. Après cette validation, le chantier principal sera la création de l'interface d'accueil et le raccordement des cinq boutons.

Aucun lieu ou type de contenu n'est imposé aux cinq expériences.
