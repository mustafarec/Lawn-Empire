# Milestone 2.5 Presentation Prototype — Visual Revision 2

## Direction

The generated prototype targets 1080x1920 portrait play with a warm stylized American front yard, dark forest-green UI, fresh grass, warm cream surfaces, and restrained mower-orange accents. This revision changes presentation and the completion presentation sequence only. `LawnGrid`, mower movement, cut detection, input routing, the configurable completion threshold, and in-place restart remain authoritative.

## HUD and safe areas

`PrototypeUI` uses a 1080x1920 `CanvasScaler`.

```text
PrototypeUI
|-- SafeArea (SafeAreaFitter)
|   |-- TopHUD
|   |   |-- JobLabel
|   |   |-- ProgressText
|   |   |-- ProgressBar/Fill
|   |   `-- PausePlaceholder/PauseBarLeft + PauseBarRight
|   |-- VirtualJoystick (CanvasGroup)
|   |   |-- Face
|   |   `-- Handle
|   `-- DebugPanel
`-- CompletionOverlay
    `-- CompletionSafeArea (SafeAreaFitter)
        `-- CompletionCard
            |-- Title
            |-- FinalPercentage
            |-- Stars/Star1..Star3
            `-- MowAgainButton
```

The compact HUD and joystick are constrained to the device safe area. The pause icon is presentation-only. The joystick lowers its `CanvasGroup` opacity while idle and raises it only during an active pointer interaction; it remains an `IMovementInputSource` and is not coupled to mower movement. Diagnostics remain configured off by default and below the production HUD.

## Lawn cut-mask architecture

`LawnGrid` remains the deterministic source for cut cells and progress. `LawnGridVisual` creates:

- one continuous shared lawn mesh;
- one R8 `Texture2D` sized to the logical grid;
- one shared lawn material using the mobile URP shader; and
- one `MaterialPropertyBlock` that binds the runtime mask without instantiating a material.

The mask is created once with bilinear filtering. A successful cut changes only affected mask pixels and applies the texture once per cut batch. Restart clears the existing texture in place. The shader feathers mask transitions, keeps uncut grass richer and slightly raised, and gives cut grass calmer directional striping. There are no per-cell objects, materials, behaviours, texture recreations, or per-frame scans.

## Camera framing and completion

`IsometricFollowCamera` remains an orthographic follow camera. Its configurable focus blends the mower and lawn centre, adds forward visibility, and clamps the result within portrait framing bounds. This prevents edge mowing from pulling the view into empty background while keeping the mower below visual centre.

At the configured completion threshold, `PrototypeGameFlow` disables movement/cutting, completes remaining logical cells in one bounded cleanup pass, animates the displayed progress to 100% with unscaled time, and requests a whole-yard camera overview. The completion card appears only after the completed yard has been visible for the configured delay. The completion event, panel, and camera overview activate once per run. Restart resets the logical lawn, the existing mask, UI, mower, and camera state.

## Procedural mower

`PushMower/MowerModel` is scaled for phone readability and contains a dark `Deck`, orange `DeckRim` and `Body`, `EngineHousing`, an emphasized `FrontBumper`, four named wheel transforms, and a thick `HandleAssembly`. `PushMower/BlobShadow` provides a cheap ground-contact cue. `CuttingOrigin` remains a separate direct child and is not scaled or animated, so cutting width and origin are unchanged.

## Environment structure

```text
Environment
|-- SurroundingGround
|-- LawnBorder
|-- Street
|-- Sidewalk
|-- Driveway
|-- FenceSections
|-- FlowerBed
|-- Shrubs
|-- Mailbox
|-- House
|   |-- HouseFacade
|   |-- FrontDoor
|   |-- WindowLeft + WindowRight
|   |-- GarageWing + GarageDoor
|   `-- RoofOverhang
`-- BackgroundSilhouettes
```

The primitives use shared warm wall, concrete, asphalt, soil, cream, shrub, orange, and dark materials. Environment renderers are static-batching candidates and have no decorative behaviours or gameplay colliders. Invisible `BoundaryColliders` remain the only yard containment.

## Known placeholder limitations

- The mower, house, street furniture, fence, flowers, shrubs, and neighbouring silhouettes remain primitive placeholders.
- UI still uses Unity's built-in font and skin sprites; authored localizable typography and production UI sprites are later replacements.
- Stars are presentation-only and have no reward or economy meaning.
- Grass is a low-cost shader surface, not production vegetation; it has no authored blades, wind, or terrain blending.
- No authored audio clip is assigned, and haptics remain the safe no-op fallback.
- Subjective polish, shadow quality, safe areas, touch feel, thermal behaviour, and sustained frame rate require real-device review.

## Exact 1080x1920 screenshot review

1. Run **Tools > Lawn Empire > Build Mowing Prototype** twice, validate the scene, and open `Prototype_Mowing`.
2. In Game view choose a fixed **1080 x 1920** resolution, scale to fit, and confirm portrait orientation.
3. Capture four PNGs at exactly 1080x1920: untouched yard, an edge-mowing camera position, a partial curved/diagonal cut path, and the 100% completion card after the overview delay.
4. At 100% zoom, check that logical cells do not read as a checkerboard and cut edges are softened without making mowing paths ambiguous.
5. Check mower silhouette, wheel/handle separation, blob shadow, front direction, lawn bounds, house share of frame, street/sidewalk/driveway connection, and absence of empty grey dominance.
6. Check HUD padding, thicker progress bar, pause icon, idle/active joystick opacity, completion hierarchy, sequential stars, and all safe-area edges.
7. Repeat on at least one notched Android device and one iOS device. Record screenshots and Unity Profiler observations; automated tests do not certify subjective visual quality.
