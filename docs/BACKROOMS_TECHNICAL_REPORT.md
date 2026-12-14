# Backrooms (Experience03)

Built by `Assets/Editor/WorldTourBackroomsSetup.cs`; runtime code in `VRWorldTour/Scripts/Backrooms/`.
The maze data (`BackroomsMaze`) is shared by the geometry, the monster paths, the trail and the map.

## Creatures

| Room | Model | Height | Animation | Sound |
|---|---|---|---|---|
| 1 The Archive | `backrooms_liblary_entity.glb` | about 2.35 m | imported `Idle` clip plus code-driven limbs | ambient, steps, voice |
| 2 Storage | `Bacteria.fbx` | about 2.75 m | no skeleton or clips: code-driven body motion only, legs do not walk | own set |
| 3 Dark Office | `Zombie Scream.fbx` (Smiler) | about 2.2 m target | imported clip plus code-driven limbs; appears on entering | own set |
| 4 Broadcast Hall (6 m ceiling) | `siren_head.glb` | about 4.7 m | imported clip (does not move the legs) plus code-driven limbs | siren, static, heavy steps |

- States: idle, patrol, investigate, detect, pursue, search, return. Paths use A* on the cell grid (no NavMesh).
- Each creature stays in its room and one corridor cell around it, and keeps a distance from the player. No attacks.
- Sounds are synthesised by `Tools/generate_backrooms_assets.py` and play from 3D AudioSources. No AudioMixer.
- The Bacteria textures are not in the repository; a dark material is used.
- Siren Head uses its original mesh (about 215k triangles). Simplifying it opened holes, so it was left as is.

## Progression

- An encounter counts when the player can see the creature (in range, in view, no wall between).
- If it is missed, a hint appears after 14 s in the room and the encounter registers after 40 s, so the player cannot get stuck.
- The door is physically blocked until 4/4. Walking into it then returns to the hub automatically.
- Trail: red floor arrows along the path to the next room, then to the exit.

## Rendering

Vertex-baked lighting with a small custom shader (`VRWorldTour/VertexLit`) and one weak directional light.
Frame rate on Quest has **not** been measured.
