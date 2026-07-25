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
- No test assembly or tests exist yet because no runtime logic exists.

## Manual verification matrix

Before accepting a vertical-slice milestone:

1. In the Editor, verify each scene opens without missing references or console warnings from game code.
2. Test portrait layouts, safe areas, pause/resume, and touch controls on at least one Android and one iOS device when the respective build is available.
3. Profile the representative mowing yard on a mid-range and lower-end target device; record average frame rate, spikes, memory, draw calls, and thermal behaviour.
4. Confirm a clean install works offline and that progress survives restart after local saving is implemented.
5. Build Android and iOS release candidates from a clean checkout; iOS archive/signing is verified on macOS/Xcode.

## Quality gates

- No compile errors or warnings caused by project code.
- Edit Mode tests pass before merge for deterministic logic.
- No missing-script or missing-reference errors in target scenes.
- Meets 60 FPS target on representative mid-range hardware and at least 30 FPS on the defined lower-end device.
