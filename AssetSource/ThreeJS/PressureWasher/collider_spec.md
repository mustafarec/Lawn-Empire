# Collider recommendation

`CollisionProxy` is a 0.44 × 0.70 × 0.40 m chassis box centred at local `(0, 0.35, -0.035)`. Translate it to one non-convex-free `BoxCollider` for the parked machine.

`SprayToolCollisionProxy` is a 0.12 × 0.15 × 0.92 m local gun/wand box. The later held-tool implementation should use a short capsule or box only for presentation/occlusion; it must not substitute for pressure-wash hit detection.

Wheels, hose coil, handle, cable hooks, nozzle, reel crank, and sockets receive no decorative colliders. All visible meshes cast and receive shadows except collision proxies.
