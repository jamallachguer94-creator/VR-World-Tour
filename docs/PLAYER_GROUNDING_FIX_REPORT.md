# Player falling / missing ground — investigation and fix

**Project:** VR World Tour  
**Branch:** `feature/ancient-portal-hub`  
**Unity version:** 6000.3.24f1  
**Status:** Repository-side fixes committed; Unity Editor / Meta Quest runtime verification is still required.

## Executive finding

The committed `MainMenu.unity` scene contained a malformed floor collider. The visual floor was a very wide, very thin primitive Cylinder, but its automatically generated collider was a `CapsuleCollider`. With the floor scaled to `(36, 0.17, 36)`, that capsule's radius is affected by the 36-unit horizontal scale. It does not describe the thin, flat floor mesh. This is the strongest confirmed explanation for the player failing to establish stable ground contact and being displaced/falling.

There was a second configuration weakness: the `CharacterController` on the `OVRCameraRig` was serialized with default values in the saved scene, while the intended body dimensions were only applied later in `WorldTourHubLocomotion.Awake()`. The original scene data therefore did not visibly describe the intended player collider.

A third weakness made the issue hard to diagnose: locomotion applied gravity but did not align the rig to the hub floor after the Meta tracking rig initialized.

## Evidence found in the repository

### 1. The saved floor collider was wrong

In `Assets/Scenes/MainMenu.unity` before the fix:

- GameObject: `Hub_Floor`
- Transform position: `(0, -0.17, 0)`
- Transform scale: `(36, 0.17, 36)`
- Collider component: `CapsuleCollider`
- Capsule radius: `0.5`
- Capsule height: `2`
- The floor's MeshFilter already referenced Unity's built-in Cylinder mesh (`fileID 10206`).

A capsule is not the correct collision shape for this flattened, wide floor. The visible floor mesh and its physics collider did not match.

### 2. The player rig was at the origin, but its saved collider used defaults

The `OVRCameraRig` prefab instance in `MainMenu.unity` has a root transform override at `(0, 0, 0)`.

The saved CharacterController previously had:

- Height: `2`
- Radius: `0.5`
- Center: `(0, 0, 0)`
- Skin width: `0.08`

The intended player body shape is:

- Height: `1.75`
- Radius: `0.28`
- Center: `(0, 0.875, 0)`
- Skin width: `0.04`
- Step offset: `0.25`

The new serialized values put the bottom of the controller at the rig root's Y position, which is intended to start at the floor.

### 3. Startup had no explicit grounding step

Before the fix, `WorldTourHubLocomotion` configured the CharacterController in `Awake()` and applied gravity in `Update()`, but it did not wait for the OVR tracking rig to initialize and then verify the rig's position against the actual floor collider.

## Changes committed to the feature branch

### A. Replace the floor CapsuleCollider with a MeshCollider

The current `MainMenu.unity` now uses a non-convex `MeshCollider` on `Hub_Floor`, referencing the exact same built-in Cylinder mesh already assigned to the floor's MeshFilter. The incorrect CapsuleCollider has been removed.

The editor generator (`WorldTourPortalHubSetup.cs`) also creates this MeshCollider whenever the hub is generated, so future regenerations keep the correction.

### B. Serialize the correct CharacterController dimensions

The current `MainMenu.unity` stores the intended 1.75 m x 0.28 m controller capsule and center Y = 0.875. The editor generator now sets the same values when it creates the hub, rather than relying only on runtime initialization.

### C. Align the spawn to the actual floor at startup

`WorldTourHubLocomotion` now waits for the OVR rig and physics scene to initialize. It finds `Hub_Floor`, raycasts directly against that collider (so the ceiling and portal frames cannot be mistaken for ground), then offsets the rig so the bottom of its CharacterController sits 2.5 cm above the hit point.

The Console should show a message similar to:

```text
VR World Tour spawn aligned to Hub_Floor at Y=0.000. Rig correction: 0.025 m.
```

If the floor object or collider is missing, or if the rig starts outside the floor's X/Z footprint, the script logs a specific error instead of silently continuing.

## Unity verification steps

1. In GitHub Desktop, switch to `feature/ancient-portal-hub`, click **Fetch origin**, then **Pull origin**. The scene file was updated directly on the branch as well as the scripts.
2. If GitHub Desktop reports a merge conflict in `MainMenu.unity`, stop and resolve that conflict before opening/saving the scene. Do not discard unrelated local assets.
3. Open `Assets/Scenes/MainMenu.unity` in Unity 6000.3.24f1 and wait for compilation.
4. Select `VRWorldTour_PortalHub/Hub_Floor` in the Hierarchy. Confirm it has a **MeshCollider**, its Mesh references the Cylinder mesh, and it has **no CapsuleCollider**.
5. Select `OVRCameraRig`. Confirm there is one enabled CharacterController with Height 1.75, Radius 0.28, Center Y 0.875 and Skin Width 0.04.
6. Confirm `WorldTourHubLocomotion` is enabled and `Align Spawn To Hub Floor` is enabled.
7. Enter Play Mode and inspect the Console for the spawn-alignment message. The player should remain at standing height and the controller should report grounded contact when standing on the floor.
8. Only after the Editor test is stable, build and install a fresh Android APK on the Quest. A previously installed APK still contains the old saved scene and scripts.

## If the player still falls after these changes

Check these items in Unity before changing more code:

- **Hub_Floor collider:** Is the MeshCollider enabled, non-convex, and assigned to the Cylinder mesh?
- **OVRCameraRig:** Is its CharacterController enabled and on the same root as `WorldTourHubLocomotion`?
- **Spawn alignment log:** Does the Console report a successful hit on `Hub_Floor`, or an error that the floor could not be found/hit?
- **Physics layers:** Make sure the floor layer is included in the CharacterController collision matrix and is not excluded by project layer settings.
- **Multiple player rigs:** Make sure there is only one active OVRCameraRig / player CharacterController in MainMenu.
- **Tracking origin:** Verify the Meta XR tracking origin is configured for the intended floor-level experience; do not compensate for an incorrect tracking origin by moving the visible floor.

## Scope and limitations

This report is based on the version-controlled Unity scene and scripts in the GitHub feature branch. I cannot run the Unity Editor or access the user's local Quest device from the repository connection. The collider and spawn-alignment fixes are committed, but actual Unity physics, Meta tracking-origin behaviour, and Quest runtime must be verified with the steps above.
