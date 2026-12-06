# Plan du projet VR World Tour

## 1. Objectif

Construire une application VR avec un menu d'accueil et cinq emplacements d'expérience personnalisables. Le contenu de chaque expérience sera choisi séparément.

## 2. Organisation des scènes

| Scène | État | Rôle |
|---|---|---|
| `MainMenu` | Déjà présente | Menu d'accueil |
| `Experience01` | À créer | Emplacement d'expérience 1 |
| `Experience02` | À créer | Emplacement d'expérience 2 |
| `Experience03` | À créer | Emplacement d'expérience 3 |
| `Experience04` | À créer | Emplacement d'expérience 4 |
| `Experience05` | À créer | Emplacement d'expérience 5 |

La scène du menu existe déjà dans `Assets/Scenes/MainMenu.unity`. Les cinq scènes Experience restent neutres jusqu'au choix de leur contenu. Chacune pourra devenir une expérience vidéo 360° ou un environnement 3D interactif.

## 3. Étapes de réalisation

### Étape A — Vérifier le projet existant

- Cloner ou mettre à jour le dépôt avec GitHub Desktop.
- Ouvrir `UnityProject/` avec Unity Editor `6000.3.24f1`.
- Laisser Unity importer les packages inscrits dans le manifeste.
- Vérifier la Console et confirmer l'absence d'erreurs de compilation.

### Étape B — XR de base

- Vérifier XR Plug-in Management et OpenXR dans Project Settings.
- Confirmer que la configuration Android/Quest correspond aux packages installés.
- Lancer Meta XR Simulator et vérifier que la caméra simulée suit les mouvements.
- Ne pas ajouter un deuxième système d'interaction concurrent.

### Étape C — Créer les cinq scènes d'expérience

Depuis Unity Editor, créer et sauvegarder :
- `Experience01`
- `Experience02`
- `Experience03`
- `Experience04`
- `Experience05`

Enregistrer les cinq scènes dans `Assets/Scenes/`. Ne pas fabriquer manuellement des fichiers Scene YAML.

### Étape D — Navigation

- Ajouter `ExperienceSceneRouter` à un objet de `MainMenu`.
- Assigner les noms exacts des cinq scènes dans l'Inspector.
- Relier les cinq boutons du menu aux méthodes `OpenExperience01` à `OpenExperience05`.
- Ajouter un bouton Retour au menu dans chaque expérience et le relier à `ReturnToMainMenu`.
- Ajouter les six scènes au Build Profile actif.
- Tester chaque transition dans l'éditeur.

### Étape E — Choisir le contenu des expériences

Pour chaque emplacement, décider ultérieurement s'il s'agit :
- d'une vidéo 360° ;
- d'une scène 3D interactive ;
- ou d'un autre format compatible avec le projet.

Ne pas importer de gros médias avant d'avoir choisi et testé les fichiers. Pour une scène vidéo, commencer par un court fichier MP4/H.264.

### Étape F — Interface et interactions VR

- Créer une interface lisible et confortable dans le casque.
- Choisir une seule méthode d'interaction compatible avec la configuration XR retenue.
- Tester les pointeurs, les boutons et la navigation avec Meta XR Simulator.
- Ne pas considérer les interactions comme validées tant que les clics simulés fonctionnent réellement.

### Étape G — Build et validation

- Vérifier les six scènes incluses dans le Build Profile Android.
- Construire une version Android.
- Tester la navigation, les médias et les interactions sur l'appareil cible.
- Corriger les erreurs avant la démonstration.

## 4. Règles de travail

- Avancer par une seule étape testable à la fois.
- Ne pas mélanger plusieurs systèmes d'interaction concurrents.
- Ne pas supposer qu'une vidéo lisible dans Windows fonctionnera automatiquement sur Android.
- Ne pas inclure les gros fichiers vidéo dans les commits.
- Regrouper les commits après validation d'une étape.

## 5. Critères de validation

Le projet sera prêt lorsque :
- le menu d'accueil s'ouvre correctement ;
- les cinq boutons ouvrent chacun leur scène prévue ;
- le retour au menu fonctionne depuis chaque scène ;
- les médias et interactions présents dans chaque scène fonctionnent sur la cible ;
- le Build Android démarre sans erreur bloquante.
