# CITY: first Web playtest corrections

## Purpose and milestones

Preserve shelter art and the knife grip. Make actual CITY street props as readable as gallery samples, improve the side pose, explain hazards and bring departure and return to life.

## Progress

- [x] Compare release/preview object creation and defeat flow.
- [x] Correct knife side visibility, release prop art and street drum interaction.
- [x] Add enamel UI and skippable outbound/return vignettes.
- [x] Verify with targeted regression tests, capture material and build a distinct Web player.

## Surprises & Discoveries

CityProp.Sample only dresses the first room under VisualPreview; ordinary releases draw street props with solid rectangles. The thin rectangle is a signal, not a sedan. CityHandPose disabled the off-hand palm but still called Pose on its sleeve and forearm. A future revival price is only a constant: no crystal revival transaction exists.

## Decision Log

Keep boss arena mechanics and previous gallery. Activate street drums on genuine hits or landings, not walking. Keep the searchable supply drum inert. Return plays after choosing the existing shelter action on defeat; do not invent a crystal purchase. No commits or publication.

## Outcomes & Retrospective

- Final targeted PlayMode: 9/9, Game/TestResults/city-playtest-01-final.xml. Includes the real departure button into a release-layout street, knife side poses left/right at rest and in motion, diagonals and two-handed regression; explicit defeat return and unchanged confirmed crystal balance. Gameplay callbacks checked for blade, enemy projectile and landing. Area damage checks cover escaping, duplicate colliders and cancelled room state.
- Release build: Game/Builds/CityDeploy/Web/20261220-172658-d8bd4061/player, 0 errors, 1 warning, 9577047 bytes. Baseline 20261220-170210-5db2c3ed preserved. Launch locally with Game/Tools/PreviewCity.ps1 -Port 8792 -BuildId 20261220-172658-d8bd4061.
- Before/after shelter, actual street and knife, six sampled cinematic frames: Game/TestResults/city-playtest-01/index.html (ten image links). Road and recovery each last 6 seconds and can be skipped. No change to existing scenes, character damage numbers or purchases. A real revive flow does not yet exist.
- Existing direct damage on the old plain red release decoration was not independently reproduced; it had no damage handler. Ordinary attacks by nearby combatants remain possible. New drums have a 0.9s warning and one blast, ordinary enemies receive 5 vs 20 to the player before armor. Supply barrels are green, inert, marked with a cross. Other boss barrel mechanics remain independent.
- HTTP smoke returned 200 for release index, loader, framework, data and WASM. The controlled Windows browser was unavailable: visually judge the new build via local URL, particularly the camera transition, touch ergonomics and enemy balance. The entire historical PlayMode suite was not rerun in this pass.

## Follow-up: CITY departure panorama

The outbound sequence now uses tracked skyline, district ruins, wet roadway and near guardrail layers, plus an outlined armoured utility van with angular arches, weathered panels, animated wheels, braking and a visible side-door exit. It samples the same CPU drawing used by the CITY figure, without loading a second texture pack or reading pixels back from the GPU. The controller, original 3.5 + 2.5 seconds, skip and return flows are unchanged.

The combined targeted regression `Game/TestResults/city-playtest-01-combined.xml` passed 15/15. The departure-specific test verifies the actual hero pixels appear at the final landing position; the existing full route drives the cutscene to CITY then resolves defeat safely. Captured frames: `Game/TestResults/city-departure-polish/index.html`.

Combined Web build: `20261220-173957-72ec4ee8`; 0 errors, 1 warning, 9,601,281 bytes. Launch `Game/Tools/PreviewCity.ps1 -Port 8793 -BuildId 20261220-173957-72ec4ee8`. HTTP smoke verified positive lengths, expected MIME and Brotli headers for all five player resources, and WebAssembly magic/version. Full interactive browser play and visual taste are for manual review.
