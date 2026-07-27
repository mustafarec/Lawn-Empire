# Collider Specification

The procedural model is presentation source, not a gameplay collider contract.
Keep Milestone 3B1 movement and trimming detection independent from render
meshes.

## Recommended runtime set

1. Use one capsule aligned to the shaft/body for broad boundary collision:
   radius `0.11 m`, total height `1.62 m`, local centre
   `(0, 0.52, -0.65)`, local X rotation `51°`. `CollisionProxy` records this
   volume and is never rendered.
2. If the broad capsule feels too generous near curb corners, replace it with
   two capsules: one along the shaft and one `0.105 m` radius capsule on
   `MotorHousing`. Do not use a convex mesh for routine movement.
3. Keep the existing gameplay trimming-head region separate. A recommended
   detector is a `0.19 m` radius trigger centred at `CuttingHeadPivot`, but the
   validated Milestone 3B1 configuration remains authoritative.
4. `BatteryPack` may use a `0.18 × 0.13 × 0.10 m` BoxCollider only in an asset
   inspection or upgrade screen where removal interaction is enabled.

## Exclusions

- No collider on `CuttingLineDisc`, `ProtectiveGuard`, `Trigger`,
  `FrontAssistHandle`, `DebrisSocket` or decorative rings.
- No MeshCollider is needed for commercial-job gameplay.
- Do not infer collision from LOD or wireframe geometry.

