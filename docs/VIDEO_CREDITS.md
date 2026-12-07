# VR World Tour — Sources vidéo 360° et crédits

Les trois sources ci-dessous remplacent temporairement les contenus dont la projection posait problème dans Experience03, Experience04 et Experience06. Elles sont publiées comme vidéos 360° sur Wikimedia Commons.

## Experience03 — Virtual Plant Cell: Cell Explore

- Fichier local attendu : `VirtualPlantCell360.mp4`
- Source : [Wikimedia Commons — Virtual Plant Cell (360°)](https://commons.wikimedia.org/wiki/File:Virtual_Plant_Cell-_Cell_Explore,_2018._VPC_360%C2%B0_video_by_Plant_Energy_Biology.webm)
- Auteur/attribution : Plant Energy Biology.
- Licence : [Creative Commons Attribution 3.0 (CC BY 3.0)](https://creativecommons.org/licenses/by/3.0/).
- Durée/résolution de la source : 5 min 58 s, 3840 × 2048.
- Source téléchargée sur Commons : WebM VP9/Opus, environ 599 MB.
- Objet : visite éducative immersive de l'intérieur d'une cellule végétale.
- Changement prévu : transcodage en MP4/H.264 pour Unity ; indiquer ce changement dans les crédits.

## Experience04 — Earth 360: The Call of Science

- Fichier local attendu : `Earth360CallOfScience.mp4`
- Source : [Wikimedia Commons — Earth 360: The Call of Science](https://commons.wikimedia.org/wiki/File:Earth_360_Video_The_Call_of_Science.webm)
- Auteur/attribution : NASA Jet Propulsion Laboratory (NASA/JPL).
- Statut indiqué sur la page Commons : domaine public aux États-Unis, parce que la vidéo est attribuée à la NASA.
- Durée/résolution de la source : 8 min 38 s, 3840 × 2048.
- Source téléchargée sur Commons : WebM VP9/Opus, environ 933 MB.
- Objet : panorama scientifique sur la Terre, avec des chercheurs étudiant la glace au Groenland et les récifs coralliens à Hawaï.
- Note : vérifier toute mention de musique ou de contenu tiers présente dans le fichier/source avant une redistribution publique ; le statut public domain du contenu NASA n'annule pas automatiquement les droits tiers éventuels.
- Changement prévu : transcodage en MP4/H.264 pour Unity.

## Experience06 — Anıtkabir 360° panorama

- Fichier local attendu : `Anitkabir360.mp4`
- Source : [Wikimedia Commons — Anıtkabir 360° Panorama](https://commons.wikimedia.org/wiki/File:An%C4%B1tkabir_(_Atat%C3%BCrk_)_360_Derece_Video_Panorama_Gezinti_-_360_Degree_Video.webm)
- Auteur/attribution : 360TR.
- Licence : [Creative Commons Attribution 3.0 (CC BY 3.0)](https://creativecommons.org/licenses/by/3.0/).
- Durée/résolution de la source : 2 min 11 s, 3840 × 2048.
- Source téléchargée sur Commons : WebM VP9/Opus, environ 278 MB.
- Objet : visite panoramique 360° du mausolée d'Anıtkabir.
- Changement prévu : transcodage en MP4/H.264 pour Unity ; indiquer ce changement dans les crédits.

## Import Unity

1. Télécharger la source originale depuis la page Wikimedia Commons appropriée.
2. Convertir en MP4/H.264 sans recadrer, sans déformer le ratio et sans séparer les vues.
3. Utiliser exactement les noms de fichiers indiqués plus haut.
4. Placer les MP4 dans `UnityProject/Assets/VRWorldTour/Media/360Videos`.
5. Dans Unity, lancer `Repair Audio Import for All 360 Videos`, puis `Configure 360 Video Players in 6 Populated Scenes`.
6. Vérifier le rapport d'audit et tester le rendu dans Meta XR Simulator.

Ces pages confirment que les fichiers sont des vidéos 360°, mais ne fournissent pas toutes une déclaration explicite sur l'agencement stéréo. Le projet commence donc avec le layout Mono / None pour ces nouvelles sources ; valider le rendu visuel avant la livraison.
