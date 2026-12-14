# Handoff for Jamal

```
git clone https://github.com/jamallachguer94-creator/VR-World-Tour.git
cd VR-World-Tour
git checkout feat/vr-world-tour-upgrade
```

Open `UnityProject/` with Unity **6000.3.28f1**. Do not open this branch in 6000.6: it upgrades the project.
`main` is unchanged.

## What changed

- **Compile:** the project builds its scripts on 6000.3 again (packages and Quest settings restored).
- **Backrooms:** rebuilt with four moving creatures, sounds, red floor trail, 0/4 counter, locked exit and map.
- **Return to hub:** fixed. Entering the Backrooms used up the saved hub position, and a portal could re-enter itself.
- **Hub:** portal names, spacing, prompts, signs, landmarks. Portals no longer open when you walk past.
- **Movement:** acceleration, sprint, snap or smooth turn, correct eye height.

## Left for you

1. Copy the seven 360 MP4 files into `UnityProject/Assets/VRWorldTour/Media/360Videos/`, run
   **VR World Tour > Configure 360 Video Players**, and test portals 1, 2 and 4-7.
   The broken videos 04 and 06 are **not fixed**: see [video notes](docs/VIDEO_DIAGNOSTICS.md).
2. Build with **VR World Tour > Build Quest APK**. The APK build has **not been run**.
3. Test on the headset. **Nothing was tested on a headset** (sticks, buttons, hands, rays, frame rate, comfort).
4. Listen to the sounds: they are generated, and nobody has judged them by ear.

## Known limits

- Bacteria has no skeleton, so its legs do not walk; its textures are missing from the repository.
- Siren Head is heavy (about 215k triangles). If the frame rate drops in its hall, make a lighter model in a
  3D tool; automatic simplification opened holes.
- No AudioMixer and no NavMesh (paths use A* on the maze grid).

## Test on PC

**VR World Tour > Run Play Mode Smoke Test**, then read `UnityProject/Logs/playtest.txt`.
