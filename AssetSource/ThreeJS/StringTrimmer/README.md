# Lawn Empire Procedural String Trimmer

Original, texture-free Three.js/TypeScript source for the Lawn Empire cordless
string trimmer. It is a visual asset package only and does not modify or replace
Milestone 3B1 runtime logic.

## Run the review app

```powershell
npm install
npm run dev
```

Open the local URL printed by Vite. The review app provides OrbitControls,
front/rear three-quarter, side, top and gameplay-isometric presets, a turntable,
a wireframe toggle and a stable hierarchy inspector.

Use `?screenshot=front-three-quarter` (or another preset name) for an
unobstructed capture. Valid preset IDs are:

- `front-three-quarter`
- `rear-three-quarter`
- `side`
- `top`
- `gameplay-isometric`

## Validate

```powershell
npm run build
npm run validate
```

Validation checks the required documents, hierarchy-name agreement, material
library, screenshot signatures and exact `1080 × 1920` screenshot dimensions.

## Source layout

- `src/createStringTrimmer.ts` creates the full procedural hierarchy.
- `src/materials.ts` owns the six reusable texture-free materials.
- `src/reviewScene.ts` owns review-only scene, lighting, camera and controls.
- `unity_translation.json` is the canonical component-level Unity translation.
- The companion Markdown and JSON files document hierarchy, dimensions,
  colliders, LODs and review decisions.

## Unity handoff

Recreate the named transforms through Unity Editor tooling; do not hand-edit
scene or prefab YAML. Keep `StringTrimmerRoot` on the existing gameplay
controller, map `CuttingHeadPivot` and `DebrisSocket` to their existing
presentation/effect consumers, and remove or disable the temporary
Unity-generated visual only after the translated asset has passed regression
QA.

Prototype balance, gameplay input, movement, detector, save data and task
coordination remain outside this package.
