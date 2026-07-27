# Unity Translation — Lawn Empire String Trimmer

This is the procedural source of truth for recreating the asset in Unity. One
Three.js unit is one Unity metre. Keep the authored `+Y` up and `+Z` forward
orientation, place `StringTrimmerRoot` at the gameplay transform, and retain
`GroundContactReference` at local origin.

`unity_translation.json` contains the full machine-readable record, including
local scale, collider, shadow and LOD recommendations for every component.

| Component | Parent | Geometry / dimensions (m) | Local position | Local rotation ° | Material | Pivot and animation | Unity recommendation |
|---|---|---|---|---|---|---|---|
| StringTrimmerRoot | — | Group / 0.444 × 1.17 × 1.69 | 0, 0, 0 | 0, 0, 0 | — | Ground-aligned runtime root; whole-tool motion | Empty GameObject; no collider or renderer |
| PresentationRoot | StringTrimmerRoot | Group / full envelope | 0, 0, 0 | -2, 0, 0 | — | Tilt, recoil and idle presentation | Empty GameObject; retain every LOD |
| RearAssembly | PresentationRoot | Group / 0.21 × 0.31 × 0.52 | 0, 0, 0 | 0, 0, 0 | — | Rear module and optional restrained vibration | Empty GameObject; one simplified box only if needed |
| BatteryPack | RearAssembly | Bevelled extrusion / 0.18 × 0.13 × 0.10 | 0, 0.89, -1.39 | -8, 0, 0 | Graphite, orange, rubber | Battery-removal centre; translate up/rear | Low-poly bevelled mesh, 2–3 submeshes; BoxCollider |
| BatterySocket | RearAssembly | Segmented box / 0.15 × 0.075 × 0.135 | 0, 0.94, -1.32 | -8, 0, 0 | Dark mechanical metal | Fixed battery receiver | Bevelled box; merge into motor at LOD1 |
| MotorHousing | RearAssembly | Capsule / 0.21 × 0.21 × 0.39 | 0, 0.96, -1.20 | 90, 0, 0 | Graphite, orange inset panels, dark metal | Motor centre; optional subtle vibration | Capsule/cylinder with side panels and cap; Z CapsuleCollider |
| RearGrip | RearAssembly | Capsule / 0.094 × 0.284 × 0.094 | 0, 0.90, -1.02 | 68, 0, 0 | Rubber, dark metal | Primary hand grip | Tapered capsule; keep silhouette at LOD1 |
| Trigger | RearAssembly | Box / 0.035 × 0.045 × 0.07 | 0, 0.846, -0.98 | -18, 0, 0 | Orange | Rear-edge hinge; optional 8° squeeze | Small bevelled wedge; no collider; omit LOD1 |
| ShaftAssembly | PresentationRoot | Group / 0.24 × 0.90 × 1.12 | 0, 0, 0 | 0, 0, 0 | — | Shaft module boundary | Empty GameObject |
| UpperShaft | ShaftAssembly | Cylinder / Ø0.042 × 0.474 | 0, 0.735, -0.79 | 134.2, 0, 0 | Brushed metal | Upper tube centre | 16–20 sides; optional CapsuleCollider |
| ShaftCoupling | ShaftAssembly | Sleeve with rings / Ø0.086 × 0.16 | 0, 0.5705, -0.6195 | 126.4, 0, 0 | Graphite, orange | Optional shaft slide/twist pivot | Baked low-poly sleeve; no collider |
| LowerShaft | ShaftAssembly | Cylinder / Ø0.04 × 0.764 | 0, 0.365, -0.2975 | 122.5, 0, 0 | Brushed metal | Lower tube centre; optional slide | 16–20 sides; optional CapsuleCollider |
| FrontAssistHandle | ShaftAssembly | Tube loop / 0.24 × 0.16 × 0.14 | 0, 0.65, -0.61 | -48, 0, 0 | Rubber, graphite | Front-handle adjustment pivot | Curved loop plus clamp; no gameplay collider |
| CuttingAssembly | PresentationRoot | Group / 0.444 × 0.20 × 0.444 | 0, 0, 0 | 0, 0, 0 | — | Cutting module boundary | Empty GameObject |
| CuttingHeadPivot | CuttingAssembly | Group and neck / head envelope | 0, 0.075, 0.11 | 0, 0, 0 | Dark metal neck | Head rotation and steering pivot | Empty GameObject plus low-poly neck |
| CuttingHead | CuttingHeadPivot | Stepped cylinders / 0.196 × 0.143 × 0.196 | 0, 0.052, 0 | 0, 0, 0 | Graphite, orange, dark metal | Spool centre; optional restrained spin | Two cylinders with baked ring; SphereCollider if needed |
| CuttingLineDisc | CuttingHeadPivot | Crossed line strips / 0.38 × 0.006 × 0.38 | 0, 0.012, 0 | 0, 0, 0 | Cutting line | Cutting-line spin centre | Transparent unlit crossed cards; no collider/shadows |
| ProtectiveGuard | CuttingHeadPivot | Bevelled annular sector / 0.444 × 0.03 × 0.444 | 0, 0.095, -0.015 | 0, 4, 0 | Orange, rubber | Fixed guard centre | Custom 24-segment arc; optional box wedge collider |
| DebrisSocket | CuttingHeadPivot | Sphere marker / Ø0.036 | -0.135, 0.08, -0.075 | 0, 0, 0 | Dark metal | Debris-particle emission pivot | Empty GameObject in Unity; remove visible marker |
| GroundContactReference | StringTrimmerRoot | Empty reference | 0, 0, 0 | 0, 0, 0 | — | Placement and ground alignment | Empty GameObject; always retain |
| CollisionProxy | StringTrimmerRoot | Hidden capsule / Ø0.22 × 1.62 | 0, 0.52, -0.65 | 51, 0, 0 | Hidden | Broad collision reference | One CapsuleCollider or two simpler colliders; never render |

## Translation notes

- Recreate orange, graphite, rubber, brushed metal, dark metal and cutting line
  as six shared URP materials. Do not instantiate materials per component.
- `CuttingHeadPivot`, `BatteryPack`, `FrontAssistHandle`, `PresentationRoot`,
  `DebrisSocket` and `ShaftCoupling` are the authored animation boundaries.
- Gameplay detection must remain independent from the visible
  `CuttingLineDisc`; do not derive trim progress from this presentation mesh.
- Decorative child primitives inside named components may be consolidated into
  one imported mesh or submesh without changing the named transform boundary.
- Use baked ambient occlusion only if later art production adds a shared atlas;
  this source intentionally has no texture dependency.
