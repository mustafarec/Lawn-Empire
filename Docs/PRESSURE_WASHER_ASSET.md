# Pressure Washer Unity Equipment Asset

## Scope and source interpretation

The approved original procedural source remains under
`AssetSource/ThreeJS/PressureWasher`. `PressureWasherAssetBuilder` translates
its metre-based, Y-up, +Z-forward hierarchy into native Unity meshes and URP
materials. `GroundContactReference` is the origin in both reusable prefabs.
No Three.js, TypeScript, JavaScript, Node.js, WebGL, browser runtime, external
model, or texture is included in the Unity player.

This asset phase adds no pressure-washing gameplay, dirt/water simulation,
task, customer, job, reward, progression, or scene content.

## Native generation and prefab split

Run **Tools > Lawn Empire > Assets > Build Pressure Washer**. The idempotent
Editor builder updates mesh assets in place and produces:

- `PressureWasherUnit.prefab`: chassis, grounded wheels, bumper, carry-handle
  pivot, motor/pump split, orange service panel, hose reel, baked hose, cable
  storage, water/pressure sockets, ground reference, and disabled box proxy.
- `PressureWasherSprayTool.prefab`: gun body, grip, trigger pivot, detachable
  wand, nozzle pivot, gun/wand/hose sockets, +Z water/mist sockets, ground
  reference, and disabled capsule proxy.
- `PressureWasherDisplay.prefab`: one nested unit and one nested spray tool in
  the approved storage pose. It is presentation-only.

All three prefabs contain no `MonoBehaviour`, gameplay controller, runtime
`Update`, scene search, or third-party component.

## Materials

Five technically and visually identical equipment-family materials are reused
directly from the native String Trimmer:

- OrangePaintedPolymer
- GraphitePolymer
- MatteBlackRubber
- BrushedMetal
- DarkMechanicalMetal

Only the source-specific HoseRubber, WheelRubber, and WaterConnectionMetal
materials are generated locally. All eight are shared opaque URP Lit
materials with GPU instancing enabled. No renderer receives a unique material
instance.

## Geometry and LODs

Rounded extrusions, capped cylinders, capsules, and controlled Editor-baked
tube meshes reproduce the main mobile silhouette. Hidden internals,
microscopic seams, decorative fasteners, and dynamic cables are intentionally
omitted.

| Prefab | LOD0 | LOD1 | LOD2 |
| --- | ---: | ---: | ---: |
| PressureWasherUnit | 15,792 | 6,192 | 2,104 |
| PressureWasherSprayTool | 4,876 | 2,316 | 684 |

Each reusable prefab owns one three-level `LODGroup`. LOD changes use hard
transitions to avoid transparent cross-fade cost and preserve the tested
silhouette in portrait review cameras. LOD2 disables real-time shadows.

## Pivots, sockets, and colliders

The main unit preserves wheel pivots, `HandlePivot`, `HoseReelPivot`, reel
crank, water inlet, pressure outlet, hose handoff, and ground reference. The
spray tool preserves the trigger, `GunToWandSocket`, `NozzleHead`,
`GunHoseSocket`, `WaterSpraySocket`, `MistSocket`, and its ground reference.
Water and mist emit along local +Z.

`CollisionProxy` is a disabled authoring collider on each reusable prefab:
one box for the unit and one Z-axis capsule for the tool. Hose, cable, wheels,
nozzle, and sockets have no decorative colliders. These proxies do not define
future cleaning detection.

## Static hose policy

The reel hose is one static baked coil. The prefabs contain no rope physics,
joints, cloth, spline simulation, runtime mesh allocation, or hose collider.
Milestone 3B2 may use a short presentation hose between
`HoseConnectionSocket` and `GunHoseSocket`, or no visible gameplay hose when
portrait-camera readability is better without it. A real-time rope solver is
outside the MVP boundary.

## Review and autonomous validation

**Tools > Lawn Empire > Assets > Build Pressure Washer Review Scene** creates
the ignored `Assets/_Game/Temp/PressureWasherReview.unity`. The capture command
writes source-equivalent 1080x1920 views and two comparison sheets under
ignored `MemoryCaptures/PressureWasher/latest`.

`LawnEmpireQaRunner.StartPressureWasherAssetQa()` builds twice, validates the
three prefabs, writes captures, runs all 20 pressure-washer asset tests as part
of the complete Edit Mode suite, runs all Play Mode tests, re-runs the
Milestone 3B1 autonomous flow, and builds the Android Development regression
APK. JSON and Markdown reports remain under ignored
`MemoryCaptures/QA/PressureWasher`.

The pressure-washer prefabs are not referenced by a gameplay or build scene,
so the Android regression does not certify their inclusion size.

## Future Milestone 3B2 integration

Future pressure-washing gameplay must instantiate or reference the reusable
art prefabs from an external gameplay root. Input, movement, water hit
detection, dirt state, task progress, scoring, rewards, saving, analytics,
audio, haptics, and effects remain outside these prefabs. The stable sockets
are the only intended art-to-gameplay attachment boundary.

## Remaining limitations

The generated rounded surfaces and tube joints are mobile-oriented procedural
approximations rather than final DCC-authored art. The stored spray-tool pose
is presentation-only, the reel hose is static, and there are no water
particles or animation clips. Final garage composition, held-tool ergonomics,
effects, accessibility review, balance, inclusion-size measurement, and
representative Android/iOS hardware profiling remain future validation.
