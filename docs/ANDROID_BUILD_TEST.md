# Premier APK de test — VR WORLD TOUR

Ce guide prépare un premier APK local pour Meta Quest. Il ne s'agit pas encore d'une version de publication.

## 1. Vérifier les modules Unity Android

Dans Unity Hub :

1. Ouvrir **Installs**.
2. Repérer Unity **6000.3.24f1**.
3. Ouvrir le menu (⋮) puis **Add modules**.
4. Vérifier que les trois modules suivants sont installés :
   - Android Build Support
   - Android SDK & NDK Tools
   - OpenJDK

Si un module manque, l'installer pour cette version précise de Unity. Ne pas installer les outils Android sur une autre version de l'Editor par erreur.

## 2. Sélectionner la cible Meta Quest

Dans Unity Editor :

1. Ouvrir **File > Build Profiles**.
2. Dans **Platforms**, sélectionner **Meta Quest** puis **Switch Platform**.
3. Si Meta Quest n'est pas listé, sélectionner **Android** comme cible.
4. Laisser Unity terminer l'import et la réimportation.

État confirmé pour ce dépôt : la cible Meta Quest a été sélectionnée et les six scènes sont visibles dans sa Scene List.

Unity 6.1 et versions ultérieures proposent le profil de plateforme Meta Quest. Le profil partage les paramètres Android par défaut ; il permet aussi des réglages spécifiques à Quest.

## 3. Vérifier OpenXR et les recommandations Meta

Dans **Edit > Project Settings > XR Plug-in Management** :

1. Dans l'onglet Android / Meta Quest, vérifier que **OpenXR** est sélectionné.
2. Ouvrir **OpenXR** et vérifier que **Meta XR Feature** est activé.
3. Vérifier que **Oculus Touch Controller Profile** est activé.
4. Le projet versionné a également **Meta XR Foveation** activé.
5. Ne pas activer des fonctionnalités de mains, d'eye tracking ou de passthrough simplement pour le premier APK : elles ne sont pas nécessaires au menu et à la navigation actuels.

Ouvrir ensuite le **Meta XR Project Setup Tool** depuis le menu Meta XR. Examiner les onglets **Standalone** et **Android**. Appliquer les problèmes marqués Required et les recommandations qui s'appliquent au projet. Ne pas changer les options qui ne concernent pas cette application.

## 4. Vérifier les scènes et les paramètres Player

Dans **File > Build Profiles**, vérifier que la liste Scenes In Build contient les six scènes, dans cet ordre :

1. Assets/Scenes/MainMenu.unity
2. Assets/Scenes/Experience01.unity
3. Assets/Scenes/Experience02.unity
4. Assets/Scenes/Experience03.unity
5. Assets/Scenes/Experience04.unity
6. Assets/Scenes/Experience05.unity

Dans **File > Build Profiles > Meta Quest**, ouvrir **Player Settings** puis **Other Settings > Configuration** (les libellés peuvent varier légèrement selon la version) :

- Product Name : VR WORLD TOUR
- Scripting Backend : IL2CPP
- Target Architectures : ARM64 uniquement

Le profil Meta Quest de Unity préconfigure par défaut IL2CPP et ARM64. Il partage par défaut les réglages Player avec Android, sauf lorsqu'un override spécifique au profil est activé. Vérifier les valeurs dans le profil Meta Quest actif ; ne pas changer un override Android générique si le profil Quest affiche déjà les bonnes valeurs.
- Package Name / Application Identifier : encore com.DefaultCompany.UnityProject dans le dépôt. Il est valable comme identifiant temporaire de test, mais il faudra choisir un identifiant propre avant une distribution. Ne pas le confondre avec le Meta Platform App ID.

Le dépôt conserve une seule activité Android de type UnityPlayerGameActivity (androidApplicationEntry: 2). Ne pas ajouter une deuxième Activity ou remplacer la GameActivity.

## 5. Créer le premier APK

Dans **File > Build Profiles** :

1. Sélectionner la cible Meta Quest ou Android active.
2. Vérifier que **Build App Bundle (Google Play)** est désactivé pour créer un APK de test.
3. Laisser **Export Project** désactivé.
4. Dans **Player Settings > Publishing Settings**, utiliser la signature **Debug** pour ce build local. Ne pas créer/configurer de keystore de publication pour l'instant.
5. Cliquer sur **Build** (pas besoin de Build And Run pour ce premier test).
6. Choisir un dossier de sortie, par exemple **Builds/VRWorldTour-Quest-Test.apk**.

Le Build Android nécessite les modules installés et les paramètres Player/XR corrects. L'APK n'est validé qu'une fois la compilation terminée sans erreur.

## 6. À propos de la recommandation Target API 34

Dans le Meta XR Project Setup Tool, une recommandation indique que Target API doit être 34 pour envoyer l'application au Meta Quest Store. Cette recommandation concerne le processus d'envoi à la boutique. Pour le premier APK local de test, ne change pas le Target API uniquement pour faire disparaître cette recommandation ; conserve le réglage du profil Quest actif. Revoir les exigences de la boutique séparément avant une publication.

## 7. Ce qui reste à tester sur appareil

Après création du fichier APK, il faudra le lancer sur le casque Meta Quest cible et vérifier :

- que l'application démarre en VR ;
- que le menu reste à la bonne distance ;
- que la tête suit le mouvement ;
- que les contrôleurs affichent le rayon et sélectionnent les cartes ;
- que les cinq transitions et les cinq boutons retour fonctionnent ;
- que la performance reste fluide.

Meta XR Simulator valide le comportement dans l'éditeur, mais ne remplace pas un test sur le casque.

## État du dépôt connu au 7 décembre 2026

- Unity Editor : 6000.3.24f1.
- Meta XR All : 210.0.0.
- OpenXR : 1.16.1.
- XR loader Android : OpenXR.
- Android Controller Profile : Oculus Touch activé.
- Meta XR Feature et Meta XR Foveation : activés sur Android.
- Android architecture : ARM64.
- Android application entry : GameActivity seule.
- Android package identifier : com.DefaultCompany.UnityProject (à confirmer avant publication).
