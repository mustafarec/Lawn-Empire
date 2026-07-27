# Lawn Empire Electric Pressure Washer

Original procedural Three.js/TypeScript source for the planned Milestone 3B2 pressure-washing equipment. It is a compact upright electric washer with a detachable spray gun and wand; it contains no logos, text, textures, external models, physics ropes, or Unity runtime dependency.

## Review

`npm run dev` starts the local studio review. Use the camera presets, turntable, wireframe control, hierarchy panel, and body/hose/tool/proxy visibility toggles. Add `?screenshot=gameplay-isometric` to render a clean portrait capture.

`npm run build` verifies TypeScript and the Vite bundle. `npm run validate` checks the required source, documentation, names, materials, and 1080×1920 PNGs.

## Coordinate and ownership rules

- One Three.js unit equals one Unity metre.
- +Y is up; the chassis faces +Z; root origin is `GroundContactReference`.
- `WaterSpraySocket` points +Z in the spray wand's local pose.
- The source is review/translation data only. It does not enter the Unity player and changes no Unity project files.

See `unity_translation.json` for per-component translation data and `hose_implementation.md` for the deliberately static MVP hose recommendation.
