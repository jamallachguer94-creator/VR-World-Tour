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

## 2. À exécuter dans Unity

- [ ] Récupérer le dernier commit avec GitHub Desktop (Fetch origin, puis Pull origin).
- [ ] Laisser Unity compiler les scripts.
- [ ] Dans Unity, lancer **VR World Tour > Install Meta XR Camera Rig + UI in All 6 Scenes**.
- [ ] Dans chacune des six scènes, lancer **GameObject > Interaction SDK > Add OVR Comprehensive Interaction Rig**.
- [ ] Dans chaque scène, lancer **Interaction SDK > Add Ray Interaction to Canvas** sur le Canvas correspondant.
- [ ] Vérifier la Console : aucune nouvelle erreur rouge.
- [ ] Lancer Play Mode avec Meta XR Simulator.
- [ ] Vérifier le mouvement de la tête dans le simulateur, puis viser les cartes et activer leur clic avec le rayon du contrôleur.
- [ ] Vérifier que chaque carte ouvre le bon slot et que le bouton de retour fonctionne.

**Important :** le code et les instructions sont enregistrés dans GitHub, mais l'installation des rigs, des rayons et les tests doivent encore être exécutés localement dans Unity.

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
