# Backrooms entity credits and import

The Backrooms level uses three downloadable Sketchfab models. Each source page lists a **Creative Commons Attribution (CC BY)** license. Keep the credits with the project and identify any modifications made for VR placement or scale.

| In-game entity | Creator / credit | Source |
|---|---|---|
| Smiler | Edward Johnson 3 (model credit: @lucaarcadu) | https://sketchfab.com/3d-models/smiler-backrooms-ea10d7f4750341f0ada6a12a6530014a |
| Bacteria Lifeform | Vhsvince | https://sketchfab.com/3d-models/bacteria-lifeform-backrooms-0d481d63f87d40e9bbcab60902ddf10a |
| Library Entity | wilderberry5150 | https://sketchfab.com/3d-models/backrooms-liblary-entity-17d29261e2ee47e78c8aab819c874e85 |

## Import the models

Download each model from its original Sketchfab page using the site's Download 3D Model option. Extract the archive and keep the model file with its accompanying textures/material files. Import each model under its matching folder:

- `Assets/VRWorldTour/Art/BackroomsEntities/Smiler/`
- `Assets/VRWorldTour/Art/BackroomsEntities/BacteriaLifeform/`
- `Assets/VRWorldTour/Art/BackroomsEntities/LibraryEntity/`

The original filenames can remain unchanged; the scene generator searches each folder for a compatible model asset. After Unity finishes importing all three models, run **VR World Tour > Replace Experience03 With Backrooms** again. The generator replaces the temporary placeholders with the imported models, normalizes their approximate heights, disables their colliders, and makes them passively turn toward the player's head. They do not chase or attack.

The Sketchfab model files are not bundled in this repository. They must be downloaded from the creators' pages and imported locally. The project's scale and placement adjustments are modifications for this VR scene.
