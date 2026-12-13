# Meta Quest controller-driven hand visuals (Capsense)

Capsense uses the Quest Touch controller's capacitive sensors and button states to animate virtual fingers while the player is holding the physical controller. Meta supports both natural hand poses (hand without a visible controller) and controller-conforming hand poses.

## One scene setup

1. Open the scene and expand `OVRCameraRig > TrackingSpace`.
2. Select `OVRCameraRig` and locate its `OVRManager` component. Set **Controller Driven Hand Poses Type** to **Natural** so the virtual hand appears without a visible controller.
3. Under `RightHandAnchor`, locate `RightControllerInHandAnchor`. Drag the SDK prefab `OVRControllerPrefab` onto that anchor.
4. Under `RightControllerInHandAnchor`, locate `RightHandOnControllerAnchor`. Drag the SDK prefab `OVRHandPrefab` onto that anchor. Set its **Hand Type** to Right.
5. Repeat steps 3–4 under `LeftHandAnchor`: add `OVRControllerPrefab` under `LeftControllerInHandAnchor`, and `OVRHandPrefab` under `LeftHandOnControllerAnchor`. Set its **Hand Type** to Left.
6. For all four prefabs, set **Show State** to **Controller In Hand**.
7. On each `OVRControllerPrefab` / `OVRControllerHelper`, leave **Show When Hands Are Powered By Natural Controller Poses** unchecked. This keeps the physical controller mesh hidden while Natural hands are shown.

The `Hand Tracking Support` setting must allow **Controllers And Hands** for the Quest platform under Meta XR project settings. Apply the setup to the OVRCameraRig in each scene where hands should appear (MainMenu and Experience01–Experience07).

To display a virtual hand wrapped around a visible controller instead, set **Controller Driven Hand Poses Type** to **Conforming To Controller** and enable the controller prefab's natural-pose visibility option as needed.

Official Meta guide: https://developers.meta.com/vr/documentation/unity/unity-capsense/

## Important
- Capsense uses the OVRHand and controller prefabs from Meta XR; do not attach the project's combined `hands_model_rigged.glb` separately to both controller anchors.
- The Quest controller buttons and thumbsticks still provide input. The virtual hand is a visual pose driven by controller sensors, not a replacement for the controller.
- Verify hand visibility and finger poses in a real Quest build. Unity Editor Play Mode alone cannot confirm the headset's controller capacitive data.
