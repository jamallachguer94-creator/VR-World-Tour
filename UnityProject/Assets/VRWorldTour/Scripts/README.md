# Scripts VR World Tour

## ExperienceSceneRouter.cs

Route entre `MainMenu` et les sept scènes `Experience01` à `Experience07`. Le routeur est persistant pendant les transitions. Les noms des sept scènes doivent correspondre au Scene List du Build Profile actif.

## MainMenuUIController.cs

Construit les sept cartes d'expérience dans un Canvas World Space. Lors de la reconstruction du menu dans l'éditeur, le helper `Surface` ajouté par Meta XR est conservé afin de ne pas casser le pointeur du contrôleur.

## ExperienceSceneReturnUI.cs

Construit et câble le bouton **BACK TO MAIN MENU** dans chaque scène d'expérience.

## Video360ExperienceController.cs

Lecteur vidéo 360° reposant sur Unity `VideoPlayer`, `VideoClip`, `RenderTexture`, `AudioSource` et un matériau `Skybox/Panoramic`. Le son est routé vers un AudioSource 2D pour conserver l'ambiance stéréo sans le placer à un point fixe de la scène.

## Outils Editor associés

- `WorldTourSevenExperienceSetup.cs` : crée Experience06/07 et reconstruit le menu.
- `WorldTour360VideoSceneSetup.cs` : configure les six scènes vidéo renseignées.
- `WorldTourVideoAudioSetup.cs` : vérifie l'import des pistes audio.
- `WorldTourProjectAudit.cs` : contrôle les scènes, les interactions Meta, les références vidéo/audio et les Build Settings.

Ne pas ajouter de VideoPlayer aux expériences qui ne sont pas prévues pour une vidéo.


## THE BACKROOMS — Experience03

- `WorldTourBackroomsSetup.cs` (Editor) : remplace l'ancien contenu de la scène 03 par un labyrinthe procédural, sans supprimer le rig Meta XR existant.
- `BackroomsWatcherLookAt.cs` : entités passives qui restent en place et regardent le joueur.
- `BackroomsExitInteraction.cs` : affiche BACK près de la porte et retourne au hub avec A sur le contrôleur droit.
- `BackroomsAmbientHum.cs` : génère une ambiance originale discrète de néons.

La locomotion utilise `WorldTourHubLocomotion` : joystick gauche pour avancer/reculer/strafer, joystick droit pour snap-turning. Les mains et contrôleurs existants restent dans le rig.
