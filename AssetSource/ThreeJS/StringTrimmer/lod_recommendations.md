# LOD Recommendations

The portrait gameplay camera prioritizes the cutting guard, orange rear housing,
assist-handle loop and long silver shaft. Preserve those four silhouette cues.

| Level | Suggested screen height | Treatment |
|---|---:|---|
| LOD0 | Above 22% | Full authored geometry. Keep battery rails, trigger, coupling rings, motor collar, head ring and guard lip. |
| LOD1 | 8–22% | Use 10–12 radial shaft segments, bake rings into parent shapes, remove battery rails and trigger, simplify the guard arc to 18–24 segments, and reduce the crossed cutting-line strips to one camera-facing card. |
| LOD2 | Below 8% | One combined opaque body/shaft/head mesh plus one simple cutting-line card. Keep orange/graphite separation and assist-handle opening. |

Use a single shared six-material library at LOD0. LOD1 may combine
`DarkMechanicalMetal` with `GraphitePolymer` if draw-call pressure is measured.
Do not add a material atlas or texture solely for this asset.

The collision proxy and named gameplay pivots are not part of visual LOD
switching. Shadow casting may be disabled for the cutting line at every level,
for small rear details at LOD1, and for the entire trimmer only when the
existing low-cost contact shadow is enabled.
