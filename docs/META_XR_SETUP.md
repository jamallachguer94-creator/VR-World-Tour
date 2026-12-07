# Meta XR setup — VR World Tour

This guide completes the camera tracking and controller-ray interaction setup. It uses the Meta XR packages already recorded in Packages/manifest.json:

- Meta XR All 210.0.0
- Meta XR Core SDK 210.0.0
- Meta XR Interaction SDK 210.0.0
- Meta XR Interaction SDK OVR 210.0.0
- OpenXR 1.16.1

## 1. Install the Meta XR rigs in all six scenes

1. Open the Unity project and wait until package import and script compilation finish.
2. In the Unity top menu, open **VR World Tour**.
3. Click **Install Meta XR Rig + UI in All 6 Scenes**.
4. Wait for the confirmation dialog. The tool looks up the installed OVRCameraRig and OVRComprehensiveInteractionRig prefabs, then updates MainMenu and Experience01 through Experience05.
5. The tool replaces the old standalone Main Camera, attaches the correct menu/return script to the Meta CenterEyeAnchor camera, and saves a World Space Canvas into each scene.

The tool does not edit the Android manifest, the app entry mode, or the OpenXR loader settings.

If Unity reports that a Meta prefab was not found, do not delete anything manually. Let Package Manager finish importing Meta XR All, then run the menu command again.

## 2. Enable ray interaction on each Canvas

The saved Canvas must be configured in the Editor so Meta's Quick Action can add and serialize its interaction components. Do this once in each of the six scenes:

1. Open Assets/Scenes/MainMenu.unity.
2. In the Hierarchy, expand OVRCameraRig and CenterEyeAnchor.
3. Select the child Canvas named WorldTour_MainMenuCanvas.
4. Right-click it and choose **Interaction SDK > Add Ray Interaction to Canvas**.
5. In the wizard, select **Fix All** if PointableCanvasModule is missing. Under **Add Required Interactors**, include **Controllers**. Choose **Create**.
6. Save the scene.
7. Repeat these steps in Experience01, Experience02, Experience03, Experience04, and Experience05, selecting the Canvas named Experience_ReturnCanvas.

Do not add a second OVRCameraRig or a second comprehensive interaction rig. The setup tool already adds one of each to every scene.

## 3. Test in Meta XR Simulator

1. Activate Meta XR Simulator from Unity's Meta toolbar control.
2. Start Play Mode.
3. In the Simulator's **Inputs** panel, choose **Controller** for the hand you want to test. Keep **Point & click** enabled to make the simulated controller ray follow the mouse.
4. Use the Simulator's **Input bindings** panel to verify the current mouse/keyboard bindings. The default keyboard-and-mouse profile uses W A S D to move and right-mouse drag to look around.
5. Point the controller ray at a card and press the configured trigger/click input. The card should highlight and open the corresponding experience.
6. In an experience scene, point at BACK TO MAIN MENU and activate it to return.

The Simulator is suitable for checking layout and interaction logic. Final head tracking and controller behavior still need to be verified on the target Meta Quest device.

## 4. What the setup changes

- The menu is positioned 1.6 m in front of the center-eye camera, with a smaller world-space scale so it is easier to read at a comfortable distance.
- The return button is positioned 1.5 m from the center-eye camera.
- The UI Canvas is saved in each scene rather than being created only during Play Mode. This is necessary so the Meta Ray Canvas Quick Action can add its components.
- At runtime, the scripts detect Meta's PointableCanvasModule and avoid adding a competing InputSystemUIInputModule.

If the Meta Quick Action is not present in the Hierarchy context menu, stop here and report the exact Unity Console error. Do not try to add guessed components by hand.
