# Milestone 3A Vertical Slice Foundation

## Company progression vision

Milestone 3A proves the smallest Lawn Empire business loop: open the company dashboard, accept one residential mowing job, complete the existing mowing task, earn a measured result, return to the company, and retain progress offline. The hub communicates that cash, reputation, company level, and future jobs will grow over time without implementing later content.

Only Maya Thompson's Maple Street front yard is playable. The locked hub cards are presentation-only. Additional tools, employees, passive income, neighborhoods, upgrades, ads, purchases, online services, and live-ops remain outside this milestone.

## Scene flow

`Boot` owns the single narrow persistent `GameAppController`. It loads or creates the local profile and opens `CompanyHub`.

`CompanyHub` reads its card from `JobCatalog`; it does not contain hard-coded job reward or customer data. Starting the card records the selected stable job ID and opens `Job_Residential_01`.

`Job_Residential_01` reuses the mower, lawn grid, cut mask, camera, environment, input, 97% manual threshold, and cleanup-to-logical-100 presentation from `Prototype_Mowing`. The prototype scene remains independently buildable and testable. At the manual threshold the job timer and distance measurement stop, cleanup completes, the camera reveals the yard, and the commercial result panel appears.

The result is processed once, saved, and can replay the same job or return to the hub. Invalid or missing job selection returns to the hub; opening a flow scene without Boot returns to Boot.

## Job data model

Generated ScriptableObjects under `Assets/_Game/Data/VerticalSlice` define:

- `CustomerDefinition`: stable ID and display name.
- `PropertyDefinition`: stable ID, display name, and customer-facing description.
- `JobDefinition`: stable ID, scene name, task sequence, customer/property, unlock requirements, repeatability, rewards, and star criteria.
- `JobRewardDefinition`: repeat cash, performance cash, first-completion cash, first-completion reputation, and explicitly configured repeat reputation.
- `JobStarCriteria`: par active time and mower-distance target.
- `JobCatalog`: direct serialized job references and stable-ID lookup.
- `CompanyProgressionConfig`: deterministic reputation thresholds.

Per-player first completion is profile state, not mutable ScriptableObject state.

## Job session and scoring

`JobSession` is a plain runtime boundary with a unique run ID, selected job ID, monotonic start/completion timestamps, active elapsed time, mower travel distance, manual lawn progress, final logical progress, pause, completion, and abandonment state.

The timer uses `Time.realtimeSinceStartupAsDouble` samples supplied by the scene adapter. Paused application time, threshold cleanup, camera reveal, and result presentation do not increase active time. Travel distance is accumulated only while the session is active.

Star rules are deterministic:

1. Complete the required mowing task.
2. Also finish within configured par active time.
3. Also meet configured mower distance; Star 3 cannot be earned without Star 2.

The 97% threshold stops normal input and records manual progress. Existing cleanup marks the remaining cells logically cut, so a valid result requires final `LawnGrid.Progress == 1`.

## Reward and best-result rules

Every valid repeatable completion grants base cash and its earned-star performance bonus. The first valid completion additionally grants the configured first-completion cash and reputation. Later runs grant only explicitly configured repeat reputation.

The saved best stars, completion time, and mower distance improve independently. A worse replay cannot overwrite a better value. Each job stores the last rewarded run ID, and the application caches the current result, preventing repeated result processing or button presses from applying the same reward twice. All configured and accumulated values are clamped against negative values and integer overflow.

## Local save architecture

`ILocalSaveService` separates progression from storage. `JsonLocalSaveService` writes a versioned DTO to `Application.persistentDataPath`, using a temporary file and `File.Replace` with a backup; platforms without replace support use a backup-preserving fallback.

The runtime `PlayerProfile` is separate from serialized DTOs. Saves contain cash, reputation, derived company level, current settings, completed stable job IDs, best results, first-reward claim state, and duplicate-run protection. Missing saves create defaults. Malformed primary data attempts backup recovery; unrecoverable data creates a clean profile without entering an exception loop. Version 1 test data migrates through the current version-2 migration boundary.

The normal player UI has no reset command. Development reset is available only from **Tools > Lawn Empire > Development > Reset Local Save**.

## Analytics abstraction

`IAnalyticsService` currently has only `DevelopmentAnalyticsService`, which writes local Unity logs. It sends no network request or private information. Defined events cover hub open, job select/start/abandon, threshold, completion/result/replay, reward, company level, and save create/load/recovery.

## Performance boundaries

- No save occurs in movement or cutting loops; saves happen at profile creation/migration and valid reward boundaries.
- No Resources scan or scene-wide runtime search selects jobs.
- Only the Boot service root uses `DontDestroyOnLoad`.
- Job HUD text changes only when the displayed second or rounded distance changes.
- Environment objects add no behaviours or update loops.
- Existing lawn cells remain logical data with one reusable cut mask and shared materials.

## Known limitations and future expansion

The hub and result UI use built-in fonts and generated uGUI placeholder art. Economy values, par targets, and level thresholds are playtest defaults rather than final balance. There is one job and no real pause menu. Save encryption, cloud conflict resolution, production analytics, additional tools, employees, neighborhoods, and deeper company progression are intentionally deferred.

Future content should add new definitions and scenes through the same stable-ID data boundaries. It should not expand the persistent controller into a general service locator.

## Manual QA checklist

1. Run **Tools > Lawn Empire > Build Vertical Slice Foundation** twice and confirm validation passes.
2. Start from `Boot` at 1080x1920 portrait; verify safe areas and readable Hub, HUD, and result text.
3. Start the residential card and confirm the correct customer, property, payment, and job title.
4. Pause/background the application during mowing and confirm active time does not jump after resume.
5. Complete near 97%; confirm logical 100%, measured stars, comparisons, detailed rewards, and New Best state.
6. Press result buttons repeatedly; confirm one transition and one reward application.
7. Replay with a worse result; confirm first bonus is absent and saved best values remain.
8. Return to the hub and restart the application; confirm cash, reputation, level progress, completion, and best stars persist offline.
9. Corrupt a disposable development save and verify backup/default recovery logs without an exception loop.
10. Reopen `Prototype_Mowing`; confirm neutral completion, Mow Again, two-run automation, and 25 restarts remain unchanged.
11. Validate touch control and save persistence on representative Android and iOS devices; profile before accepting performance.
