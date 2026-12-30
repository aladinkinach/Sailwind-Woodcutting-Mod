# Sailwind Woodcutting — TO DO

Available development source: 0.2.3 (compilation and initial runtime validation confirmed; remaining tests pending). Version 0.2.2 was compiled and run by the player; 9 of 15 tests confirmed, 6 unconfirmed. Version 0.2.1 retains all 9 confirmed tests, including nighttime town protection.
Last updated: 30 December 2026.

**Development rule:** analyze results and present proposals to Aladin; await suggestions and explicit authorization before changing code or creating a new version. This document is a work list only.

## Version 0.2.3 — authorized source update

- [x] Set default RegrowHours to 168 in-game hours (seven days); preserve custom configuration and existing save handling. Existing configurations with 1 hour require a manual change to 168 for normal gameplay.
- [x] Update the version to 0.2.3, translate documentation and the build prompt to English, preserve all other functionality.
- [x] Compile using legitimate local Sailwind, Unity and BepInEx dependencies; verify the build (owner supplied the DLL, reported an empty build log; assembly and default verified).
- [x] Startup confirmed by LogOutput(2).log: version 0.2.3; active RegrowHours=168, NPC distance=50, WoodPerTree=20, off-screen requirement enabled. Town restriction and colliderless-tree cut yielding 20 firewood confirmed. Cut recorded on day 382 at hour 13.896, eligible on day 389 at hour 13.896. Actual regrowth and persistence across reload remain to be tested.
- [x] Upload verified binary to the private repository under dist/v0.2.3/.
- [ ] Create a formal GitHub pre-release with the verified DLL as an asset.
- [ ] Confirm the default on a fresh configuration; confirm an existing configuration retains its custom interval.
- [ ] Run regression checks and the remaining 0.2.2 tests. Use RegrowHours = 1 for accelerated testing if desired; restore 168 afterward.

## Current summary — version 0.2.2 test baseline

### Current test configuration (updated by the player)

- WoodPerTree = 20 pieces: fixed default approved by the player, retained until possible implementation of trunk-size-dependent yield.
- MinNpcDistance = 50 m. The player edited the .cfg directly because larger distances prevented cutting trees. The previous 200 m is recorded only as historical configuration observed in Player(7).log; 50 m is the current test value, not yet declared final.
- RegrowMinPlayerDistance = 200 m: independent setting, minimum distance from tree to player for discreet regrowth. No change requested.
- In future sessions, verify whether 50 m adequately protects towns without excessively limiting gathering outside towns.

### Changes implemented in 0.2.2 — validation in progress

- [x] Town messages (new message confirmed by the player): hint "No tree cutting in town" and notification "Tree cutting is prohibited within town limits."; retain NPC distance in the technical log.
- [x] Discreet regrowth (implemented; test pending): after RegrowHours, keep the tree cut until the player is at least 200 m away and the tree is outside the field of view; configurable distance RegrowMinPlayerDistance = 200. Preserve pending state in the save and avoid duplicate generation. A genuinely unloaded island may naturally show eligible trees upon return.

### Conversion of wood and containers aboard (experimental implementation)

- [x] Lumber confirmed by Player(7).log: prefab 217, (47) lumber(Clone). Cutting confirmed in game: 12 pieces, provisional yield.
- [x] Empty salt barrel: prefab 385, ShipItemSalt and exact name, 3 pieces approved. Yield confirmed in game; full barrel cannot be cut.
- [x] Logs identification confirmed by Player(8).log: prefab 205, name 205 (35) logs, ShipItem=True, Good=True, SaveablePrefab=True, native wood=0, verified logs candidate=True. 0.2.2 already recognizes the item in runtime diagnostics. Chip log M/E (92/93) excluded.
- [ ] Test cutting logs in game (provisional configured yield 20 pieces); no purchased instance has been tested yet.
- [x] Cutting wood aboard confirmed both while stationary and underway; firewood remains after reloading the save. Native workflow reused, without changing movement protection or automatic crate filling for these items.
- [x] Firewood generated aboard used and consumed in a stove, confirmed by the player.
- [x] Original cargo (lumber) consumption confirmed: the item disappeared after cutting.
- [ ] Absence of firewood/cargo duplication unconfirmed; verify counts and persistence after saving/reloading.

### Implemented and confirmed

- [x] Cutting trees with and without colliders, and visual removal without hiding neighboring trees.
- [x] Native Chop tree hint.
- [x] Automatic filling of an empty crate.
- [x] Persistence of cut trees after reloading the save in 0.2.0.
- [x] No noticeable FPS loss reported in 0.2.0.
- [x] Town protection even at night, in 0.2.1.
- [x] Actual yield of 20 pieces per tree, in 0.2.1.
- [x] Filling partially occupied crates, in 0.2.1.
- [x] Distribution across multiple crates and excess on the ground, in 0.2.1.
- [x] Regrowth after one in-game hour, in 0.2.1.
- [x] Persistence of cut trees after reloading the save, in 0.2.1.
- [x] Persistence of firewood in crates after saving and reloading in 0.2.1.
- [x] Use of firewood in stoves.
- [x] Cutting permitted outside the protected town area.
- [x] No noticeable FPS reduction in 0.2.1.

### Complementary tests (in addition to the version checklists)

- [ ] Additional specific cases: regrowth across midnight, return to the island, absence of duplicated firewood, original interactions. Also test the distance/visibility rule already implemented in 0.2.2.

### New outstanding issue — axe stuck in trunk

- [ ] Investigate preventing axe penetration/release inside a tree collider. The player reported being able to drop the axe inside a trunk, but the collider intercepted retrieval. Investigate collision handling while the item is held, native dropping/release routine and interaction raycast priority. Initial proposal: test overlap of the actual axe volume with solid tree colliders before allowing release; if overlapping, keep it in hand and show a contextual message. Also evaluate limiting/retracting the held axe position in front of the trunk, to address the request to prevent entry into the tree. Do not change global collision layers or add physical colliders to decorative trees; preserve animation, range and cutting with/without colliders. Test release beside the trunk, normal release, recovery, cutting and FPS. Cause and solution are unverified; present the proposal to the player before modifying code.

### Future

- [ ] Yield proportional to trunk size (collect measurements in logs).
- [x] Fixed default WoodPerTree = 20 approved; retain until proportional yield is implemented.
- [x] Default regrowth interval decided: 168 in-game hours in 0.2.3.
- [ ] Final town-protection distance after testing.

The sections below retain the technical and decision history; the items in this summary represent the current state. Earlier unchecked items are retained as historical records and may have been confirmed in later sections.

## New requests — implemented in 0.2.0, awaiting tests (historical)

- [x] **Contextual cutting hint (appearance confirmed by the player in 0.2.0).** When pointing at an eligible tree while holding the axe, show Sailwind's original interaction hint (mouse icon with right button highlighted and descriptive text), similar to opening a crate. Suggested text: “Chop tree”. The supplied DLL confirmed that `LookUI.ShowRicon()` uses the native icon and `controlsText` is a TextMesh; the game already shows “cut” for the axe. Proposal: integrate at the end of `GoPointer.LateUpdate`, reuse this system, respect game hint settings and prioritize native targets. The hint requires continuous detection, but avoid global MeshCombiner scans every frame; maintain scene cache, update on demand and avoid per-frame logs. Hide the hint when no valid target exists or the axe is not equipped.
- [ ] **Minimum NPC distance.** Add a configurable parameter to prevent cutting near NPCs, reducing cutting in town centers and improving realism. Suggested name: `MinNpcDistance`, in meters. **Originally approved default: `0` meters (restriction disabled by default).** The player can configure a positive distance later. DLL confirms NPC classes including `NPCAnimations`, `NPCPlayerCol`, `Shopkeeper` and `PortDude`. Proposal: register only active NPCs in the scene, remove duplicates and calculate horizontal distance from trunk to nearest NPC, checking at start and end of cutting. No NPC search when the value is zero; confirm NPC coverage in game. Use contextual restriction hint if native integration permits. This is a proximity rule, not actual administrative town limits.

## Balance and transport (decisions/outstanding tasks)

- [x] **Firewood yield per tree — 20 confirmed in 0.2.1.** A cut barrel gives six pieces; a tree should give four times as much, reducing the need to fell trees. Implemented in 0.2.0: `WoodPerTree = 24` by default, cap 48. One-time migration of old default 5 to 24; other custom values preserved. Await in-game test. Aladin later decided to reduce it to 20, matching a 20-slot crate. In the existing version, change WoodPerTree = 20 in the cfg; 0.2.1 implemented default 20 with one-time migration of old defaults (24 or 5), retaining other custom values.
- [x] **Existing empty crate — automatic filling confirmed by the player in 0.2.0.** The player takes an empty crate to a tree. If an eligible crate is nearby, deposit firewood automatically up to capacity; excess stays on the ground. If no crate exists, leave it all on the ground. Do not spawn a new crate out of nowhere. DLL investigation: `CrateInventory.InsertItem(ShipItem)` records the save link to the crate; the native routine waits for the end of the frame before inserting. The interface uses capacities of 8, 12, 20 or 30 slots depending on model. Implemented in 0.2.0: only the nearest empty, open/unsealed, player-owned crate within a configurable 2 m of the trunk; respect actual capacity, leave excess on the ground and never insert into unknown crate models. The player confirmed an entirely empty crate receives firewood; any item prevents filling, as implemented. Verify counts, excess and persistence in game. Approved decision: option 3, accept any partially filled crate with free space, even with non-firewood items. Preserve the items and fill all eligible crates in the configurable radius, nearest trunk first, respecting each capacity and leaving only final excess on the ground. Implemented in 0.2.1 with express authorization; partially occupied crates, distribution across multiple crates and excess on ground confirmed by the player.
- [ ] **Yield proportional to tree size — idea approved for future study.** The original trunk mesh is accessible even for colliderless trees; height, dimensions and scale can be logged to calibrate approximate size. Initially retain fixed 24 pieces (historical proposal) and collect measurements in cutting logs, without enabling variable yield. Discussed suggestions, not final values: small 12, medium 24, large 36, very large 48. Consider physical item count, transportation and game economy.

## Earlier technical outstanding tasks

- [x] Identify trees without solid colliders: confirmed in 0.1.5 in `Player(5).log`, after manual correction of compilation error CS0136 (redeclared contact variable). Three colliderless cypresses were geometrically detected, disappeared and generated five pieces each. First scan found 17 colliderless candidates; subsequent scans recorded 16 and 15. Detection adds no physical collider. Other islands and types may need further tests. Manual fix incorporated into 0.2.0.
- [ ] Cut-tree persistence and regrowth between sessions and island reloads. 0.1.5 was limited to loaded scenes; 0.2.0 proved persistence on save load (5 records, 5 removals reapplied). Regrowth and return to island remained to be confirmed at this stage. DLL confirms `GameState.modData` is a Dictionary<string,string> serialized in the save by `SaveContainer.modData`; `SaveLoadManager.SaveModData` and `LoadModData` are integration points. Proposal: store only the mod's exclusive key, identify each tree using island, hierarchy and stable local coordinates, store cutting day and reapply removal when loading the island before 7 days. Reapply visual removal only, without spawning firewood again; return after the interval to restore tree. Test save/load, slot switching and travel between islands on a backup.
- [ ] Verify saving, reloading and use of generated firewood in stoves, if not yet explicitly tested.

## Confirmed functionality

- [x] Cutting trees with colliders and generating five pieces of firewood.
- [x] Recognizing `tree_fat` and `tree_fat_002`, using configurable wildcards.
- [x] Visual removal of cut tree, preserving neighboring trees, by separating game mesh groups.
- [x] No noticeable FPS decrease during the user's reported 0.1.4 test.
- [x] Previous features remained unchanged during reported tests.
- [x] Cutting and visual removal of three colliderless trees in manually corrected 0.1.5: 15 pieces total, per log and player report.

## Configuration of version 0.2.0

```ini
ChopSeconds = 6.6
WoodPerTree = 24
RegrowDays = 7
TreeTypes = tree_*
EnableColliderlessTrees = true
ShowChopHint = true
MinNpcDistance = 0
CrateSearchRadius = 2
PersistentTrees = true
ConfigRevision = 2
```

## Outstanding tests of 0.2.0 (historical)

- [x] Compile on the player's computer and confirm version 0.2.0 in the log. Player(6).log and LogOutput(1).log confirm startup with 24 pieces, NPC=0, crate=2 m, persistence and hint enabled.
- [ ] Verify 24 pieces, cutting trees with and without colliders, disappearance and neighboring trees.
- [x] Verify native "Chop tree" icon appears: confirmed by user.
- [ ] Confirm hint disappears when aiming away and interactions with normal objects.
- [x] Empty crate: automatic filling confirmed by user. A crate with one item receives zero firewood, as implemented.
- [ ] Verify capacity, excess on ground, withdrawing firewood and using it in stove.
- [x] Load save and reapply tree removal: both logs confirm 5 records loaded in slot 2 and 5 trees removed on island 15 (cut day 382), with no recorded firewood generation during restoration.
- [ ] Confirm preservation of firewood in crates/on ground, return to island and regrowth after seven game days. Test on backup.
- [ ] Test NPC distance with a positive value; return to 0.
- [x] Observe FPS: player noticed no decrease in version 0.2.0.
- [ ] Collect tree-size diagnostics.

0.2.0 was created with Aladin's express authorization. Static review of lexical syntax, DLL references and ZIP integrity performed. The environment lacked a C# compiler and complete game libraries: no real compilation or execution took place. Variable yield by size remains for study; only approximate trunk measurement was added.

## Test results of 30 December 2026

The player reported that everything apparently worked. Player(6).log and LogOutput(1).log show the correct version and no errors directly attributed to Woodcutting. Five reapplied removals confirmed: tree_fat_002, tree_fat (13), tree_cypress (2), tree_cypress (12) and tree_cypress (16). Session logs contain no new cutting or crate insertion events; individual verification of those results, visual hint and yield remained. No new mod version was created.

### Subsequent player confirmation

The Chop tree icon appeared; an empty crate received firewood, while a crate with any item received none and all firewood went to ground. No FPS drop noticed. Retain version 0.2.0 while discussing filling partially occupied crates.

## Balance decisions and test configuration (30 December 2026)

- [x] Fill any crate with available space, regardless of existing item type (option 3 approved). Example: a 20-slot crate with 3 items receives 17 pieces; 3 remain on ground. Do not remove original items. Aladin also approved filling multiple crates within 2 m, nearest first, until the 20 pieces or available slots run out. Example: first crate 8 slots, second 10; distribute 8 and 10, leave 2 on ground.
- [x] Fixed yield of 20 pieces per tree, new approved default; 0.2.0 allows changing WoodPerTree from 24 to 20 in cfg.
- [ ] Test NPC proximity with MinNpcDistance = 50 meters. Can already be tested in 0.2.0 via cfg. Final distance to be determined after testing; previous approved default was 0.
- [x] Regrowth after one hour confirmed in 0.2.1. DLL investigation confirmed Sun.sun.globalTime is a public float (global game clock in hours); Sun.Update subtracts 24 and increments GameState.day on day rollover. Proposal: store day and hour, measure elapsed game time as day × 24 + hour, add hours setting (1 for test, 168 for 7 days). Aladin confirmed one hour **in game**, not real time. Final configuration could be 168 hours (seven in-game days); test uses 1 hour. 0.2.0 only stores integer day and RegrowDays has an effective minimum of 1; a fraction in cfg is insufficient. Consider migrating old records without exact time; test on backup save.

No code changes or new version until express authorization.

## Version 0.2.1 — implemented 30 December 2026

Express authorization received. Code based on the already tested 0.2.0 package. 0.2.1 installed and tested by the player; specific results recorded below.

```ini
ChopSeconds = 6.6
WoodPerTree = 20
RegrowHours = 1
TreeTypes = tree_*
EnableColliderlessTrees = true
ShowChopHint = true
MinNpcDistance = 50
CrateSearchRadius = 2
PersistentTrees = true
ConfigRevision = 3
```

Implemented:
- All purchased, unsealed crates with free slots within radius receive firewood in distance order; original contents preserved. Excess on ground.
- Global game hour + day recorded; RegrowHours replaces RegrowDays. Test interval 1 in-game hour; 168 for seven days.
- Save-format migration preserves old day index and writes time to an additional exclusive key. Old trees without time use last plausible hour of cut day or current hour if cut on same day. Old expired records may allow trees to reappear under the test interval, without spawning firewood.
- One-time migration of previous defaults 24/5 to 20 and NPC 0 to 50, preserving other values.

Specific tests still pending at this stage:
- [x] Player reported 0.2.1 working after installation. Log of this version not yet sent.
- [x] Filling partially occupied crates and distributing across multiple crates with excess on ground confirmed by player (per-crate test counts not supplied).
- [x] Town cutting protection confirmed even after dark, when NPCs are not visible. Cutting outside town later confirmed by player; coverage on different islands can be checked in complementary tests.
- [x] Regrowth after 1 in-game hour confirmed.
- [ ] Confirm specific case of crossing midnight.
- [x] Cut-tree persistence after reloading save confirmed.
- [x] Firewood persistence in crates confirmed by player.
- [ ] Confirm specific return-to-island and absence-of-duplication cases.
- [x] No noticeable FPS reduction confirmed in 0.2.1.
- [ ] Verify any original interactions in complementary tests.

Lexical/structural review, verification of Sun.sun.globalTime and save/load hook ordering in DLL, and distribution/time model tests completed. No real C# compilation or game execution in this environment. Retain size-dependent yield for future work.

## Message adjustment — requested after 0.2.1 tests (implemented in 0.2.2)

- [x] Replace contextual restriction hint "Too close to NPC" with "No tree cutting in town" (or similar approved text). Also replace notifications at cutting start and finish with "Tree cutting is prohibited within town limits." Retain technical distance message only in log. Player confirmed current rule prevented cutting even at night, when NPCs had gone away, desired behavior for town protection. Do not change MinNpcDistance mechanism or assume actual administrative boundaries: NPCs approximate the town area. No new version without authorization.

## Discreet regrowth — requested after 0.2.1 (implemented in 0.2.2)

- [x] Avoid trees reappearing in front of player. Rule approved for testing: RegrowHours makes the tree eligible, but visual regrowth in a loaded scene only occurs when (1) interval elapsed, (2) significantly larger minimum distance from player (user rejected 30 m and suggested 200–500 m; 200 m approved for testing, adjustable later to 500 m or another value; RegrowMinPlayerDistance, in meters), (3) approximate tree volume outside camera field of view. Use conservative frustum test with original tree bounds, including partially visible trunk/foliage; no occlusion raycast required at this stage. If camera/player position is invalid, wait. Keep cut state and persistent record while player is nearby or looking even after expiry; never permit another cut before actual regrowth. Trees on genuinely unloaded islands may naturally reappear on return after interval; verify difference between unloading and scenery system hiding. Consider save/load: preserve deferred regrowth records without spawning wood when restoring state. Test looking at the tree, looking away at short range, moving away without looking and returning to island. Do not create a new version until expressly approved.

## Interactive checklist — results submitted by player (0.2.1)

- [x] 20 pieces of firewood per tree
- [x] Filling partially occupied crates
- [x] Distribution across multiple crates and excess on ground
- [x] Regrowth after one in-game hour
- [x] Cut-tree persistence after reloading save
- [x] Firewood persistence in crates
- [x] Firewood usable in stoves
- [x] Cutting permitted outside protected town area
- [x] No noticeable FPS reduction in 0.2.1

Notes: none. Second checklist submission confirmed the four remaining items; 9/9 completed, preserving previous five confirmations. No new version created, as expressly requested.

## Conversion of items into firewood aboard — request history

- [ ] Support lumber, logs and empty salt barrels, including aboard boats; proposal to discuss before creating a new version. Town-area MinNpcDistance restriction remains exclusive to trees, not already purchased/player-owned wood.
- Investigation of supplied Assembly-CSharp.dll: ShipItem.firewoodAmount is a public integer field, and ShipItemAxe.CanChop(ShipItem) requires a sold item and positive firewoodAmount. Native ChopItem uses firewoodAmount to instantiate firewood, registers it in save and calls ShipItem.DestroyItem. It already checks ShipItemSalt.amount to block nonempty salt barrels. Player(6).log identifies salt barrel prefab 385, salt barrel(Clone). Approved yield 3 pieces for an empty salt barrel due to small size; validate prefab also by ShipItemSalt type and name.
- Lumber and logs: exact names/indices not found in logs supplied at the time; chip log (92/93) is a navigation instrument, not wood. Obtain list of wood prefabs via PrefabsDirectory.directory with limited diagnostics (names, indices, ShipItem.name, firewoodAmount, mass, Good and components) or request Player.log generated on loading a save with already purchased lumber and logs. Do not allow cutting any object simply containing the word log, instruments, structural components, mission cargo, unpurchased items or full containers. Confirm Good.GetMissionIndex < 0 for missionless commercial cargo with a Good component; DLL confirms RegisterAsMissionless sets -1.
- Technical preference: reuse native axe mechanism enabling only identified prefabs/instances for configurable yield; preserve validations and normal actions. Original function also compares ItemRigidbody.GetBody().velocity with Vector3.zero; test cutting on a moving boat. If check prevents use aboard, study deck-relative velocity/attachment state only for new items, without disabling global protection. Ensure firewood registration, safe position within boat and single consumption of original item, without duplication on reload.
- Approved yield: empty salt barrel = 3 pieces (small). Provisional yields for discussion, not approved: lumber 12, logs 20; adjust after identifying sizes. Using nearby crates to store firewood from new items can be discussed.

No code changes or new version at this stage; await express authorization.

## Version 0.2.2 — authorized implementation (30 December 2026)

Express authorization: "I don't have a save with the log item. This Player.log has lumber. After reading the log, let's implement what is possible."

- Player(7).log confirmed prefab **217 (47) lumber(Clone)**, salt barrel 385 and chip log M/E instruments (92/93, excluded). Log configuration: WoodPerTree=20, MinNpcDistance=200, RegrowHours=1, CrateSearchRadius=2, persistence and hint enabled. Preserve preferences, no new migration.
- New message and discreet regrowth implemented: configurable minimum distance 200 m, mesh volume outside frustum, game clock; pending records preserved after expiry and across save/reload. Absent islands: check anchor distance and loading state before clearing expired records. Merely disabled islands remain registered. No firewood generated during regrowth.
- New settings: [CargoWoodcutting] WoodPerLumber=12 (provisional), WoodPerLogs=20 (provisional), WoodPerEmptySaltBarrel=3 (approved); zero disables item extension. [Woodcutting] RegrowMinPlayerDistance=200. MinNpcDistance remains as configured by player.
- Cutting via native CanChop/ChopItem, temporary firewoodAmount change only during ChopItem; no permanent prefab changes. Sale/ownership, outside crates, missionless cargo and empty barrel checked. Native movement validations preserved. Crate mechanism not used for new items.
- Catalog diagnostic log records names, indices, components and native yield. Enables logs only with exact name logs/wood logs and verified components; singular log is diagnostic only. Does not claim logs prefab was found before execution.

### Interactive checklist — results submitted by player (0.2.2)

**9/15 confirmed (60%); 6/15 unconfirmed.** Unconfirmed means awaiting confirmation, not necessarily failure.

- [x] Compilation and startup without errors
- [x] Lumber produces 12 pieces
- [x] Empty salt barrel produces 3 pieces
- [x] Full salt barrel cannot be cut
- [x] Cutting wood aboard a stationary boat
- [x] Cutting wood aboard while sailing
- [x] Firewood generated aboard remains after reloading save
- [x] New town-protection message
- [ ] Tree does not regrow with player closer than 200 m
- [ ] Tree does not regrow within field of view
- [ ] Regrowth outside field of view and beyond 200 m
- [ ] Persistence of deferred regrowth
- [ ] Regrowth on return to island
- [ ] Cutting logs produces 20 pieces
- [x] No noticeable FPS reduction

Player observation: "A tree's collision box did not prevent me from dropping the axe inside the trunk, but the collision box prevented me from retrieving it. Is there a way to stop the player from moving the axe into the tree?"

Recorded as a new technical outstanding axe collision/release issue, without changing code. Preferred solution is to investigate held-axe behavior and overlap validation before release while retaining original controls. Evaluate prevention of axe penetration, if feasible, without interfering with cutting animation.

### Complementary tests of 0.2.2 (outside the 15 checklist items)

- [ ] Confirm town message specifically at night if necessary; nighttime protection itself already confirmed in 0.2.1.
- [x] Logs diagnostic obtained in Player(8).log: prefab 205 recognized by 0.2.2; actual cutting remains pending.
- [x] Use of firewood generated aboard: player confirmed stove consumption.
- [x] Original lumber consumption: player confirmed cargo disappearance after cutting.
- [ ] No duplication: player did not confirm; verify firewood count and that cargo does not reappear after saving/reloading.
- [ ] Confirm 1-hour interval combined with distance and visibility, including across midnight.
- [ ] Additional regression: yield 20, crates, trees with/without colliders and other native cuttable items. FPS and compilation already confirmed in 0.2.2.
- [ ] Confirm final lumber/log yields and town/regrowth parameters.

All nine confirmed results of 0.2.1 remain valid and preserved for that version. 0.2.2 was compiled and tested by player, with nine confirmations to date. The collision observation is new; do not convert any of the six unconfirmed items into a failure. No new version was created or code modified at this stage. Await new results, proposals and express authorization before creating another version.

### Player configuration adjustment (30 December 2026)

The player said: "I changed the .cfg minimum NPC distance to 50 m; greater than that prevented cutting trees." Record MinNpcDistance = 50 m as current test setting, separately from RegrowMinPlayerDistance = 200 m. No change to code, package or confirmed results; retain the 9/15 checklist in 0.2.2 and 9/9 in 0.2.1.

### Player(8).log — diagnostics and default yield (30 December 2026)

- Express player decision: WoodPerTree = 20 by default until eventual implementation of yield varying with tree size. 0.2.2 already uses 20 as default; no change needed.
- Startup line confirms 0.2.2, WoodPerTree=20, NPC distance=50, regrow hours=1.00, crate radius=2, persistence=True, hint=True, regrow min player distance=200, off-screen required=True, cargo cutting=True, lumber=12, logs=20, empty salt barrel=3.
- Diagnostics confirm prefab **205 (35) logs**, ShipItem=True, Good=True, SaveablePrefab=True, native wood=0, verified logs candidate=True. Existing extension recognizes prefab; no new version needed to enable it. Logs cutting test (20 pieces), onboard/save behavior and definitive yield not yet confirmed for logs. Prefabs 217 (47) lumber and 385 salt barrel confirmed again; chip log M/E 92/93 excluded.
- Loaded save had 0 cut-tree records (slot 2, day 382, hour 13.544), and no cutting/regrowth operations recorded this session. No evidence to mark the five regrowth tests confirmed.
- NullReferenceException found in game routines (EconomyUI, CurrencyExchangeUI, GPButtonSteeringWheel and destruction of chip logs/rods), plus Fatal message from ISA RainCollector. No direct evidence Woodcutting caused them; do not claim absence of general game errors. No specific record of axe stuck in trunk located.
- Preserve 9/15 confirmations in 0.2.2 and 9/9 in 0.2.1. Axe collision issue remains. Only further diagnostics and approved setting recorded; no code change or new version at this stage.

### Complementary onboard firewood tests — player confirmation

- CONFIRMED: firewood generated aboard was consumed in stove.
- CONFIRMED: original lumber cargo disappeared after cutting.
- UNCONFIRMED: absence of duplication. Do not claim cargo or firewood can never duplicate after reload until specifically tested. Lack of confirmation is not evidence of duplication.
- Retain 9/15 confirmations in the main 0.2.2 checklist and 9/9 in 0.2.1; these are complementary confirmations. No new version created at this stage.
