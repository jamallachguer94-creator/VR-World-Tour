# 3D portal hub setup

This feature branch adds a generated 3D destination hub to the existing `MainMenu` scene.

## What the generator creates

Use **VR World Tour > Create 3D Portal Hub** in Unity. The display names and description placeholders are currently defined in the `PortalDisplayNames` and `WorldDescriptions` arrays in `WorldTourPortalHubSetup.cs` so they can be replaced later.

The editor tool:
- Replaces the head-locked seven-card menu with seven world-anchored portal locations.
- Builds a circular stone platform, a central floor design, seven approach paths and simple perimeter columns.
- Places seven portals across a wider 168-degree forward arc with more space between stations and longer approach paths.
- Adds a smaller, inward-facing 3D destination title above each gate.
- Adds a parchment-style information card beside each gate. Its paper and text stay hidden until the controller ray reaches the small `AIM HERE • INFO` hotspot, then fade in smoothly. The same card is the controller-select action.
- Adds a larger animated elliptical energy halo in a unique color for each portal; rings rotate slowly, pulse gently and brighten on controller hover.
- Reuses the existing Meta Interaction SDK Canvas `Surface` helper for controller-ray selection.
- Connects each plaque to `Experience01` through `Experience07`.
- Adds Quest controller locomotion (left stick), snap turning (right stick) and right-controller ray teleport to floor positions.
- Adds a five-second minimum portal transition between the hub and each destination, loading the scene and preparing its 360 video behind the fade before revealing playback.
- Adds desktop Play Mode preview controls: WASD movement, Shift sprint, hold right mouse to look, and left-click to teleport toward the Game view centre.
- Adds an original generated ambient music loop (soft sustained chords and sparse chimes); no music download is required.

The generator is rerunnable: it removes its previous `VRWorldTour_PortalHub` and replaces it. It also removes the old menu canvas only after cloning its Meta `Surface` helper into the seven new plaques.

## Import the Ancient Portal Frame

Selected asset:

- Model: [Ancient portal frame](https://sketchfab.com/3d-models/ancient-portal-frame-934bbd85eb4041128a1fa4cde8ac0ea9)
- Creator: **losdayver**
- Sketchfab license shown on the model page: **CC Attribution**
- Source model statistics shown on Sketchfab: **48.5k triangles / 27.5k vertices**

Download the model from Sketchfab and import it into Unity. Keep the downloaded source in your local project; do not assume the repository contains the asset.

Suggested local folder:
`Assets/VRWorldTour/Art/Portal/`

Create a prefab from the imported model (drag the model from the Project window into the scene, adjust its scale/rotation if needed, then drag the adjusted root back into the Project window to create a prefab).

The portal prefab should ideally:
- Have its pivot near the center of the base.
- Face toward its local +Z direction.
- Have its base at local Y = 0.
- Keep the gate frame separate from any optional animated or emissive portal insert.

If the imported model faces the wrong direction or is too large, create a parent GameObject, rotate/scale the model as its child, and make that parent the prefab root. This avoids changing the original imported mesh.

### Performance note

Seven unoptimized copies of a 48.5k-triangle model represent about **339,500 visible triangles** before the rest of the scene. That may be workable, but it must be measured on the target Quest device. If frame rate is low, create a lower-detail version of the gate (for example, simplify hidden rear surfaces and small stone details), use shared materials, and consider LODs. Do not rely on the Unity Editor Game view as the final performance test.

## Generate the hub

1. Switch GitHub Desktop to the `feature/ancient-portal-hub` branch and pull.
2. Open the project with Unity **6000.3.24f1** and wait for scripts to compile.
3. Open `Assets/Scenes/MainMenu.unity`.
4. Select **VR World Tour > Create 3D Portal Hub**.
5. Drag your Ancient Portal Frame prefab into **Portal Prefab**.
6. Start with **Portal Model Scale = 1**. Adjust it in the wizard if the imported model's scale is different.
7. Click **Generate Hub** and save the scene when prompted.
8. Enter Play Mode and check the hub from the player start position.

Start with **Auto Fit Portal Height** enabled and **Target Portal Height = 3.2 m**. The generator reads the visible renderers in the imported GLB, scales the gate to the target height, centers its visible bounds over the portal anchor and aligns the bottom of the model with the floor. The original GLB root rotation and scale are retained as the starting transform. Each portal also receives a 3D title above the arch, a parchment information panel beside it, and a distinct animated halo color.

The floor uses a non-convex MeshCollider assigned to the generated cylinder mesh. The primitive cylinder's default CapsuleCollider is removed because its non-uniform scale would create an unreliable collision shape for a thin, wide platform.

You can leave **Portal Prefab** empty to generate temporary stone-frame placeholders while arranging the scene.

### Gate labels and parchment description cards

Every portal gets a smaller, inward-facing 3D TextMesh title above the frame. The title is visible at all times. Beside it is a parchment-style panel containing a temporary field-note number, a short editable placeholder description and a `PRESS TRIGGER TO ENTER` footer. The parchment and its copy are hidden by default; point the controller ray at the small `AIM HERE • INFO` cue beside the gate and the card softly fades in. The card remains raycastable while hidden, and pressing the controller trigger opens that destination. The labels are `DESTINATION 01` through `DESTINATION 07`; replace the `PortalDisplayNames` and `WorldDescriptions` arrays in `WorldTourPortalHubSetup.cs` when the final copy is ready.

The seven gates use different accent colors (blue, green, coral, cyan, orange, violet and gold). Their elliptical line halos are sized from the imported model bounds, slowly rotate, pulse and brighten when the controller ray hovers over the paper card.

### Player floor collision and spawn grounding

The generated `Hub_Floor` uses a non-convex MeshCollider assigned to the same Cylinder mesh as its MeshFilter. Do not replace this with the primitive cylinder's default CapsuleCollider: the floor is scaled very wide and thin, so that capsule would be geometrically incorrect.

The `OVRCameraRig` root has a CharacterController set to Height 1.75, Radius 0.28, Center (0, 0.875, 0), Skin Width 0.04 and Step Offset 0.25. On startup, `WorldTourHubLocomotion` waits for the OVR rig/physics to initialize, raycasts directly against `Hub_Floor`, and aligns the bottom of the controller 2.5 cm above the floor. A successful alignment is printed in the Unity Console. See [PLAYER_GROUNDING_FIX_REPORT.md](PLAYER_GROUNDING_FIX_REPORT.md) for the investigation and troubleshooting checklist.

### Enclosed animated auditorium

No extra environment asset is required. The editor tool generates the room shell and its ceiling visuals locally:

- A lower cylindrical wall joins a hemispherical roof, making the hub visually enclosed instead of leaving the sky exposed.
- The roof is visible from inside because the generated mesh faces inward.
- A procedural LED-style texture scrolls slowly across the ceiling.
- Two layers of cyan/violet latitude, meridian and wall projection lines drift in opposite directions and pulse gently.
- Luminous floor rings and perimeter pilasters complete the auditorium.

The style takes inspiration from the wraparound LED display concept of the Las Vegas Sphere, but it is an original procedural Unity environment rather than a copy of its architecture or display content.

The generated PNG texture, dome mesh and materials are saved under `Assets/VRWorldTour/Generated/` and are created locally by the wizard.

## Controls

### In Unity Editor Play Mode (desktop preview)

Click inside the **Game** tab so it has focus:

- **W / A / S / D:** move around the auditorium.
- **Hold right mouse button and move the mouse:** look up, down and around.
- **Left Shift:** sprint.
- **Escape:** release the mouse cursor.

The desktop look controls only run in the Unity Editor while the application is playing. They are intended for checking the dome and room from the Game view, not as a replacement for VR head tracking.

### In VR on Quest

- **Left controller thumbstick:** smooth movement around the hub.
- **Right controller thumbstick left/right:** snap turn.
- **Right controller ray + A button:** aim at the floor to show the cyan landing marker, then press A to teleport. The ray only accepts upward-facing floor surfaces; walls and the roof block teleporting.
- **Controller ray over `AIM HERE • INFO`:** reveal the parchment card. Press the right trigger while aiming at the card to enter that destination.
- `WorldTourHubLocomotion` controls smooth movement and turning; `WorldTourHubTeleport` controls ray teleport. Both are attached to `OVRCameraRig` by the hub generator.

### In desktop Play Mode

- **W / A / S / D:** move; **Left Shift:** sprint.
- **Hold right mouse and move:** look around.
- **Left-click:** teleport toward the centre of the Game view, if the centre ray hits the floor.

### Ambient music

The generator adds `WorldTourAmbientMusic` and an `AudioSource` to the hub root. The script synthesizes a gentle 24-second ambient loop at runtime using warm sustained chords and sparse bell-like notes. The source is 2D (non-spatial) so it remains evenly audible as the player moves around the room. Volume is adjustable on the `WorldTourAmbientMusic` component in the Inspector. No external music file is needed.

Movement and teleporting are only enabled in the 3D hub. The 360 video scenes remain fixed-position video experiences: users can look around, but the video does not contain a walkable 3D reconstruction of the filmed location.

### Gate-to-video mapping and transition

Each gate has an index from 0 to 6. The router maps those indices in order to `Experience01` through `Experience07`, with one scene/video player per gate:

| Gate | Destination scene | Configured video |
|---|---|---|
| 01 | `Experience01` | NASA — Astronaut Training / Space Walk |
| 02 | `Experience02` | Luzern–Interlaken Express |
| 03 | `Experience03` | 360 It |
| 04 | `Experience04` | BBC 360° VR Spacewalk |
| 05 | `Experience05` | SpongeBob — Krusty Krab |
| 06 | `Experience06` | Granny VR 360 |
| 07 | `Experience07` | Anitkabir 360 |

These scene/video assignments are defined by `ExperienceSceneRouter` and `WorldTour360VideoSceneSetup`. Make sure all seven clips are imported and all seven experience scenes are present in the active Build Profile.

When a gate is selected, its halo pulses and a full-screen portal overlay begins. Unity fades to black, loads the assigned scene, asks `Video360ExperienceController` to prepare that scene's own clip, starts playback when preparation completes, then fades into the panoramic view. The transition lasts at least five seconds; it can take longer if a large video needs more time to prepare. If a scene's video is missing or fails to prepare, Unity logs an error rather than pretending the video is ready.

## Controller interaction troubleshooting

The generator finds and saves the complete nested `ISDK_RayCanvasInteraction` helper from `WorldTour_MainMenuCanvas` as `Assets/VRWorldTour/Generated/Prefabs/WorldTour_MetaRayCanvasInteraction.prefab`. It then clones this full helper for every destination plaque, including its `PointableCanvas`, `PointableCanvasElement` and `Surface` children. Each cloned `PointableCanvas` is reconnected to its own generated world-space plaque Canvas and the Surface bounds are resized.

The saved helper prefab makes later hub regeneration safe after the original head-locked menu Canvas has been removed.

If you generated the hub with an earlier version that logged “Meta Ray Canvas Surface template was not found”, the original menu Canvas may already have been removed before the reusable helper prefab was saved. In that case:

1. Save any other work, then open GitHub Desktop.
2. In the **Changes** tab, locate only `UnityProject/Assets/Scenes/MainMenu.unity`.
3. Right-click that file and choose **Discard changes**. Do not discard the imported portal prefab or other Assets.
4. Return to Unity and reopen `Assets/Scenes/MainMenu.unity` from the Project window. Confirm the original Canvas is back.
5. Pull the latest feature branch and run the hub generator again. It will save the Meta interaction helper prefab before removing the menu.

Do not manually add seven incomplete Surface objects.

Test on the Meta Quest headset after testing in Meta XR Simulator. Confirm that every plaque can be selected and that the scene routing returns to the correct seven destinations.

## Current scope and limitations

This branch adds the hub generator, inward-facing 3D titles, hover-revealed parchment cards, distinct portal halos, right-controller floor teleport, desktop preview controls, original ambient music and a five-second-minimum scene/video transition. Unity compilation, Quest ray interaction, teleport behaviour, video preparation and headset performance still need local testing.

## Asset attribution

When using or distributing the Sketchfab model, include attribution to **losdayver** and link to the [original Sketchfab model page](https://sketchfab.com/3d-models/ancient-portal-frame-934bbd85eb4041128a1fa4cde8ac0ea9). Follow the CC Attribution terms shown on that page, including crediting the creator, identifying the source/license, and indicating changes if you modify the model.
