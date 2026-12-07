# État d'avancement — VR World Tour

Dernière mise à jour : 7 décembre 2026.

Ce document distingue ce qui est enregistré dans GitHub de ce qui a été réellement exécuté dans Unity ou testé sur un casque.

## 1. Déjà préparé dans GitHub

- [x] Projet Unity UnityProject/, version 6000.3.24f1.
- [x] Packages XR enregistrés : Meta XR All 210.0.0, Input System 1.20.0, XR Management 4.7.0, OpenXR 1.16.1.
- [x] Module Unity Video com.unity.modules.video 1.0.0 ajouté au manifeste et au lock file.
- [x] Scène MainMenu et cinq scènes Experience01 à Experience05.
- [x] Les six scènes sont inscrites dans EditorBuildSettings.asset.
- [x] Routeur persistant ExperienceSceneRouter.cs attaché aux six scènes.
- [x] Menu et bouton de retour préparés pour être sauvegardés en World Space dans les scènes.
- [x] Outil Editor WorldTourMetaXRSetup.cs ajouté pour installer l'OVRCameraRig et sauvegarder les canvases dans les six scènes.
- [x] Guide des Quick Actions Meta : docs/META_XR_SETUP.md.
- [x] Contrôleur vidéo 360° optionnel : Video360ExperienceController.cs.
- [x] Configuration Android enregistrée avec GameActivity seule (androidApplicationEntry: 2).

## 2. Validation locale confirmée

- [x] Synchronisation GitHub Desktop et compilation des scripts après les changements XR.
- [x] Installation du Meta XR Camera Rig dans les six scènes via l'outil Editor.
- [x] Ajout du OVR Comprehensive Interaction Rig dans chaque scène.
- [x] Configuration du Ray Interaction sur le Canvas de chaque scène.
- [x] Validation du mouvement de la tête dans Meta XR Simulator.
- [x] Validation du pointeur/laser du contrôleur et du clic sur l'interface.
- [x] Correction de la distance des Canvas : menu à 1.15 m et bouton de retour à 1.05 m.
- [x] Test de navigation vers Experience01 et retour vers MainMenu.

## 3. Tests restants avant le premier Build

- [ ] Tester Experience02 et vérifier son bouton retour.
- [ ] Tester Experience03 et vérifier son bouton retour.
- [ ] Tester Experience04 et vérifier son bouton retour.
- [ ] Tester Experience05 et vérifier son bouton retour.
- [ ] Vérifier la Console : aucune nouvelle erreur rouge pendant les changements de scène.
- [ ] Vérifier XR Plug-in Management et OpenXR pour Android dans Project Settings.
- [ ] Préparer un premier Build Android de test après la validation des cinq transitions.

**Important :** les tests confirmés ci-dessus ont été rapportés par l'utilisateur dans Unity/Meta XR Simulator. Le Build Android et la validation sur le casque cible restent à effectuer.

## 3. À terminer après validation

### Interface et VR
- [x] Corriger les positions des Canvas existants : menu à 1.15 m, bouton retour à 1.05 m.
- [ ] Vérifier le réglage ISDK pointer offset et la persistance du rayon après changement de scène.
- [ ] Vérifier XR Rig / suivi de tête et OpenXR sur Android/Quest.
- [ ] Vérifier l'interaction des contrôleurs et des mains sur le casque cible.

### Contenu
- [ ] Choisir le contenu des cinq expériences.
- [ ] Importer les vidéos ou assets 3D nécessaires.
- [ ] Configurer le contrôleur vidéo 360° uniquement pour les scènes vidéo.
- [ ] Intégrer les scènes 3D interactives si elles sont choisies.

### Livraison
- [ ] Tester un Build Android.
- [ ] Vérifier les cinq expériences sur l'appareil cible.
- [ ] Préparer la démonstration finale.

Aucun lieu ou type de contenu n'est imposé aux cinq expériences.
