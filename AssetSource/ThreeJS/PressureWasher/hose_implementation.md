# Hose implementation

The reel uses one static `TubeGeometry` spiral with three controlled turns. It is visual-only and intentionally has no rope solver, joints, or physics.

For Unity MVP translation:

- Bake the reel hose as a static mesh in the washer prefab.
- Use a short, low-segment curved mesh or `LineRenderer` only between a held gun and its nearby source socket.
- Clamp that short gameplay hose to a small number of control points and update only while the tool moves.
- Do not use real-time rope simulation, per-frame mesh allocation, or a collider per hose loop.
