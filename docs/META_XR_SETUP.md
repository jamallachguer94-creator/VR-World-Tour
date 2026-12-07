# Meta XR setup — VR World Tour

Ce guide couvre le rig, les Canvas World Space et les interactions ray avec Meta XR All 210.0.0 et OpenXR 1.16.1.

## 1. Créer les scènes 06/07 d'abord

Si Experience06/07 n'existent pas encore, lancer :

**VR World Tour > Create Experience06-07 and Update Seven-Experience Menu**

L'outil copie la scène locale configurée Experience05 afin de préserver le rig Meta XR, le bouton retour et les éléments de ray interaction. Experience07 devient un placeholder sans lecteur vidéo.

## 2. Installer le rig Meta XR dans les huit scènes

La liste comprend MainMenu et Experience01 à Experience07.

1. Attendre la fin de la compilation Unity.
2. Ouvrir le menu supérieur **VR World Tour**.
3. Sélectionner **Install Meta XR Camera Rig + UI in All 8 Scenes**.
4. Vérifier le rapport de fin.

Cet outil est principalement un outil de réparation. Les scènes 06/07 copiées depuis Experience05 devraient déjà contenir le rig et le Canvas retour. Ne pas ajouter de deuxième rig si `OVRCameraRig` est déjà présent.

## 3. Ajouter le Comprehensive Interaction Rig si nécessaire

Pour chaque scène qui n'en possède pas déjà un :

1. Ouvrir la scène.
2. Sélectionner **GameObject > Interaction SDK > Add OVR Comprehensive Interaction Rig**.
3. Laisser le wizard résoudre les références.
4. Confirmer que `OVRComprehensiveInteractionRig` est enfant de `OVRCameraRig`.
5. Sauvegarder.

Ne pas ajouter un deuxième rig à une scène déjà configurée.

## 4. Vérifier le Ray Interaction de chaque Canvas

Dans MainMenu, le Canvas est `WorldTour_MainMenuCanvas`. Dans les expériences, il est `Experience_ReturnCanvas`.

Pour tout Canvas qui n'a pas encore son helper Meta :

1. Sélectionner le Canvas dans la Hierarchy.
2. Choisir **Interaction SDK > Add Ray Interaction to Canvas**.
3. Si le wizard demande de corriger les dépendances, utiliser **Fix** ou **Fix All**.
4. Inclure Controllers, puis créer les composants.
5. Sauvegarder.

L'objet enfant nommé `Surface` doit rester sous le Canvas. Le contrôleur du menu préserve ce helper lorsqu'il reconstruit les sept cartes ; ne pas le supprimer manuellement.

Ne pas créer un deuxième `PointableCanvasModule`, `GraphicRaycaster` ou UI input module si le wizard les a déjà installés.

## 5. Tester le cycle complet

Dans Meta XR Simulator :

1. Lancer Play Mode.
2. Pointer une carte du menu et cliquer.
3. Dans l'expérience, sélectionner **BACK TO MAIN MENU**.
4. Réouvrir une expérience sans arrêter Play Mode.
5. Répéter le cycle pour plusieurs scènes.

Le retour puis la réouverture doivent tous deux fonctionner. La validation sur le simulateur ne remplace pas le test sur casque.

## 6. Valeurs de placement

- Menu : 1.15 m devant CenterEyeAnchor, scale 0.00085.
- Bouton retour : 1.05 m devant CenterEyeAnchor, scale 0.001.
- Le Canvas reste en World Space.
- Conserver le réglage ISDK pointer offset testé précédemment.

## 7. Diagnostic

Si le pointeur se déplace mais ne clique pas :

1. Confirmer que Point & click est activé dans Meta XR Simulator.
2. Vérifier Controllers pour le même côté que le pointeur.
3. Vérifier qu'un seul PointableCanvasModule actif existe.
4. Confirmer la présence de `Surface` sous le Canvas.
5. Ne pas recréer de rig ni de module sans avoir identifié ce qui manque.

L'outil **VR World Tour > Audit Seven-Experience Project** vérifie automatiquement les huit scènes, les Canvas Surface, le module Pointable, les boutons et le routage des scènes.

Le Build Android doit toujours être testé sur le casque Meta Quest cible.
