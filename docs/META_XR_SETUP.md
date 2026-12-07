# Meta XR setup — VR World Tour

This guide completes head tracking and controller-ray interaction using the Meta XR packages recorded in Packages/manifest.json:

- Meta XR All 210.0.0
- Meta XR Core SDK 210.0.0
- Meta XR Interaction SDK 210.0.0
- Meta XR Interaction SDK OVR 210.0.0
- OpenXR 1.16.1

## 1. Install the Meta camera rig and save the UI canvases

1. Open the Unity project and wait until package import and script compilation finish.
2. In the Unity top menu, open **VR World Tour**.
3. Click **Install Meta XR Camera Rig + UI in All 6 Scenes**.
4. Wait for the confirmation dialog. The tool locates the OVRCameraRig prefab in the installed Meta XR Core SDK, then updates MainMenu and Experience01 through Experience05.
5. The tool removes each old standalone Main Camera, adds the Meta OVRCameraRig if it is not already present, attaches the menu/return script to the CenterEyeAnchor camera, and saves a World Space Canvas into each scene.

If Unity reports that the OVRCameraRig prefab was not found, do not delete anything manually. Let Meta XR All finish importing, then run the menu command again.

## 2. Add the Comprehensive Interaction Rig in each scene

Use Meta's official Quick Action because it resolves the rig's camera references and required components.

For each of the six scenes:

1. Open the scene.
2. In the top menu, select **GameObject > Interaction SDK > Add OVR Comprehensive Interaction Rig**. You can also right-click in the Hierarchy and choose the same action under **Interaction SDK**.
3. The wizard should find the existing OVRCameraRig. If it does not, use **Fix All** to assign/create the Camera Rig dependency.
4. Keep **Generate As Editable Copy** enabled, then click **Create**.
5. Confirm that **OVRComprehensiveInteractionRig** appears as a child of **OVRCameraRig**.
6. Save the scene.

Repeat in MainMenu, Experience01, Experience02, Experience03, Experience04, and Experience05. Do not create a second OVRCameraRig if one already exists.

## 3. Enable controller-ray interaction on each Canvas

For each of the six scenes:

1. In MainMenu, expand **OVRCameraRig > TrackingSpace > CenterEyeAnchor** in the Hierarchy.
2. Select the Canvas named **WorldTour_MainMenuCanvas**.
3. Right-click the Canvas and choose **Interaction SDK > Add Ray Interaction to Canvas**.
4. If the wizard reports a missing **PointableCanvasModule**, select **Fix** or **Fix All**.
5. Under **Add Required Interactors**, include **Controllers**. Select **Create** and save the scene.
6. In Experience01 through Experience05, repeat on the Canvas named **Experience_ReturnCanvas**.

The wizard adds and wires the required UI components. Do not manually add a second PointableCanvasModule or a second UI input module if the wizard has already created them.

## 4. Test with Meta XR Simulator

1. Launch the standalone Meta XR Simulator from Unity.
2. In its Inputs panel, choose **Controller** for the hand you want to test.
3. Expand **Keyboard and mouse** and enable **Point & click**. The simulated controller ray then follows the mouse cursor.
4. Use the Input bindings panel if you need to check which mouse/keyboard action activates the controller.
5. Start Play Mode. Point the ray at a menu card and activate the configured click/trigger input.
6. The selected card should open its matching experience. In that scene, point at **BACK TO MAIN MENU** and activate it to return.

For head movement in the Simulator, use the keyboard-and-mouse controls shown by its Input bindings panel. The current default profile uses W A S D to move, right-mouse drag to look around, and arrow keys to rotate.

Final tracking and controller behavior must still be verified on the target Meta Quest device.

## 5. Layout values

- Main menu: 1.15 m in front of CenterEyeAnchor, with a larger 0.00085 world scale.
- Return button: 1.05 m in front of CenterEyeAnchor, with a 0.001 world scale.
- These poses are reapplied at runtime and by the editor helper, even when the Canvas already exists in the saved scene.
- Both canvases are saved into the scenes, so the Interaction SDK Quick Actions can add persistent interaction components.

The setup tool does not edit AndroidManifest.xml, the Android application entry mode, or the OpenXR loader settings.


## 6. Troubleshooting: controller moves but ray is missing

If the simulated controller follows the mouse but no laser/ray is visible after entering an experience scene:

1. Confirm Point & click remains enabled.
2. Confirm Action input and the matching Left/Right input refer to the same controller.
3. Enable ISDK pointer offset.
4. In the active experience scene, expand OVRCameraRig and confirm OVRComprehensiveInteractionRig is a child of it.
5. Select the scene's EventSystem. Confirm there is one PointableCanvasModule. Meta documents that it should be the highest-priority (first) input module or have exclusive mode enabled.
6. Select Experience_ReturnCanvas and confirm the Ray Interaction Quick Action components are present.

Do not add duplicate rigs, PointableCanvasModules, or UI input modules while diagnosing. If the ray is still missing, capture the active experience scene's Hierarchy and the EventSystem Inspector.
