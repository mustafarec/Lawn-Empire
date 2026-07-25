# Lawn Empire Engineering Rules

## Baseline

- Use Unity 6.3 LTS, URP, C#, portrait 9:16, English-first, and Android/iOS targets.
- Build an offline-first, one-thumb hybrid-casual lawn-care game. Target 60 FPS on mid-range phones and 30 FPS on lower-end phones.
- Prefer Unity-supported packages and built-in APIs. Do not add a third-party package without recording the reason in `Docs/DECISIONS.md`.

## Before changing the project

1. Inspect the relevant repository files and trace all callers before fixing shared behaviour.
2. State a concise implementation plan and the files expected to change.
3. Preserve working behaviour. If removal is necessary, document the reason in the task report and `Docs/DECISIONS.md` when architectural.

## Implementation

- Keep gameplay, UI, input, saving, and presentation separate. Do not make each system a global singleton.
- Use ScriptableObjects for designer-configurable content; keep deterministic rules in plain C# classes where practical.
- Prefer the smallest native or already-installed solution. Do not add speculative abstractions, packages, systems, or optimization.
- Do not hand-edit Unity scene or prefab YAML. Create or change those assets through Unity Editor tooling, an Editor script, or documented Editor steps.
- Do not add multiplayer, ads, IAP, backend, AI NPCs, DOTS, ECS, procedural cities, or live-ops unless the scope is explicitly changed.
- Treat input, save data, and external data as trust boundaries: validate before use and avoid data-loss paths.
- Keep code warning-free. Add Edit Mode tests for deterministic non-MonoBehaviour logic; use Play Mode tests only where runtime behaviour needs them.

## Assets, source control, and validation

- Keep runtime assets under `Assets/_Game`; retain Unity-generated `.meta` files in Git.
- Use Git LFS for binary source art, models, audio, video, and Unity packages listed in `.gitattributes`; do not put C#, YAML scenes/prefabs, `.asset`, or `.meta` files in LFS.
- Profile on representative Android and iOS hardware before accepting performance-sensitive work.
- After each task, report files created/modified, tests run, compilation status, Unity Editor steps, and known limitations.
