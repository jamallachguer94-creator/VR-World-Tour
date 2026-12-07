# État du projet — VR World Tour

Dernière mise à jour : 7 décembre 2026.

Ce document sépare les éléments présents dans GitHub, les résultats rapportés dans Unity et les validations qui restent à faire.

## 1. Ce qui est présent dans GitHub

- [x] Projet Unity `UnityProject/`, version `6000.3.24f1`.
- [x] Meta XR All `210.0.0`, Input System `1.20.0`, XR Management `4.7.0`, OpenXR `1.16.1`.
- [x] Module Unity Video dans `Packages/manifest.json`.
- [x] Menu et routeur configurés en code pour sept expériences.
- [x] Outil Editor pour créer Experience06/07, mettre à jour le routeur et reconstruire sept cartes.
- [x] Outil Editor pour configurer six lecteurs vidéo (Experience01 à Experience06).
- [x] Outil Editor pour réparer/vérifier l'import audio.
- [x] Outil Editor d'audit du projet.
- [x] Outil Meta XR pour les huit scènes (MainMenu + sept expériences).
- [x] Configuration Android conservant une seule `UnityPlayerGameActivity`.

**Important — scènes :** dans le dernier arbre GitHub audité, `MainMenu` et `Experience01` à `Experience05` sont les fichiers Scene enregistrés. Les fichiers `Experience06.unity` et `Experience07.unity` sont créés localement par l'outil Editor et ne sont pas encore présents dans cet arbre GitHub. Exécuter l'outil puis vérifier/committer les deux scènes.

**Important — médias :** les fichiers vidéo sont ignorés par Git. Les six MP4 doivent exister localement dans `Assets/VRWorldTour/Media/360Videos` sur la machine qui ouvre le projet.

## 2. Résultats confirmés par l'utilisateur

- [x] Unity Hub : Android Build Support, Android SDK & NDK Tools et OpenJDK installés pour `6000.3.24f1`.
- [x] Profil de plateforme Meta Quest sélectionné localement avec Switch Platform.
- [x] Le Meta XR Project Setup Tool n'affiche plus le Required issue signalé auparavant.
- [x] Les cinq scènes d'origine ont été préparées et testées dans Meta XR Simulator.
- [x] Les cinq vidéos initiales ont été importées dans Unity et chacune exposait une piste audio.
- [x] Une première configuration des cinq lecteurs vidéo a réussi : 5/5 scènes, 0 erreur et 0 vidéo sans audio.
- [x] La cause d'import WebM/VP9 a été contournée par conversion en MP4/H.264.
- [x] Une correction a été faite dans le menu pour préserver le helper Meta XR `Surface` lors de la reconstruction des sept cartes.

**À revalider :** après la reconstruction du menu, l'utilisateur a signalé qu'après un retour au menu, les cartes ne permettaient plus de réouvrir une expérience. La correction de préservation du `Surface` est dans GitHub mais doit être synchronisée puis testée. Ne pas considérer le cycle Back → nouvelle expérience comme validé avant ce retest.

**Audio Granny :** Granny VR a été ajouté après le premier contrôle des cinq pistes audio. Il faut relancer l'outil de réparation audio et vérifier que le sixième VideoClip possède bien sa piste importée.

## 3. Vérification statique Android / Meta Quest

Audit des fichiers versionnés :

- [x] Loader OpenXR assigné à Android dans XR Plug-in Management.
- [x] Oculus Touch Controller Profile activé pour Android.
- [x] Meta XR Feature et Meta XR Foveation activés dans les paramètres OpenXR Android.
- [x] Architecture Android ARM64.
- [x] Manifest Android avec une seule activité `UnityPlayerGameActivity` et la catégorie VR Meta.
- [x] Nom d'affichage : `VR WORLD TOUR`.
- [x] Android Minimum SDK version enregistrée : 32.
- [x] Identifiant Android actuellement : `com.DefaultCompany.VRWORLDTOUR`.

À vérifier localement avant le premier APK :

- [ ] IL2CPP dans le profil Meta Quest actif.
- [ ] ARM64 uniquement dans le profil Meta Quest actif.
- [ ] Les huit scènes dans le Scene List du Build Profile Meta Quest.
- [ ] Package identifier final choisi avant toute distribution ; `com.DefaultCompany.VRWORLDTOUR` reste un identifiant de test sous DefaultCompany.
- [ ] Générer un APK Debug de test.
- [ ] Installer et tester l'APK sur un casque Meta Quest.

Le Target API du projet est réglé sur Auto dans les paramètres versionnés. Ne pas changer ce réglage pour un test local sans vérifier d'abord le Build Profile et les exigences de la destination.

## 4. Problèmes fonctionnels connus

### Correctif de diagnostic 360° — 7 décembre 2026

- [x] L'outil de configuration conserve désormais les valeurs manuelles Mapping, Image Type, 3D Layout et Rotation des matériaux panoramiques déjà créés. Une nouvelle exécution ne remet plus systématiquement le 3D Layout à Mono.
- [x] L'audit affiche les dimensions de chaque source, son ratio et le 3D Layout détecté : Mono/None (0), Side by Side (1) ou Over Under (2).
- [ ] Confirmer le format réel de chaque fichier vidéo avant de choisir son layout. Le ratio seul ne prouve ni le type stéréo ni la projection.
- [ ] Rejouer l'audit dans l'Editor Unity après synchronisation de GitHub ; le dépôt ne peut pas confirmer à distance le contenu exact des MP4 ignorés par Git, la compilation locale ou le rendu dans le casque.


### Remplacement des trois sources problématiques — 7 décembre 2026

Les trois clips suivants ont été sélectionnés à partir de sources 360° documentées et leurs mappings sont maintenant configurés dans le code :

- `Experience03` : **Virtual Plant Cell — Cell Explore** (Plant Energy Biology, CC BY 3.0).
- `Experience04` : **Earth 360 — The Call of Science** (NASA/JPL, marqué domaine public sur Wikimedia Commons).
- `Experience06` : **Anıtkabir 360° panorama** (360TR, CC BY 3.0).

Les cartes du menu ont été renommées et les trois jetons de recherche des VideoClips ont été mis à jour. Le matériau Experience03 revient à Mono / None pour la nouvelle source 360 non annoncée comme stéréoscopique.

**À faire localement avant de considérer le remplacement terminé :**
- [ ] Télécharger les trois sources depuis les pages Wikimedia listées dans `docs/VIDEO_CREDITS.md`.
- [ ] Convertir les fichiers WebM VP9/Opus en MP4/H.264 et garder le format 360° original ; ne pas recadrer ou étirer.
- [ ] Enregistrer les fichiers sous les trois noms exacts indiqués dans le README, dans `Assets/VRWorldTour/Media/360Videos`.
- [ ] Lancer `Repair Audio Import for All 360 Videos`, puis `Configure 360 Video Players in 6 Populated Scenes`.
- [ ] Lancer l'audit et tester Experience03, Experience04 et Experience06 dans Meta XR Simulator.
- [ ] Vérifier l'attribution des sources dans la livraison.

Les vidéos sont ignorées par Git : le code et les crédits sont dans le dépôt, mais les fichiers MP4 doivent être présents localement. Les détails de licence et les crédits figurent dans `docs/VIDEO_CREDITS.md`.

### Luminosité

- [x] L'outil règle l'exposition Skybox sur `0.5` pour réduire la luminosité excessive.
- [ ] Confirmer visuellement le rendu sur chaque vidéo après synchronisation et reconfiguration.

## 5. Outils Editor

Dans le menu supérieur **VR World Tour** :

1. `Create Experience06-07 and Update Seven-Experience Menu`
2. `Repair Audio Import for All 360 Videos`
3. `Configure 360 Video Players in 6 Populated Scenes`
4. `Audit Seven-Experience Project`
5. `Install Meta XR Camera Rig + UI in All 8 Scenes` — seulement si l'audit indique qu'un rig/Canvas manque.

Ordre conseillé : créer 06/07 → réparer l'audio → configurer les six lecteurs → lancer l'audit → ajouter les scènes manquantes au Scene List Meta Quest → tester les transitions.

## 6. Livraison restante

- [ ] Corriger les projections d'Experience03 et Experience04.
- [ ] Retester le clic menu après le retour depuis une scène.
- [ ] Valider les six vidéos et leur audio dans Meta XR Simulator.
- [ ] Vérifier les huit scènes dans le profil Meta Quest.
- [ ] Construire un APK.
- [ ] Tester le casque physique.
