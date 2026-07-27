# LOD recommendation

| Assembly | LOD0 | LOD1 | LOD2 | Treatment |
|---|---:|---:|---:|---|
| Main washer | ~18,400 | ~8,200 | ~2,650 | Preserve chassis, wheel, reel, orange panel and handle silhouette; collapse hose loops, vents and hub rings first. |
| Spray gun + wand | ~5,200 | ~2,400 | ~720 | Preserve grip, trigger, wand and nozzle outline; simplify socket rings and use a six-sided wand. |

The Three.js review source is intentionally more readable than a final mobile LOD export. Unity should share the eight materials across all LOD levels, use one `LODGroup` for the parked washer and a separate one for the held spray tool, and never create per-hose-segment materials.
