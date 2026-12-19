# CITY Combat & Visual Polish V2 Technical Foundation

This ExecPlan is a living document. The sections `Progress`, `Surprises & Discoveries`, `Decision Log`, and `Outcomes & Retrospective` must be kept up to date as work proceeds. It follows `.agent/PLANS.md` from the repository root.

## Purpose / Big Picture

After this work the `release/city-deploy-1` branch has a reproducible technical base for the CITY art and combat polish pass: isolated visual diagnostic galleries with metadata and link checks, continuous hand/weapon posing for all nine weapon families, an oriented broadside hit shape for the Clerk's flying staples, a diagnostic scale study for the four big bosses, distinct visual personalities for the six district enemies, a decorated rooftop/helipad stage that stays outside combat collision, corrected sorting/sync of existing combat effects, and reproducible balance metric records for seeds 0, 17 and 42. Final hand-drawn replacement artwork and balance acceptance remain with the owner and Codex Astra; this plan never claims or performs that art pass.

## Progress

- [x] (2026-12-15) Checked out and verified the clean baseline commit `4d92809241d4b7b59b28145e0b975321d22e392a` on `release/city-deploy-1`; recorded prior EditMode 200/200, PlayMode 203/203 and Web build evidence.
- [x] POLISH-01: scoped visual capture directories, per-capture metadata, gallery generation from existing files, local link checker, reproducible 1x/0.5x capture helpers and tests.
  - Evidence: EditMode `CityVisualDiagnostics` 2/2 passed (`Game/TestResults/polish01-edit` / nested run moved; see `polish01-edit` run log), PlayMode `CityPolish_CaptureSequencesAreReproducibleAtOneAndHalfSpeed` passed with 72 isolated PNGs and validated gallery tree (`Game/TestResults/polish01-play2`).
- [x] POLISH-02: hand-weapon continuity in `CityHandPose.cs`, `CityFigure.cs`, `WeaponController.cs` with explicit anchors, nine-family grip table, action coverage and capture evidence.
  - Evidence: `CityPolish_HandsCoverNineFamiliesDirectionsAndActions` passed (117 PNGs across 9 families × 8 aims, moving/firing/reloading/switching/dodging/bow draw/dead) in `Game/TestResults/polish02-play`; legacy `CityArt_Hands` passed (450 frames) in `Game/TestResults/polish02-legacy`. Before frames remain in `checkpoint-play-01/item-*.png`.
- [x] POLISH-03: Clerk broadside oriented staple shape with continuous swept collision, existing burst/damage constants and tests.
  - Evidence: `Game/TestResults/polish03-play` — all 7 `CityPolish_OrientedStaple*` tests passed (edge hit the circular radius misses, out-of-width miss, wall stop without tunneling, diagonal width, pool limit/reuse/validation, exactly one 5-damage hit, contract constants); regression `Game/TestResults/polish03-regress` `Projectile|District` 26/26 passed.
- [x] POLISH-04: four-boss presentation scale study (current/+10/+20/+30%) around ground contact without collider or mechanic changes, captures and guard tests.
  - Evidence: `Game/TestResults/polish04-play` — `CityPolish_BossScaleStudyKeepsTheFootLineOnTheGround` and `CityPolish_BossScaleStudyCoversFourBossesWithoutTouchingPhysics` passed; 16 study frames plus `boss-scale-study.json` with measured ratios 1.000/1.100/1.200/1.300 for all four bosses in `.../scale/1x/...`; regression `Game/TestResults/polish04-regress` `CityArt_Police|Frost|Giant|Recluse|CityBossPractice` 5/5 passed.
- [x] POLISH-05: visual-only district enemy personalities for six types with unchanged combat states and timings, tests and frames.
  - Evidence: `Game/TestResults/polish05-play` — `CityPolish_EnemyPersonalitiesCoverSixDistrictsAndStayDistinct` and `CityPolish_EnemyPersonalitiesPoseOnlyWithoutTouchingCombatContract` passed; 18 frames (warn/action/late per enemy) with `personality.json` profiles and Astra briefs under `.../galleries/.../<enemy_type>/1x/...`; regression `Game/TestResults/polish05-regress` `District` 17/17 passed. Collider radius/offset/body scale, actor transform scale, turn timing and held item envelopes checked unchanged.
- [x] POLISH-06: non-physical rooftop/helipad dressing (markings, parapets, skyline, utilities, signage) outside the combat zone, captures and tests.
  - Evidence: `Game/TestResults/polish06-play` — `CityPolish_RoofDressingStaysOutsideArenaAndAddsNoColliders` (office lift → roof segment `3-5` transition, 32 pad stripes/3 H marks/wreck preserved, exterior tiles outside arena and clear of rooms/corridors, no colliders or World layer, sorting ≤2, lift exit/roof/helipad labels, overview + lift-exit frames) and `CityPolish_GiantArenaDressingKeepsFightPhysicsAndCapturesCombat` (Giant practice phase 2 combat, walls/hitbox unchanged, dressing non-physical, boss defeat still works, two combat frames) passed 2/2. Regression `Game/TestResults/polish06-regress` (CityArt_Giant, market/office lift transition, 15-segment roof route, district personalities) 5/5 passed. Frames inspected: `.../galleries/.../roof/1x/.../roof-overview.png`, `roof-exit.png`, `roof-combat-0.png`, `roof-combat-1.png`.
- [x] POLISH-07 (2026-12-20). Verified world scale and status lifetime, direct hit protection, combat effects and room telemetry. Focused XML under Game/TestResults includes polish071-accept-02 (2/2), polish072-fx (5/5), polish073-json (1/1), polish073-play (4/4) and polish074-spec (4/4).
- [x] Technical report, local Web build and full suites. See CITY_POLISH_V2_TECH_REPORT.md and revision.json in the review package.
- [ ] Owner review and separate authorization for publication. Keep the working tree uncommitted.

## Surprises & Discoveries

- The three burn ticks complete before a configured three-second protection expires. The visual can be off while a new direct hit is still blocked. Handling sets hammer stun to 0.85 s at both tested tiers. It does not stack with A.

- Existing tests write flat PNG files directly into the `-testResults` directory (`CaptureCity`, `CaptureShelter`), so captures from different tests can overwrite one another and there is no metadata or automatic link check.
- `CityHandPose.Apply` already handles recoil, reload dip, melee sweeps and bow draw, but only distinguishes melee/bow/pistol/support-in-reload; SMG, carbine, rifle and shotgun all share one generic one-hand-plus-conditional-second-hand layout.
- PlayMode coroutines resume after `Update` and before `LateUpdate` in this batch runner, and `WaitForEndOfFrame` is rejected; deterministic pose assertions therefore call `CityCombatFigure.ApplyPoseNow()` after the input frame instead of relying on `LateUpdate` timing.
- `CityHeavyBossArt` controls a separate `portrait` renderer and leaves the physical `CircleCollider2D` and `Rigidbody2D` untouched, which makes presentation-only scale variants safe around ground contact.
- `CityDistrictDressing.DressHelipad` creates only non-collider `Tile` sprites; the roof arena bounds and wall colliders come from `StreetMapScreen.CreateBossPractice` and the fixed layout.
- Batch Unity exits with code 198 (`No valid Unity Editor license found`) when the offline validity period of `%LOCALAPPDATA%\Unity\licenses\UnityEntitlementLicense.xml` lapses; this machine has no `Unity_lic.ulf`, so the fix is launching Unity Hub (`shell:AppsFolder\UnityTechnologies.UnityHub_2vrhnee42bhxm!UnityHub`) to refresh the entitlement token, after which `-batchmode -runTests` works again. The Licensing Client log (`%LOCALAPPDATA%\Unity\Unity.Licensing.Client.log`) shows `LicenseGroupOfflineValidityPeriodIsExpired` and `401 Token not found in cache` for diagnosis.

## Decision Log

- 2026-12-20. Use real combat in 1-1 for 150 frames at a fixed capture interval on seeds 0, 17 and 42. Separate these samples from incidental test rooms and from human runs. Compare fresh magazines and restored counts separately. Identify the uncommitted revision by HEAD and a SHA-256 manifest covering Assets, Packages and ProjectSettings except temporary InitTestScene files.

- Decision: keep existing test capture entry points (`CaptureCity`, `CaptureShelter`) compatible but route files into isolated subdirectories keyed by test/scenario/scale variant/run id, and regenerate an `index.html` gallery from files that already exist.
  Rationale: existing tests remain unchanged in behavior while new isolation and metadata requirements are met without overwriting prior artifacts.
  Date/Author: 2026-12-15 / OpenCode
- Decision: add deterministic diagnostics hooks (`WeaponController.DiagnosticAim`, `CityCombatFigure.ApplyPoseNow`) while keeping production input and LateUpdate behavior unchanged.
  Rationale: batchmode tests resume before `LateUpdate`; explicit evaluation makes grip, flip, anchor and action assertions reproducible without changing live combat.
  Date/Author: 2026-12-15 / OpenCode
- Decision: implement the Clerk staple as an additive oriented request mode in `Projectile.cs`; all other weapons, enemies and bosses keep the original circular cast path.
  Rationale: the owner only agreed to change the Clerk staple attack; other hits must remain identical.
  Date/Author: 2026-12-15 / OpenCode
- Decision: implement boss scale study as a diagnostic presentation scale factor with production default 1.0, anchored at the sprite's foot line, leaving colliders and mechanics untouched.
  Rationale: variants are study candidates only and must not become production changes before owner acceptance.
  Date/Author: 2026-12-15 / OpenCode
- Decision: keep district enemy personalities purely in a presentation wrapper (`CityEnemyPersonality` + `CityDistrictEnemy.LateUpdate`/`AnimateItem`): uniform figure scale, facing-mirrored resting/action lean, idle bob, held-item swing/reach/size. Unknown types get a neutral no-op profile; combat state machine, collider, movement, damage and timings are never read from it.
  Rationale: six enemies need distinct readable silhouettes and motion for the art pass without altering the already-approved combat rules or hitboxes.
  Date/Author: 2026-12-18 / OpenCode
- Decision: run automated balance metric scenarios with production stats and record the scenario kind separately from manual sessions.
  Rationale: diagnostic boss practice damage (100 per hit) must never distort balance metrics.
  Date/Author: 2026-12-15 / OpenCode
- Decision: keep `CityDistrictDressing.DressHelipad` visual-only and extend it with optional clearance callback (`keep`) and returned sign position: exterior parapets, skyline blocks/windows, utilities, signal lights and helipad board sit outside `RoofArenaHalf` with no collider, default layer and sorting order ≤2; roof segment skips tiles overlapping bridge corridors or other rooms; roof arrival lift door/sign and roof sign stay in the entry room; existing pad markings and helicopter wreck remain, helicopter replacement art is deferred to Astra.
  Rationale: the Giant arena geometry, physics and hitboxes stay untouched while the roof reads as a dressed rooftop; corridors and combat stay unobstructed.
  Date/Author: 2026-12-18 / OpenCode
- Decision: record each boss frame's lowest opaque pixel row inside `HeavyFrames.Body` (via `CityPixels.LowestOpaqueRow`) because `CityPixels.Finish` calls `Apply(false, true)` and makes the texture unreadable afterwards; the scale study then anchors on that foot line and falls back to the canvas bottom for foreign art.
  Rationale: Astra will replace the boss art later, so an automatically derived foot line stays correct where a hardcoded per-boss inset would rot.
  Date/Author: 2026-12-17 / OpenCode

## Outcomes & Retrospective

All seven technical stages completed. EditMode 203/203 and PlayMode 223/223 passed. Web build 20261219-214216-2d917d71 succeeded with one warning. Three-second samples cover the opening fight only. Full-run balance and visual acceptance remain open.

## Context and Orientation

Project root is `C:\Users\user\projects\soul_game`, Unity project is `Game`, Unity editor is `C:\Program Files\Unity\Hub\Editor\6000.3.28f1\Editor\Unity.exe`. Tests run in batch mode with `-runTests -testPlatform EditMode|PlayMode -testFilter <name> -testResults <dir>\results.xml -logFile <dir>\run.log`.

Key files: `Game/Assets/_Game/Tests/PlayMode/FixedStreetMapPlayTests.cs` (capture helpers and art tests), `Game/Assets/_Game/Scripts/UI/CityHandPose.cs`, `Game/Assets/_Game/Scripts/UI/CityFigure.cs`, `Game/Assets/_Game/Scripts/Combat/WeaponController.cs`, `Game/Assets/_Game/Scripts/Combat/IProjectileSpawner.cs`, `Game/Assets/_Game/Scripts/Combat/Projectile.cs`, `Game/Assets/_Game/Scripts/Combat/ProjectilePool.cs`, `Game/Assets/_Game/Scripts/AI/CityDistrictEnemy.cs`, `Game/Assets/_Game/Scripts/AI/CityHeavyBossArt.cs`, `Game/Assets/_Game/Scripts/StreetMap/CityDistrictDressing.cs`, `Game/Assets/_Game/Scripts/StreetMap/Stage5PreviewController.cs`, `Game/Assets/_Game/Scripts/Actors/CityBurn.cs`, `Game/Assets/_Game/Scripts/StreetMap/CityCombatReport.cs`, and `Game/Assets/_Game/Scripts/Editor/CityWebBuildCommands.cs`.

## Plan of Work

Stage POLISH-01 adds `Game/Assets/_Game/Scripts/Diagnostics/CityVisualDiagnostics.cs` containing directory scoping, metadata JSON, HTML gallery generation and a local link validator. `CaptureCity` and `CaptureShelter` route through it. Tests verify isolation, metadata fields, existing-files-only gallery links and deterministic 1x/0.5x capture sequences.

Stage POLISH-02 extends `CityHandPose` with grip classification, shoulder/wrist anchors per family and per-family main/support hand placement while preserving recoil, reload, bow tension and melee sweeps. `WeaponController` exposes grip/action state, `CityFigure` passes blocked states and anchors, and PlayMode tests iterate nine families across eight aim directions and action states, producing comparison frames.

Stage POLISH-03 adds `Oriented`, `Width` and thickness fields to `ProjectileSpawnRequest`, keeping the original constructor unchanged. `Projectile.FixedUpdate` uses a swept oriented-box overlap path only when `Oriented` is true; `CityDistrictEnemy.ShootStaple` uses the oriented request with 3 staples per burst, 5 damage, speed 12, lifetime 1.5 s and 0.2 s spacing. Tests cover edge hits, misses, walls, diagonals, pool reuse and single damage application.

Stage POLISH-04 adds `CityBossScaleStudy` with variant factors 1.0/1.1/1.2/1.3 and anchor-preserving application in `CityHeavyBossArt`; production default remains 1.0. Captures and tests cover all four bosses in practice arenas, guard unchanged colliders/body positions, and record candidate ratios.

Stage POLISH-05 adds `CityEnemyPersonality` presentation values for the six district enemies, applied only to figure scale/slant/bob and held-item reach/pose inside `CityDistrictEnemy.LateUpdate`/`AnimateItem`. State timing, speeds, damage and colliders are unchanged; tests assert profiles and capture frames.

Stage POLISH-06 extends `CityDistrictDressing.DressHelipad` with visual-only roof markings, parapets, skyline blocks with lit windows, cables, vents/pipes, technical boxes, signal lights, lift exit and roof signage placed outside the combat arena bounds. Tests assert no new colliders inside the arena and capture overview/exit/combat frames.

Stage POLISH-07 corrects effect sorting/sync orders in `CityBurn` and boss ground/vine/volley visuals relative to actors/projectiles, adds `CityCombatMetricsCollector` with machine-readable JSON per room, and adds deterministic automated scenarios for seeds 0, 17 and 42 using production stats plus specialization records (increased-magazine starting ammo and Hammer stun + balance module).

Final steps create the technical report, run targeted tests after each stage, run full EditMode and PlayMode suites, build the local Web player, assemble and validate the review archive. Stop before committing or pushing.

## Concrete Steps

From `C:\Users\user\projects\soul_game`:

    & 'C:\Program Files\Unity\Hub\Editor\6000.3.28f1\Editor\Unity.exe' -batchmode -projectPath .\Game -runTests -testPlatform PlayMode -testFilter CityPolish -testResults .\Game\TestResults\polish-play\results.xml -logFile .\Game\TestResults\polish-play\run.log

Full suites use the same command without `-testFilter`, EditMode uses `-testPlatform EditMode`, and the Web build uses `Game/Assets/_Game/Scripts/Editor/CityWebBuildCommands.cs` through Unity batchmode `-executeMethod Game.Editor.CityWebBuildCommands.BuildCityWeb` (verify exact method signature before running).

Expected results: all new POLISH tests pass, EditMode count is at least 200 with 0 failures, PlayMode count is at least 203 with 0 failures, and the Web build report shows status succeeded with 0 errors.

## Validation and Acceptance

A reviewer can open any generated gallery `index.html` after extracting the review archive, follow every image link without 404s, and see captures separated by test, scenario, scale variant and run id with JSON metadata. Tests demonstrate the Clerk staple's broadside edge hit hitbox, misses, wall collisions and pool behavior; boss scale tests demonstrate factor application and unchanged physics; district personality tests demonstrate visual-only application; rooftop tests demonstrate no added colliders inside the arena; balance metric JSON records contain all required fields for seeds 0, 17 and 42 and are marked as automated diagnostics rather than manual runs.

## Idempotence and Recovery

Capture and gallery generation only writes inside `Game/TestResults`, creating scoped subdirectories and rewriting `index.html` from existing files; it never deletes files. Test saves use unique `Guid` directories. Diagnostic overrides (`CityBossScaleStudy`) default to production values and are reset in `finally` blocks. If a batch-mode Unity run is interrupted, rerun it into a fresh results directory; existing checkpoint result folders (`checkpoint-edit-02`, `checkpoint-play-01`) are never overwritten.

## Artifacts and Notes

Baseline verified before changes:

    HEAD = origin/release/city-deploy-1 = 4d92809241d4b7b59b28145e0b975321d22e392a
    EditMode checkpoint-edit-02: 200/200 passed
    PlayMode checkpoint-play-01: 203/203 passed (2458 PNG captures)
    Web build 20261215-112252-9042bc0b: succeeded, 0 errors

## Interfaces and Dependencies

`Game/Assets/_Game/Scripts/Diagnostics/CityVisualDiagnostics.cs`: static capture service with `BeginScenario`, `Capture`, `CaptureSequence` helpers, `WriteMetadata`, `BuildGallery`, `ValidateGalleryLinks` and `GripComparison` support.

`Game/Assets/_Game/Scripts/UI/CityHandPose.cs`: extended with `CityGrip` classification, `GripFor(CityFamily, bool)`, `Grip`, `ShoulderAnchor`, `SupportAnchor`, `MainWrist`, `SupportWrist`, `Visible` and blocked-state reset.

`Game/Assets/_Game/Scripts/Combat/IProjectileSpawner.cs`: `ProjectileSpawnRequest` gains read-only `Oriented`, `BroadWidth`, `Thickness` fields and an overloaded constructor while the original constructor stays source-compatible.

`Game/Assets/_Game/Scripts/AI/CityBossScaleStudy.cs`: static study controller with `Variant` enum, `Factor(variant)`, `SetVariant`, `Reset`, `ApplyPresentationScale` and candidate ratio metadata.

`Game/Assets/_Game/Scripts/AI/CityEnemyPersonality.cs`: static profile table for six district enemy ids with proportions, slant, bob amplitude and weapon reach/offset.

`Game/Assets/_Game/Scripts/StreetMap/CityCombatMetricsCollector.cs`: records per-room JSON metrics (enemy kill time, room time, boss fight time, ammo spent, hits/misses, damage taken, stamina spent, deaths, weapon/tier/specialization/module) with `scenarioKind` distinguishing automated diagnostic from manual runs.

All changes stay inside the Unity project `Game` and existing architecture; no existing tests are deleted or weakened.
