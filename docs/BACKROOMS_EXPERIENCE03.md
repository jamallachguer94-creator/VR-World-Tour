# Experience03 — THE BACKROOMS

Experience03 is an interactive seated first-person VR maze for Meta Quest 3. It replaces the old 360-degree video slot.

## Install the replacement

1. Pull the latest `fix/triangular-trip-single-model-passage` branch in GitHub Desktop.
2. Open `UnityProject` with Unity 6000.3.24f1 and wait for script compilation to finish.
3. From the Unity top menu choose **VR World Tour > Replace Experience03 With Backrooms**.
4. Wait for the setup dialog to confirm the scene has been saved.
5. Run **VR World Tour > Audit Seven-Experience Project**.

The setup tool removes the old Experience03 video and environment content. It preserves the existing `OVRCameraRig`, its tracked controller/hand models, the scene router and Meta XR EventSystem / ray-canvas infrastructure. It then saves the new procedural environment and generated materials into the Unity project.

## Environment

- Seven-by-seven connected maze with corridor and room-like openings.
- Yellow aged walls, darker carpet, low ceiling and fluorescent panels.
- Point lights without real-time shadows to reduce Quest GPU cost.
- Desk, cabinet and storage props to break up repeated corridors.
- Three human-like silhouettes placed along the route. They remain in place and turn their bodies/heads to watch the player; they do not attack, chase or collide.
- A quiet original fluorescent hum generated at runtime.
- Exit door with a BACK prompt that appears when the player gets close.

## Seated controls

| Input | Action |
|---|---|
| Headset tracking | Look around naturally |
| Left controller thumbstick | Smooth forward/back/strafe movement |
| Right controller thumbstick | 30° snap turning |
| Right controller A button near exit | Return to the portal hub |
| Editor: WASD | Move |
| Editor: hold right mouse button | Look around |
| Editor: E near exit | Return to the portal hub |

The player does not need to stand or walk physically. Movement is artificial joystick locomotion; keep the play area clear and stop if the experience feels uncomfortable.

## Portal transition and videos

The router treats Experience03 as an interactive destination and uses the normal fade transition rather than waiting for a 360 video to prepare. Experience01, 02, 04, 05, 06 and 07 keep the existing synchronized video-ready passage.

The video setup and audio repair tools now target six MP4 scenes only. The seven-slot menu still contains all seven destinations.

## Validation limits

Run the project audit after generating the scene. Then use Editor Play Mode for a quick keyboard check and make an Android build to validate the real Meta Quest 3 tracking, A-button mapping, frame rate, audio and seated comfort. The repository-side source change cannot replace a physical headset test.
