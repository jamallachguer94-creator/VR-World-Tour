# Plan du projet VR World Tour

## 1. Objectif

Construire une expérience VR fluide avec un seul parcours :

1. Lire la vidéo NASA en 360°.
2. Passer à la vidéo New York en 360°.
3. Passer à la scène 3D interactive préparée par le collaborateur.

Le menu d'accueil permettra ensuite de relancer le parcours ou d'accéder aux expériences disponibles.

## 2. Ce que l'utilisateur pourra faire

### Dans les vidéos 360°

- Regarder autour de lui en bougeant la tête.
- Lancer, mettre en pause et reprendre la lecture.
- Passer à la vidéo précédente ou suivante.
- Revenir à la première vidéo.

La vidéo reste un enregistrement : elle ne donne pas de déplacement libre dans le lieu filmé.

### Dans la scène 3D interactive

- Regarder autour de lui.
- Se déplacer dans l'environnement si le collaborateur fournit une scène prévue pour cela.
- Utiliser les interactions que nous validerons avec lui.

## 3. Organisation des scènes Unity

| Scène | Rôle |
|---|---|
| `MainMenu` | Menu d'accueil et accès au parcours |
| `VideoJourney` | Lecture des vidéos NASA et New York, avec les commandes |
| `InteractiveExperience` | Point d'intégration de la scène 3D du collaborateur |

Les scènes ne seront ajoutées à la liste de build qu'après un test dans Unity.

## 4. Étapes de réalisation

### Étape A — Projet Unity propre

- Cloner le dépôt avec GitHub Desktop.
- Dans Unity Hub, faire **Add > Add project from disk** et sélectionner le dossier `UnityProject/`.
- Ouvrir le projet avec Unity Editor `6000.3.10f1`.
- Vérifier que le projet s'ouvre et que la scène vide passe en Play Mode.

### Étape B — XR de base

- Installer XR Plug-in Management et le fournisseur OpenXR.
- Activer OpenXR pour Android/Meta Quest.
- Installer les packages d'interaction nécessaires après validation des versions dans Package Manager.
- Activer le Meta XR Simulator autonome et vérifier que la caméra simulée fonctionne.

### Étape C — Premier test vidéo

- Créer une scène de test avec un Video Player.
- Afficher le flux dans une sphère ou un skybox panoramique 360°.
- Vérifier l'orientation de l'image et la rotation de la tête.
- Tester un court fichier MP4 H.264 avant d'importer les vidéos complètes.

### Étape D — Playlist

- Ajouter NASA et New York à la playlist.
- Ajouter Previous, Play/Pause et Next.
- Vérifier le passage entre les vidéos, y compris le passage de la deuxième vidéo à la scène interactive.
- Afficher un message clair en cas de vidéo manquante ou impossible à lire.

### Étape E — Interface VR

- Créer une interface lisible et confortable dans le casque.
- Rendre les boutons utilisables avec les contrôleurs.
- Tester les clics dans Meta XR Simulator.
- Ne pas considérer l'interface validée tant que les clics simulés fonctionnent réellement.

### Étape F — Intégration 3D

- Recevoir la scène du collaborateur et vérifier sa version Unity.
- Vérifier les dépendances, les matériaux, les scripts et les contrôles.
- Intégrer la scène sans remplacer les scènes déjà validées.
- Relier le bouton Next à la scène interactive.

### Étape G — Build et validation

- Ajouter les scènes finales aux Build Profiles.
- Construire une version Android.
- Vérifier la lecture vidéo, les commandes et le passage entre les scènes.
- Faire un dernier test sur un appareil cible avant de considérer le projet terminé.

## 5. Règles pour éviter les problèmes précédents

- Avancer par une seule étape testable à la fois.
- Ne pas ajouter plusieurs systèmes d'interaction concurrents.
- Ne pas ajouter un ancien package Meta XR Simulator : utiliser l'application autonome actuelle.
- Tester d'abord avec une courte vidéo H.264.
- Ne pas inclure les gros fichiers vidéo dans les commits.
- Faire des commits regroupés lorsque l'étape est vérifiée, plutôt qu'un commit pour chaque petite modification.

## 6. Critères de validation

Le projet est prêt pour la démonstration lorsque :

- Le lancement ouvre le bon parcours.
- La vidéo 360° est visible tout autour de l'utilisateur.
- La tête simulée contrôle correctement la vue.
- Les boutons répondent aux contrôleurs simulés.
- Previous, Play/Pause et Next fonctionnent.
- Le passage NASA → New York → scène 3D fonctionne.
- La scène du collaborateur ne présente pas d'erreurs bloquantes.
- Le build Android est vérifié sur l'appareil cible.
