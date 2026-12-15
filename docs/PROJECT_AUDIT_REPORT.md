# Project audit

Starting point: commit `32780d5` (backed up as branch `backup/before-claude-20261214`).

## Found and fixed

| Problem | Fix |
|---|---|
| Last commit moved the project to Unity 6000.6; it did not compile on 6000.3 (4 errors) and lost the Quest feature setting | Restored 6000.3 packages and XR settings from `75d6491`, fixed the four `FindObjectsByType` calls |
| Entering the Backrooms applied the saved **hub** position to the player and used it up, so the later return was wrong | The router restores the pose only when loading MainMenu |
| Returning could put the player back into the portal and re-enter it at once | Portals stay disarmed during transitions and until the player steps away |
| Portals opened by walking past | Player must be within 1.7 m, face the portal and wait 1.5 s (or press trigger) |
| Gap in the south wall at the maze start let the player walk out | Outer boundary closed |
| Backrooms monsters stood still and only looked at the player | Replaced by four moving creatures |
| Eye height raised by an extra 0.22 m | Offset removed; floor-level tracking used |
| Portal cards showed placeholder text | Real names and descriptions |

## Not fixed or not checkable

- The seven 360 MP4 files are absent, so experiences 01, 02 and 04-07 cannot be tested.
- No headset test: comfort, frame rate, controller buttons, hand visuals, Meta rays.
- `ExperienceSceneRouter` still expects exactly seven experiences.
- `BackroomsWatcherLookAt.cs` is no longer used but was kept.
- Older files in `docs/` describe earlier states of the project.

## Checks run

- All 8 build scenes opened by `WorldTourValidation`: no missing scripts, prefabs or materials, one AudioListener each.
- `WorldTourPlayTest`: hub, all seven portal approaches, the full Backrooms route and the return.
