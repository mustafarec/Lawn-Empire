# Milestone 2.5 Presentation Prototype

## Direction

The generated mowing prototype targets 1080x1920 portrait play with a fresh suburban lawn-care palette: dark forest green, fresh lawn green, warm cream, white, and restrained mower-orange accents. Shapes are large, rounded, readable, and suitable for one-thumb play. The milestone changes presentation only; mowing rules, movement, cutting, completion threshold, restart flow, and input routing remain unchanged.

## HUD and safe areas

`PrototypeUI` uses a 1080x1920 `CanvasScaler`.

```text
PrototypeUI
|-- SafeArea (SafeAreaFitter)
|   |-- TopHUD
|   |   |-- JobLabel
|   |   |-- ProgressText
|   |   |-- ProgressBar/Fill
|   |   `-- SettingsPlaceholder
|   |-- VirtualJoystick
|   `-- DebugPanel
`-- CompletionOverlay
    `-- CompletionSafeArea (SafeAreaFitter)
        `-- CompletionCard
            |-- Title
            |-- FinalPercentage
            |-- Stars/Star1..Star3
            `-- MowAgainButton
```

The top HUD and joystick are children of the main safe-area root. The completion backdrop covers the full canvas, while its card is constrained by a separate safe-area root. The settings visual is intentionally non-interactive. Development diagnostics are configured off by default and sit below the top HUD when explicitly enabled.

## Procedural mower

`PushMower/MowerModel` contains `Deck`, `Body`, `EngineHousing`, `FrontBumper`, `Wheels` with four named wheel transforms, and `HandleAssembly`. `CuttingOrigin` remains a separate direct child of `PushMower`, so presentation motion cannot move the logical cutting region. Orange, dark-grey, and black materials are shared. `MowerPresentation` only rotates wheels and adds a small speed-based body response.

## Environment placeholder

`Environment` contains `SurroundingGround`, `LawnBorder`, `Driveway`, `FenceSections`, `FlowerBed`, `Shrubs`, `Mailbox`, and `BackgroundFrame`. These are static primitives with shared materials, no behaviours, and no colliders. The existing invisible `BoundaryColliders` continue to contain mower motion and are separate from the environment.

## Lawn presentation

`LawnGridVisual` still creates one combined runtime mesh for all logical cells. Deterministic per-cell colour and slight uncut-height variation remove the strong checkerboard appearance. Cut cells become lower and calmer with subtle striping. A successful cut batch updates retained vertex/colour arrays once; there is no per-cell material, object, behaviour, or continuous full-mesh rebuild.

## Known visual limitations and later replacements

- The mower, yard frame, flowers, shrubs, fence, mailbox, and house frame are primitive placeholders.
- UI uses Unity's built-in font and skin sprites; authored localizable typography and production UI sprites are expected later.
- Stars are presentation placeholders only and have no reward meaning.
- Grass uses a minimal mobile vertex-colour shader rather than production vegetation.
- No authored audio clip is assigned, and haptics remain the safe no-op fallback.
- Lighting, material response, safe areas, legibility, thermal performance, and subjective polish still require real-device review.

## Manual screenshot review

1. Rebuild with **Tools > Lawn Empire > Build Mowing Prototype** and open `Prototype_Mowing`.
2. Set the Game view to 1080x1920 portrait.
3. Capture the untouched yard, a clearly visible partial mowing path, near-completion, and `Yard Complete!`.
4. Confirm the mower reads as a push mower with an obvious front/handle direction at normal phone scale.
5. Confirm the top HUD is compact, the joystick is circular and reachable, no production UI overlaps, and the completion card remains inside safe areas.
6. Compare cut/uncut readability, lawn-edge comprehension, driveway/fence/shrub framing, shadows, text contrast, and ground clipping.
7. Repeat safe-area and touch checks on at least one notched Android device and one iOS device. Record screenshots plus Unity Profiler observations; automated tests do not certify visual quality.
