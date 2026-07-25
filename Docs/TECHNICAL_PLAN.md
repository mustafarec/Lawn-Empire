# Technical Plan

## Target baseline

| Area | Decision |
| --- | --- |
| Engine | Unity 6.3 LTS |
| Rendering | Universal Render Pipeline (URP) |
| Language | C# |
| Devices | Android and iOS |
| Orientation | Portrait 9:16 |
| Input | One-thumb touch, with editor mouse fallback |
| Connectivity | Offline-first; no backend in this scope |
| Performance | 60 FPS on mid-range devices; 30 FPS minimum on lower-end devices |

## Project layout

`Assets/_Game` is the application boundary:

- `Art`, `Audio`: authored runtime assets.
- `Data`: ScriptableObject content and other game data assets.
- `Editor`: Editor-only automation, including safe scene/prefab creation tools when needed.
- `Gameplay/Lawn`, `Gameplay/Tools`, `Gameplay/Jobs`, `Gameplay/Player`: gameplay rules grouped by domain.
- `Input`, `Services`, `UI`, `Utilities`: adapters and shared support, kept separate from gameplay rules.
- `Scenes`: Boot, MainMenu, and Prototype_Mowing scene assets.
- `Tests/EditMode`, `Tests/PlayMode`: Unity Test Framework assemblies and tests.

## Architecture direction

- Game rules are plain, deterministic C# where they do not need a Unity lifecycle; MonoBehaviours adapt those rules to scene objects.
- ScriptableObjects hold configurable tool, job, reward, and lawn content. They should not own mutable per-session state.
- UI renders state and sends intent; it does not calculate lawn progress, rewards, or save data.
- Input converts touch/editor input into player intent; gameplay remains input-device agnostic.
- A narrowly scoped service may own persistence or scene flow. Avoid a global service locator or singleton-per-system pattern.
- Save data will be local and versioned before any player progress ships. Its storage format and migration policy will be decided when persistence is first implemented.

## Initial scene contract

| Scene | Purpose | Initial contents |
| --- | --- | --- |
| `Boot` | Minimal startup handoff | Loads or validates local state, then routes to MainMenu. No gameplay. |
| `MainMenu` | Entry point | Start/prototype navigation and settings entry; no yard simulation. |
| `Prototype_Mowing` | Vertical-slice sandbox | One contained yard used to validate mowing, touch input, camera, feedback, and performance. |

Scenes are documented only in this task. Create them with Unity Editor tooling later; do not hand-author scene YAML.

## Package recommendations (do not install yet)

| Package or built-in feature | Why | Status |
| --- | --- | --- |
| Input System | Unity's recommended modern input path; supports touch and editor fallback. | Install before input implementation. |
| Unity Test Framework | Edit Mode and Play Mode tests. | Enable/use when the first test assembly is added. |
| Cinemachine | Consider only if the prototype needs camera composition beyond one small follow script. | Deferred; no package yet. |
| Adaptive Performance | Consider after profiling real Android devices and only if adaptive quality controls are needed. | Deferred; no package yet. |
| URP, uGUI/UI Toolkit, AudioMixer | Built-in/template capabilities for rendering, runtime UI, and audio mixing. | Use native features first. |

Select released versions compatible with Unity 6.3 in Package Manager at installation time; this plan intentionally pins no unverified package versions. No third-party package is approved.

## Performance guardrails

- Profile actual Android and iOS devices before adding optimization systems.
- Keep the prototype's draw calls, texture memory, overdraw, particles, shadows, and physics budget visible in the Unity Profiler and Frame Debugger.
- Prefer baked/static environment lighting where it meets the visual goal; cap expensive real-time effects per device tier only after measurements.
- Validate portrait safe areas and sustained thermal performance, not only Editor frame rate.

## Git LFS policy

Git LFS is installed on this development machine and should be active before binary content is committed. `.gitattributes` tracks: `psd`, `psb`, `tga`, `png`, `jpg`, `jpeg`, `exr`, `fbx`, `blend`, `wav`, `mp3`, `ogg`, `mp4`, `mov`, and `unitypackage` files.

Keep C#, `.meta`, `.asset`, `.unity`, and `.prefab` files in normal Git so diffs and merges remain reviewable. Do not put generated builds in source control.
