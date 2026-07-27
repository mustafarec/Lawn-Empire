# Lawn Empire

Mobile lawn-restoration game for Android and iOS, built with Unity 6.3 LTS and URP. The game is portrait-only (9:16), English-first, offline-first, and designed for one-thumb play.

## Open the Unity project

This is a Unity 6.3 LTS Universal 3D URP project. Add this repository folder in Unity Hub and open it; Unity will import the included `Packages/`, `ProjectSettings/`, and URP settings assets.

The project is portrait-only. Milestone 3B1 adds a second commercial job with ordered mowing and edge-trimming tasks while retaining `Prototype_Mowing` as the stable technical regression baseline.

## Vertical slice foundation

1. In Unity, run **Tools > Lawn Empire > Build Vertical Slice Foundation**.
2. Open `Boot` and enter Play Mode.
3. The flow loads `CompanyHub`, where the configured residential job can be accepted. Completing its reused mowing scene produces measured stars, cash, reputation, replay, and return-to-company results.
4. Progress is stored as versioned JSON under `Application.persistentDataPath`. Use **Tools > Lawn Empire > Development > Reset Local Save** only for development resets.

Generated vertical-slice content lives under `Assets/_Game/Data/VerticalSlice` and includes one customer, one property, one repeatable mowing job, reward/star criteria, a job catalog, and company-level thresholds. See [Vertical slice foundation](Docs/VERTICAL_SLICE_FOUNDATION.md) for rules and QA.

For Milestone 3B1, run **Tools > Lawn Empire > Build Milestone 3B1**. `CompanyHub` then shows Job 1 and the unlockable `Curb Appeal Cleanup`; Job 2 keeps the player in one property while switching from mowing to edge trimming. See [Milestone 3B1](Docs/MILESTONE_3B1.md) for architecture, balance, save migration, and autonomous QA.

## Mowing prototype

1. In Unity, run **Tools > Lawn Empire > Build Mowing Prototype**. The command safely creates or refreshes `Assets/_Game/Scenes/Prototype_Mowing.unity`, required configuration assets, shared placeholder materials, portrait UI, procedural mower, suburban environment, and Build Settings entry.
2. Open `Prototype_Mowing` and enter Play Mode.
3. Move with **WASD**, the **arrow keys**, or the lower-left virtual joystick. Crossing uncut grass increases the percentage; at the configurable 97% default threshold a short logical cleanup/overview presentation resolves the lawn to 100%.
4. Use the completion panel's **Mow Again** button to reset the lawn and mower without reloading the scene.

Designer-facing values live in `Assets/_Game/Data/Prototype`: lawn dimensions/cell size/completion threshold, mower speed/acceleration/cutting width, camera framing, and feedback rate limits. Development diagnostics are hidden by default but remain available through `PrototypeDebugPanel.enabledForDevelopment`. The prototype remains functional when no audio clip or haptic implementation is assigned.

Run Edit Mode and Play Mode tests from **Window > General > Test Runner**. The Edit Mode suite validates deterministic lawn state; Play Mode validates the reusable cut mask, generated presentation references, portrait safe-area layout, cleanup-to-100 completion/restart wiring, bounded camera framing, two automated mowing runs, 25 restarts, and stable object counts.

## Build

### Android

1. Install Android Build Support, Android SDK & NDK Tools, and OpenJDK through Unity Hub.
2. In **File > Build Profiles**, select Android, switch platform, confirm portrait orientation, then build an APK for local testing or an AAB for Play delivery.

### iOS

1. On macOS, install Unity iOS Build Support and a supported Xcode version.
2. In **File > Build Profiles**, select iOS, switch platform, and build the Xcode project.
3. Open the generated Xcode project, set signing, then archive and distribute from Xcode.

Windows can prepare the iOS Xcode project but cannot sign, archive, or submit it.

## Source control

Before the first asset commit, initialize Git if necessary and run `git lfs install`. `.gitattributes` tracks binary source art, models, audio, video, and Unity packages through LFS. Unity-generated `Library`, build output, IDE files, and local settings are ignored by `.gitignore`.

## References

- [Game vision](Docs/GAME_VISION.md)
- [Technical plan](Docs/TECHNICAL_PLAN.md)
- [Architecture decisions](Docs/DECISIONS.md)
- [Test plan](Docs/TEST_PLAN.md)
- [Presentation prototype](Docs/PRESENTATION_PROTOTYPE.md)
- [Vertical slice foundation](Docs/VERTICAL_SLICE_FOUNDATION.md)
- [Milestone 3B1](Docs/MILESTONE_3B1.md)
- [Repository rules](AGENTS.md)
