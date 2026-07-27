# Architecture Decision Log

Use this log for decisions that affect future implementation. Add the date, status, context, decision, and consequence; do not rewrite history when a decision changes.

## ADR-001: Unity 6.3 LTS with URP

- **Date:** 2026-07-25
- **Status:** Accepted
- **Context:** Lawn Empire targets current Android and iOS hardware with stylized 3D yards.
- **Decision:** Use Unity 6.3 LTS and URP.
- **Consequence:** Rendering features and package choices must remain compatible with this editor baseline; no HDRP work is planned.

## ADR-002: Portrait, one-thumb, offline-first baseline

- **Date:** 2026-07-25
- **Status:** Accepted
- **Context:** The game is hybrid-casual and intended for short mobile sessions.
- **Decision:** Ship the first experience in English, portrait 9:16, with touch-first one-thumb control and no required network connection.
- **Consequence:** Gameplay and UI must work in offline conditions and respect portrait safe areas.

## ADR-003: Small domain-oriented codebase

- **Date:** 2026-07-25
- **Status:** Accepted
- **Context:** The first vertical slice is small but must grow without mixing UI, input, and game rules.
- **Decision:** Organize runtime code by lawn, tools, jobs, player, input, services, UI, and utilities. Use plain C# rules plus MonoBehaviour adapters; use ScriptableObjects for configurable content.
- **Consequence:** No blanket singleton architecture, service locator, ECS, or speculative framework will be introduced.

## ADR-004: Scene creation stays in the Unity Editor

- **Date:** 2026-07-25
- **Status:** Accepted
- **Context:** Unity scene and prefab YAML are fragile to manual edits.
- **Decision:** Document Boot, MainMenu, and Prototype_Mowing now; create their assets later through the Unity Editor or an Editor script.
- **Consequence:** This foundation contains no `.unity` or `.prefab` assets.

## ADR-005: Use official packages selectively

- **Date:** 2026-07-25
- **Status:** Accepted
- **Context:** Touch input, tests, camera work, and mobile performance may need Unity packages.
- **Decision:** Install Input System before input work; defer Cinemachine and Adaptive Performance until their needs are proven. Do not install third-party packages without a new decision.
- **Consequence:** Package versions are verified in Unity 6.3 Package Manager when installed, not guessed in documentation.

## ADR-006: Track binary assets in Git LFS

- **Date:** 2026-07-25
- **Status:** Accepted
- **Context:** Source art, 3D, audio, video, and Unity packages are large binary files with poor normal-Git diffs.
- **Decision:** Track the binary extensions in `.gitattributes` with Git LFS before the first such asset is committed.
- **Consequence:** Contributors need Git LFS installed; YAML and source files stay in normal Git.

## ADR-007: Explicitly deferred systems

- **Date:** 2026-07-25
- **Status:** Accepted
- **Context:** The vertical slice should validate mowing before business-scale systems.
- **Decision:** Defer multiplayer, ads, IAP, backend, AI NPCs, DOTS/ECS, procedural cities, and live-ops.
- **Consequence:** Add none of these systems without a scope decision.

## ADR-008: Universal 3D URP bootstrap

- **Date:** 2026-07-25
- **Status:** Accepted
- **Decision:** Unity 6000.3.20f1 LTS and the Universal 3D URP template are the project foundation. Sample and tutorial content is excluded; gameplay implementation has not begun at this milestone.

## ADR-009: Milestone 2 mowing prototype

- **Date:** 2026-07-25
- **Status:** Accepted
- **Context:** The first playable milestone must validate one-thumb mowing without committing to production vegetation or broader game systems.
- **Decision:** Use a deterministic logical lawn grid, one combined placeholder grass mesh, Rigidbody mower movement, Input System keyboard/joystick adapters, and an idempotent Editor scene builder.
- **Consequence:** The prototype supports 1,000+ cells without per-cell behaviours; production grass rendering remains replaceable after mobile profiling.

## ADR-010: Milestone 2.5 presentation prototype

- **Date:** 2026-07-26
- **Status:** Accepted
- **Context:** The mowing prototype needs coherent portrait presentation for internal playtests and advertising-concept capture without starting the vertical slice.
- **Decision:** Keep the existing gameplay/input architecture and use built-in uGUI, one vertex-coloured lawn mesh, a procedural primitive mower, static suburban placeholder primitives, and the existing orthographic follow camera.
- **Consequence:** No package or gameplay system is added; authored UI art, font, mower/environment models, audio, and production vegetation remain later replacements after visual and device review.

## ADR-011: Milestone 2.5 Visual Revision 2

- **Date:** 2026-07-26
- **Status:** Accepted
- **Context:** Portrait screenshots exposed logical-grid edges, unstable edge composition, weak suburban framing, and a 90% completion result.
- **Decision:** Keep `LawnGrid` authoritative while rendering one reusable bilinear cut mask in the existing lawn visual; clamp a mower/lawn-centre blended orthographic camera; and resolve threshold completion to logical 100% before the delayed overview and panel.
- **Consequence:** The revision adds no package or gameplay economy. The mask updates only on successful batches, restart reuses it, environment primitives remain static placeholders, and subjective quality still requires exact 1080x1920 and real-device review.

## ADR-012: Milestone 2.5 Visual Revision 3

- **Date:** 2026-07-26
- **Status:** Accepted
- **Context:** Final portrait screenshots still showed overlong shadows, insufficient grass separation, loose edge framing, and visible gameplay controls beneath completion.
- **Decision:** Use higher restrained soft directional lighting with no presentation real-time casters, retain BlobShadow for mower contact, increase the existing shader colour separation, tighten the existing camera configuration, and hide the existing HUD/joystick presentation through their current UI boundary during completion.
- **Consequence:** No package, new rendering system, input path, or gameplay rule is introduced. The builder does not force `AssetDatabase.Refresh()` after its own saves because directly created assets are already available, reducing unnecessary import requests during Editor reload windows.

## ADR-013: Milestone 2.6 final feel correction

- **Date:** 2026-07-26
- **Status:** Accepted
- **Context:** Normal mowing camera shake, a 90% completion threshold, and automatic stars made the prototype feel unstable and implied a rating system that does not exist.
- **Decision:** Remove camera shake from normal cut feedback, use a configurable 97% logical threshold with existing cleanup-to-100, and replace stars with a neutral `Job Complete` badge.
- **Consequence:** The camera remains calm during mowing; only a short optional completion bump remains. Three-star scoring, rewards, and job metrics stay deferred to the vertical slice.

## ADR-014: Milestone 3A job and company progression foundation

- **Date:** 2026-07-26
- **Status:** Accepted
- **Context:** The first vertical slice must prove that the stable mowing prototype can support a repeatable offline company-progression loop without adding later tools or live services.
- **Decision:** Keep `Prototype_Mowing` as a regression scene; use stable-ID ScriptableObject job data, one narrow Boot-persistent application controller, monotonic active job sessions, deterministic star/reward rules, and a versioned JSON profile with temporary-write/backup recovery.
- **Consequence:** One generated hub, customer, property, residential job, cash value, reputation track, measured result panel, and local development analytics logger are available. Future jobs can reuse the data boundaries, while employees, upgrades, neighborhoods, monetization, cloud, and production analytics remain deferred.

## ADR-015: Milestone 3B1 ordered tasks and logical edge state

- **Date:** 2026-07-27
- **Status:** Accepted
- **Context:** The second commercial job must combine the proven mower with a mobile edge-trimming task without hard-coded scene sequencing or per-segment behaviours.
- **Decision:** Keep ordered task/tool content in `JobDefinition`, coordinate one active task through narrow runtime interfaces, represent edging as deterministic flat logical state with a prebuilt spatial lookup, and render it with one replaceable shared-material mesh. Score multi-task efficiency as visible total tool travel and derive Job 2 unlock from stable saved Job 1/reputation data.
- **Consequence:** Job 1 and `Prototype_Mowing` remain reusable; version 3 saves migrate version 2 records; the generated Job 2 scene supports mowing-to-trimming in one property. Pressure washing, authored production visuals, and final balance stay deferred.

## ADR-016: Native procedural String Trimmer translation

- **Date:** 2026-07-27
- **Status:** Accepted
- **Context:** The approved procedural Three.js equipment design must replace only the temporary Milestone 3B1 visual without shipping a browser stack or transferring gameplay ownership into art.
- **Decision:** Rebuild the source hierarchy with Editor-generated Unity meshes, six shared URP materials, three LODs, stable pivots, and a disabled authoring collision proxy. Keep the existing gameplay root and its movement, detector, collider, presentation adapter, scoring, save, analytics, and QA components authoritative.
- **Consequence:** Regenerating Milestone 3B1 places exactly one native prefab while preserving cutting-head and ground alignment. No package or runtime web dependency is added; future visual refinement can replace the mesh/material contents behind the same stable prefab hierarchy.

## ADR-017: Split native Pressure Washer equipment assets

- **Date:** 2026-07-27
- **Status:** Accepted
- **Context:** The approved original procedural Three.js pressure washer must become reusable native Unity art without starting Milestone 3B2 gameplay or shipping a browser stack.
- **Decision:** Generate one stationary unit prefab, one detachable spray-tool prefab, and one nested display prefab from Editor-baked Unity meshes. Reuse the five compatible String Trimmer URP materials, add only three pressure-washer-specific shared materials, keep one LOD group and one disabled primitive authoring proxy per reusable prefab, and bake the reel hose as static geometry.
- **Consequence:** Future Milestone 3B2 systems can attach to stable ground, hose, wand, water, and mist transforms without moving input, cleaning, task, scoring, save, analytics, or scene ownership into the art. No package, runtime web dependency, rope simulation, gameplay scene, or project setting is added; Android inclusion size remains unverified until a later safe runtime reference exists.
