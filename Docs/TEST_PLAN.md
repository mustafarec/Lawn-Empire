# Test Plan

## Goal

Keep lawn-job rules deterministic and testable while validating mobile interaction, performance, and presentation on real devices.

## Automated tests

| Level | Location | Use for |
| --- | --- | --- |
| Edit Mode | `Assets/_Game/Tests/EditMode` | Plain C# lawn progress, tool eligibility, job completion, reward, and save-data migration rules. |
| Play Mode | `Assets/_Game/Tests/PlayMode` | Scene wiring, MonoBehaviour adapters, touch-to-gameplay integration, and scene transitions that cannot be covered as pure logic. |

- Add an Edit Mode test with every new deterministic non-MonoBehaviour rule.
- Keep test data small and explicit; no network, device, clock, or random dependency unless injected and controlled.
- Milestone 2 Edit Mode tests cover new/reset state, single and repeated cuts, progress, thresholds, bounds, rectangular regions, and invalid configuration.
- Play Mode coverage loads the generated prototype, validates presentation references and hierarchy, verifies the reusable cut mask initializes/updates/resets in place, completes the logical lawn, invokes the **Mow Again** button, and confirms the lawn returns to zero progress.
- Completion regression coverage verifies the 97% default does not complete early, reaches the configurable threshold, makes every logical cell cut through cleanup, waits for the unscaled overview delay, and requires exactly one completion event, one camera activation, and a visible 100% result.
- Camera/joystick coverage checks clamped follow focus, calm normal cut feedback, bounded optional completion feedback, and preserved joystick movement with lower idle and higher active opacity.
- Automation also completes the yard twice through the virtual joystick, performs 25 in-place restarts, validates boundary cuts and optional feedback, and checks that transform, renderer, feedback, UI, and input object counts do not grow.
- Builder validation checks one required root/component set, portrait orientation, shared materials, hidden initial completion/debug states, mower/environment hierarchy, and exactly one EventSystem. Run the two-run command-line builder validation before accepting builder changes.
- Milestone 3A Edit Mode coverage verifies star hierarchy, deterministic first/repeat rewards, duplicate-run protection, best-result rules, company levels, invalid job IDs, negative reward clamping, paused timing, save creation/round-trip, corrupt recovery, and version migration.
- Milestone 3A Play Mode coverage starts at Boot, loads the company hub, accepts the configured job, completes cleanup to logical 100%, applies one reward, replays without the first bonus, returns updated values to the hub, and reloads persisted progress after recreating the application root.
- Vertical-slice builder validation runs twice in one Editor process and checks generated data, scene roots, required references, one EventSystem per interactive scene, the 97% threshold, commercial-vs-prototype completion separation, missing scripts, and Build Settings order.
- Milestone 3B1 Edit Mode coverage adds 18 deterministic checks for edge state/regions/reset/threshold, ordered one-shot task progression, all-task completion, multi-task scoring, unlock/start rules, version 2 migration, Job 2 best results, worse replay, duplicate rewards, and invalid task data.
- Milestone 3B1 Play Mode coverage adds 14 integration checks for clean locking, Job 1 unlock, single Job 2 start, mowing-first order, one trimmer activation, detector/input progress, one result, one reward, persistence, replay reset, two-card refresh, both regressions, and duplicate-free builder output.
- Full autonomous QA is started through `LawnEmpireQaRunner.StartMilestone3B1FullQa()`. It captures six validated 1080x1920 states, runs both full test suites and existing stress cases, executes two builder runs, reloads through Boot, and builds an Android Development APK without user interaction.

Run the scene generator before the Play Mode suite:

1. **Tools > Lawn Empire > Build Mowing Prototype**
2. **Tools > Lawn Empire > Build Vertical Slice Foundation**
3. **Tools > Lawn Empire > Build Milestone 3B1**
4. **Window > General > Test Runner**
5. Run all Edit Mode tests, then all Play Mode tests.

## Manual verification matrix

Before accepting a vertical-slice milestone:

1. In the Editor, verify each scene opens without missing references or console warnings from game code.
2. Test portrait layouts, safe areas, pause/resume, and touch controls on at least one Android and one iOS device when the respective build is available.
3. Profile the representative mowing yard on a mid-range and lower-end target device; record average frame rate, spikes, memory, draw calls, and thermal behaviour.
4. Confirm a clean install works offline and that progress survives restart after local saving is implemented.
5. Build Android and iOS release candidates from a clean checkout; iOS archive/signing is verified on macOS/Xcode.
6. Capture exact 1080x1920 screenshots at start, yard edge, partial diagonal/curved mowing, completed-yard overview, and completion panel. Review mask feathering, HUD/joystick safe-area placement, mower silhouette and direction, cut-path contrast, street/sidewalk/driveway/house framing, completion hierarchy, text legibility, and clipping on at least one notched Android and iOS device.

## Quality gates

- No compile errors or warnings caused by project code.
- Edit Mode tests pass before merge for deterministic logic.
- No missing-script or missing-reference errors in target scenes.
- Meets 60 FPS target on representative mid-range hardware and at least 30 FPS on the defined lower-end device.
