# Premier APK de test — VR WORLD TOUR

Ce guide prépare un APK local pour Meta Quest. Il ne s'agit pas encore d'une version de publication.

## 1. Vérifier les modules Unity Android

Dans Unity Hub, sélectionner Unity `6000.3.24f1` et vérifier que les modules suivants sont installés :

- Android Build Support
- Android SDK & NDK Tools
- OpenJDK

Ne pas installer les outils Android sur une autre version de l'Editor par erreur.

## 2. Sélectionner la cible Meta Quest

Dans Unity Editor :

1. Ouvrir **File > Build Profiles**.
2. Sélectionner **Meta Quest** puis **Switch Platform**.
3. Laisser Unity terminer l'import et la réimportation.

L'utilisateur a déjà confirmé la sélection locale du profil Meta Quest. Après la création de Experience06/07, vérifier à nouveau son Scene List : le profil peut ne pas reprendre automatiquement les nouvelles scènes.

## 3. Vérifier OpenXR

Dans **Edit > Project Settings > XR Plug-in Management** :

1. Dans l'onglet Android / Meta Quest, vérifier **OpenXR**.
2. Vérifier **Meta XR Feature**.
3. Vérifier **Oculus Touch Controller Profile**.
4. Vérifier **Meta XR Foveation**.
5. Ne pas activer des fonctionnalités de mains, eye tracking ou passthrough non utilisées par le projet.

Le Meta XR Project Setup Tool ne doit plus afficher le Required issue précédemment signalé. Examiner les recommandations au cas par cas.

## 4. Vérifier les huit scènes

Après exécution de `VR World Tour > Create Experience06-07 and Update Seven-Experience Menu`, le Scene List du profil actif doit contenir exactement ces huit scènes :

1. `Assets/Scenes/MainMenu.unity`
2. `Assets/Scenes/Experience01.unity`
3. `Assets/Scenes/Experience02.unity`
4. `Assets/Scenes/Experience03.unity`
5. `Assets/Scenes/Experience04.unity`
6. `Assets/Scenes/Experience05.unity`
7. `Assets/Scenes/Experience06.unity`
8. `Assets/Scenes/Experience07.unity`

Le script ajoute les nouvelles scènes aux Editor Build Settings. Le Scene List Meta Quest reste à vérifier dans **File > Build Profiles > Meta Quest**.

Dans **Player Settings > Other Settings > Configuration**, vérifier :

- Product Name : `VR WORLD TOUR`
- Scripting Backend : `IL2CPP`
- Target Architectures : `ARM64` uniquement

Vérifier ces valeurs dans le profil Meta Quest actif ; un override spécifique au profil peut différer des réglages Android génériques.

L'identifiant Android versionné est actuellement `com.DefaultCompany.VRWORLDTOUR`. Il sert de valeur de test ; choisir un identifiant propre avant une distribution publique. Ne pas le confondre avec le Meta Platform App ID.

Le dépôt conserve une seule activité Android de type `UnityPlayerGameActivity` (`androidApplicationEntry: 2`). Ne pas ajouter une deuxième Activity ni remplacer GameActivity.

## 5. Créer l'APK de test

Dans **File > Build Profiles** :

1. Sélectionner Meta Quest.
2. Vérifier que **Build App Bundle (Google Play)** est désactivé pour produire un APK.
3. Laisser **Export Project** désactivé.
4. Utiliser la signature **Debug** pour le test local.
5. Cliquer sur **Build**.
6. Choisir par exemple `Builds/VRWorldTour-Quest-Test.apk`.

L'APK n'est validé que si Unity termine le Build sans erreur.

## 6. Validation sur le casque

Tester :

- démarrage direct en VR ;
- suivi de tête ;
- rayon et clic contrôleur ;
- sept cartes du menu ;
- transitions et boutons retour ;
- lecture des sept vidéos et du son ;
- retour au menu puis réouverture d'une expérience ;
- fluidité et confort visuel.

Meta XR Simulator valide le comportement dans l'éditeur mais ne remplace pas un test physique sur le casque.

## État connu

- Unity Editor : 6000.3.24f1.
- Meta XR All : 210.0.0.
- OpenXR : 1.16.1.
- Android OpenXR loader, Oculus Touch, Meta XR Feature et Foveation : activés dans les fichiers versionnés.
- ARM64 : configuré.
- GameActivity : activité Android unique.
- Android Minimum SDK : 32.
- Package identifier : `com.DefaultCompany.VRWORLDTOUR` (temporaire).
- Aucun APK de validation n'est encore enregistré dans le dépôt.
