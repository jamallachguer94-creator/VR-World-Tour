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

## 3. Préparation Android / Meta Quest

Audit des fichiers versionnés dans GitHub :
- [x] Les six scènes sont activées dans EditorBuildSettings.asset.
- [x] Le loader OpenXR est affecté à Android dans XR Plug-in Management.
- [x] Oculus Touch Controller Profile est activé pour Android.
- [x] Meta XR Feature et Meta XR Foveation sont activés dans les paramètres OpenXR Android.
- [x] Architecture Android configurée en ARM64.
- [x] Android Manifest contient une seule activité UnityPlayerGameActivity.
- [x] Nom d'affichage préparé : VR WORLD TOUR.
- [x] Android Build Support, Android SDK & NDK Tools et OpenJDK installés pour Unity 6000.3.24f1 (confirmé dans Unity Hub).
- [x] Profil de plateforme Meta Quest sélectionné avec Switch Platform.
- [x] Les six scènes apparaissent dans la Scene List du Build Profile.
- [x] Le Project Setup Tool n'affiche plus le Required issue signalé précédemment.
- [ ] Vérifier dans Meta Quest Player Settings que Scripting Backend = IL2CPP et Target Architecture = ARM64.
- [ ] Confirmer le package identifier final avant toute publication (valeur actuelle encore générique : com.DefaultCompany.UnityProject).
- [ ] Générer un APK de test signé avec la signature Debug.
- [ ] Tester l'APK sur un casque Meta Quest.

**Important :** les réglages ci-dessus sont vérifiés dans les fichiers du dépôt. La présence des modules Android dans Unity Hub, le profil actif, la compilation APK et le lancement sur casque doivent encore être confirmés localement.

## 4. Tests restants avant le premier Build

- [x] Tester Experience01 et son bouton retour dans Meta XR Simulator.
- [x] Tester Experience02 et son bouton retour dans Meta XR Simulator.
- [x] Tester Experience03 et son bouton retour dans Meta XR Simulator.
- [x] Tester Experience04 et son bouton retour dans Meta XR Simulator.
- [x] Tester Experience05 et son bouton retour dans Meta XR Simulator.
- [x] Vérifier la navigation globale et le pointeur dans Meta XR Simulator.
- [x] La navigation entre les cinq scènes et le retour au menu sont confirmés dans Meta XR Simulator.
- [ ] Vérifier la Console : aucune nouvelle erreur rouge pendant les changements de scène.
- [ ] Générer un APK Android de test.

**Important :** les tests de navigation et d'interaction confirmés ci-dessus ont été rapportés par l'utilisateur dans Unity/Meta XR Simulator. Le Build Android et la validation sur le casque cible restent à effectuer.

## 5. À terminer après validation

### Interface et VR
- [x] Corriger les positions des Canvas existants : menu à 1.15 m, bouton retour à 1.05 m.
- [x] Vérifier le réglage ISDK pointer offset et la persistance du rayon après changement de scène (confirmé par l'utilisateur).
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
