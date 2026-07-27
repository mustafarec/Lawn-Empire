# Unity translation map

`unity_translation.json` is the authoritative per-component map. It records parent, primitive choice, local transform, material, pivot/animation/socket role, Unity mesh recommendation, collider scope, shadow treatment, and LOD handling for every stable named object.

## Integration boundary

Translate `PressureWasherRoot` as a parked-equipment prefab and `SprayToolAssembly` as a detachable child or independently-instantiated held-tool prefab. Keep `WaterSpraySocket` as the future particle/mist transform, `GunToWandSocket` as the detachable interface, and `HoseConnectionSocket`/`GunHoseSocket` as the endpoints for a short simplified hose.

The source contains no gameplay behaviour. The later Unity implementation should own movement, water-hit detection, pressure progression, UI, scoring, saving, analytics and effects outside this art hierarchy.

## Materials and LOD

Map the eight materials directly to shared URP Lit materials using `materials.json`. Use the two LOD budgets in `lod_recommendations.md`; preserve the orange front panel, wheels, reel, handle, gun silhouette and nozzle in all visible levels.
