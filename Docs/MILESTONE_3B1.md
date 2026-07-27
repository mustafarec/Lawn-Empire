# Milestone 3B1: Multi-Task Jobs and Edge Trimming

## Scope

Milestone 3B1 contains exactly two playable commercial jobs:

| Job | Tasks | Unlock | Prototype balance |
| --- | --- | --- | --- |
| Front Yard Revival | Mowing | Available on a clean profile | Existing Milestone 3A values |
| Curb Appeal Cleanup | Mowing, then Edge Trimming | Complete Job 1 and reach 20 reputation | 240 s par, 310 m total tool-distance target, $160 base, $20/additional star, $60 first bonus, 30 first reputation, 3 repeat reputation |

The values are clear prototype tuning, not final economy balance.

## Multi-task architecture

`JobDefinition.RequiredTasks` is the ordered source of truth. `JobTaskCoordinator` activates one matching `IJobTaskController`, prevents repeat completion, pauses during the short task transition, and completes the job only after the ordered sequence finishes. `IJobTaskProgressSource` exposes normalized task progress; the HUD only renders task/overall progress and never decides completion.

`MowingJobTaskController` adapts the existing `PrototypeGameFlow`. `EdgeTrimmingTaskController` owns the edge-task adapter. A `ToolRuntimeContext` carries the active session and local analytics boundary. Replay reloads the commercial scene, rebuilding both tasks from clean runtime state. `Prototype_Mowing` has no coordinator and remains independent.

## Edge trimming

`EdgePathDefinition` stores ordered world-space paths, logical segment length, and the 95% default threshold. It creates a non-MonoBehaviour `EdgeState` that:

- starts and resets untrimmed;
- counts each segment once;
- safely rejects invalid indices;
- queries only pre-indexed nearby spatial cells;
- reports deterministic normalized progress.

One dynamic edge mesh represents all segments. Trimming changes only the affected four-vertex ranges. Normal trimming creates/destroys no objects and uses one shared material. The prototype geometry changes from a wider, irregular raised strip to a narrow, low clean border; it is intentionally replaceable.

The trimmer reuses `MovementInputRouter` for joystick and keyboard input. Rigidbody movement, the bounded head detector, logical cutting, presentation, and UI are separate. Acceleration, speed, turning, and head radius are configured in `TrimmerConfig`.

## Native String Trimmer art

The approved procedural Three.js source under `AssetSource/ThreeJS/StringTrimmer` is translated by **Tools > Lawn Empire > Assets > Build String Trimmer** into the native `Assets/_Game/Art/Equipment/StringTrimmer/StringTrimmer.prefab`. The Editor-only builder uses Unity meshes and six shared URP materials; no Three.js, JavaScript, TypeScript, WebGL, browser runtime, texture, or external model package enters the player.

The prefab retains the named presentation, rear, shaft, and cutting assemblies plus battery, handle, cutting-head, debris, ground-contact, and collision-proxy pivots. LOD0/LOD1/LOD2 contain approximately 13,864/5,984/1,588 rendered triangles. The art collision proxy is disabled authoring metadata: the existing `TrimmerTool` Rigidbody, collider, movement, trimming detector, task progress, scoring, rewards, save, analytics, and QA remain authoritative.

`Milestone3B1Builder` places one prefab instance at a verified local offset that preserves the old ground reference and cutting-detector world position. `TrimmerPresentation` remains on the gameplay root to rotate the named cutting-head pivot; the art prefab has no `MonoBehaviour` and no runtime `Update`.

## Transition, HUD, scoring, and results

Job 2 remains in one property scene. Mowing cleanup reaches logical 100%, the HUD briefly shows `Mowing Complete`, mower input/root disables, the existing camera retargets, and trimming begins as Task 2/2. Active time pauses only for the short completion transition.

The HUD shows title, current task/name/count, task progress, overall progress, active time, total tool distance, and tool label. Star rules remain hierarchical:

1. complete all tasks;
2. also finish under total par time;
3. also keep total mower-plus-trimmer travel at or under the visible efficiency target.

The result screen shows all-task completion, active time, mower/trimmer distance, target comparisons, rewards, best-result state, replay, and return. Job 1 omits the unused trimming metric.

## Unlock and save migration

Job 2 requires the stable Job 1 ID plus 20 reputation. Locked UI explains the requirement and its disabled button cannot select or load the job. The unlock is derived from saved progression, so it persists without a separate fragile flag.

Save version 3 adds best trimmer and total efficiency distances. Version 2 migration preserves balances, settings, Job 1 completion/stars/time/mower distance, first-reward state, and duplicate-run protection. Corrupt-save backup recovery is unchanged, and DTOs contain only stable IDs and primitive data.

## Builder and autonomous QA

Run **Tools > Lawn Empire > Build Milestone 3B1**. The builder reuses the validated 3A generator, adds the two tool assets, Job 2 content/edge configuration, the second commercial scene/card, HUD/result updates, and Build Settings entry. Two runs must produce one coordinator, camera, EventSystem, edge system, trimmer, card set, and app root per intended scene.

`LawnEmpireQaRunner.StartMilestone3B1FullQa()` owns the autonomous lifecycle. It resets the real development save, validates locked/unlocked flow through real buttons, completes both jobs through normal input systems, verifies save reload, runs all Edit/Play tests and regressions, runs the builder twice, captures six 1080x1920 screenshots, and builds an Android Development APK. JSON, Markdown, screenshots, and APKs remain under ignored QA/temporary locations.

## Known limitations and next integration

The native trimmer is a faithful mobile-readable procedural translation, but its rounded housings and guard remain lower-detail than a final DCC-authored production model. The flat edge strips and property primitives remain placeholders. Final animation, sound, haptics, balance, accessibility/device review, and hardware profiling remain required. No FPS or zero-allocation claim is made without device profiling.

Pressure washing is not implemented. A later milestone can add another `IJobTaskController`, task/tool definitions, metrics, presentation, and tests without putting its sequencing in a scene or UI controller.
