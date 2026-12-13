# My CityVille 2012 issue and validation tracker

Updated 2026-12-12. I maintain this restoration as Aaakua. I use AI assistance for selected code analysis, implementation, regression tests, translation and documentation; I review the evidence and decide what to release. AI assistance does not replace the original authors' work or real-client validation.

I distinguish automated CI, integration, real-client validation and complete acceptance. A green build is not evidence of full gameplay. This is the active register; the linked prior record preserves detailed iterations and test links.

| ID | Issue | Current evidence / decision |
| --- | --- | --- |
| CV-001 | Multi-upgrade cost validation | Integrated; keep historical batch charging until evidence supports a change |
| CV-002 | Pink quest icons | Partial automatic recovery; 1,388 references lacked candidates in the earlier audit |
| CV-003 | Equality District | Partial art recovery; macro geometry and quest chain need tests |
| CV-004 | National Park level 4 | Partial art; harvest/quest counter unresolved |
| CV-005 | q_roadside_attract_3 | Measurement/partner service missing; no fabricated measurements |
| CV-006 | q_factory_municipal_1 Show Me/Place | Missing native dialog XML; no fabricated dialogs |
| CV-007 | WonderCraft | Partial icon recovery; missing SWF, UI unresolved |
| CV-008 | Static orientation geometry | Integrated; real-client checks where needed |
| CV-009 | Invalid optional atlas | Integrated; IHDR, read failures, multi-atlas safeguards |
| CV-010 | Placement/collision | Research original exceptions |
| CV-011 | Upgrade crew/population | Research before economy changes |
| CV-012 | Quest expiry | Validate original client semantics |
| CV-013 | Coin/CV Cash purchase buttons | Pending; keep currencies |
| CV-014 | Seasonal labels | Historical evidence needed |
| CV-015 | Short/infinite harvest | Investigation only; no timer changes |
| CV-016 | FluorineFX warnings | 14 known warnings; separate AMF regression work |
| CV-017 | Dam, balloons, electric, alien, trees, train, water skyscraper | Partial assets; dam visual confirmed by owner, other cases remain |
| CV-018 | Glass factory and Downtown | Partial; validate wings, prerequisites and goals |
| CV-019 | Legacy CI | Integrated |
| CV-020 | Asset path/case | Partial recovery; original has priority |
| CV-021 | Extra Build after AtGate | Integrated; reject before energy spend |
| CV-022 | Duplicate upgrade aliases | Integrated; validate identity before charging |
| CV-023 | Storage loss/state and grouped snapshots | Lab only; static recovery and ordinary snapshots tested in CI; actual capacity, special classes, concurrency and round trips pending |
| CV-024 | Move quest recalculation | Integrated; load full scoped world |
| CV-025 | Icon fidelity | Integrated; preserve original bytes at correct dimensions |
| CV-026 | Invalid icon donor | Integrated; validate bytes and format |
| CV-027 | Recurring completed electric quest popup | Open; one-time reward/persistence tests do not prove native popup fixed |
| CV-028 | Collection icons | Integrated; 27 tokens + 20 variants; client check |
| CV-029 | Fox | Real-client confirmation |
| CV-030 | Marine skyscraper | Approximation only; six original icons, map sprites absent |
| CV-031 | Visual XML version | Integrated; content hash, no-store |
| CV-032 | Equality Villa | Integrated visual substitution; further checks |
| CV-033 | Local historical catalog | Integrated; no external runtime requests intended |
| CV-034 | WonderCraft candidate | Held; missing native SWF behavior |
| CV-035 | Portal dark theme | Integrated |
| CV-036 | European stadium | Real-client visual confirmation |
| CV-037 | Glass dance club | Integrated; client visual check |
| CV-038 | Area 51 / wedding | Integrated; client visual check |
| CV-039 | Initial tutorial, market, portal | Lab: manual D completed tutorial and persisted level 2; automatic workaround and banners need real-client verification; missing terrain and #1056 remain |
| CV-040 | Cinema, floating museum, Halloween park | Integrated; real-client visual check |
| CV-041 | Backup safety and theme mounts | Integrated |
| CV-042 | Ski visual overlays | Integrated, 998/998 |
| CV-043 | Upgraded bridge rails | Lab only; 1,033/1,033, real-client alignment and behavior required |
| HTML5-000 | Native read-only city view | Separate branch, 1,031/1,031; Docker/browser startup unverified |

Latest public CI: [Classic 998](https://github.com/Aaakua/CityVilleDotnet/actions/runs/49000837938), [Lab bridge candidate 1033](https://github.com/Aaakua/CityVilleDotnet/actions/runs/49003073404), [HTML5 phase 0 1031](https://github.com/Aaakua/CityVilleDotnet/actions/runs/49002975412). Windows PowerShell diagnostics passed on Lab and native branches. Known 14 compilation warnings, no failed/skipped tests in those runs. I need real-client validation for new sensitive changes before promotion.

[Full earlier engineering record](https://github.com/Aaakua/CityVilleDotnet/blob/1f8af04a7e103082fc631a0f971f96ec248e22d6/docs/BUG-TRACKER.md) (historical Spanish notes, preserved in Git; not the current status).


[Previous detailed branch record](https://github.com/Aaakua/CityVilleDotnet/blob/5fb1734556ed5c8f4560df02946eb4a6122934ac/docs/BUG-TRACKER.md) (archived historical notes).


### CV-023 — cross-world snapshot identity (candidate, 2026-12-12)

I found that the restoration guard checked only the active world's objects. A malformed historical row could reference an object still attached to a different world. I added read-only existence checks across all worlds and inventory aliases before reattaching the snapshot. I reject ambiguous ownership without moving or consuming anything; no historical data repair or schema change. Two SQL regression cases cover the same player's other world and another player's world. Concurrency and shared aliases still need further tests; no release until actual-client acceptance. Expected 1,035 tests plus Windows diagnostic. AI-assisted analysis and implementation; I keep the result in Lab.


### CV-023 — prevent state loss in quantity storage (candidate)

I added targeted loading of the selected object's crew, contents, slots, workers and supply resources before allowing a static quantity stack. The guard also checks known contract, construction target, upgrade, remodel, free-item and streak state. A quantity cannot represent those relationships or flags, so the candidate rejects the operation without destroying the object. Four new SQL regression cases cover stored contents, slots, free-item flag and contract. This is a safety restriction, not support for storing every special building. I still need original-client acceptance, complete state inventory, capacity and concurrency validation before promotion. No database migration or economy change. Expected 1,039 tests plus Windows diagnostics. AI-assisted implementation.


### Lab batch 01 — CV-023 storage preconditions

I grouped five changes before one CI gate: (1) reject missing, blank or oversized storage keys in both directions before loading data, (2) reject missing/deleted/construction objects before class resolution, (3) reject objects still containing stored children before changing inventory, (4) reject existing inventory aliases before detaching an object, (5) prevent quantity overflow using a long aggregate. Nine SQL regression cases verify rejected requests preserve map and inventory. I do not infer valid storage keys from item names, change capacity, repair historical rows or assert concurrency safety. Expected 1,048 automated tests plus Windows diagnostic. AI-assisted implementation; real-client acceptance remains mandatory.


### Lab batch 02 — five upgrade portraits

I matched five missing 104px portraits against surviving original same-level 75px icons: bridge levels 3 and 4, marriage bureau, honeymoon house and fish hatchery level 3. The first three appeared in the local diagnostic; the other two were identified in the original XML and archive. Explicit paths only, original responses first, map art excluded, never borrow a different bridge level. Seven regression cases, expected 1,055 automated tests. I use AI assistance for this implementation. No upgrade or quest behavior changes; real-client acceptance remains pending.


### Lab batch 03 — isolated validation of CV-045 portraits

I am testing nine already-audited Classic candidate portrait mappings (neighborhood level 4, Area 51 levels 1/2/3/4/6, Louvre, Sydney Opera House, gumdrop factory) in the isolated Flash Lab before promoting any change to the main game. I reused the exact same-item mappings and eleven regression cases with AI assistance, preserving original-first resolution, map-art exclusion and no-store provenance. The five Lab batch 02 mappings remain intact. No gameplay or database changes; candidate CI and real-client visual checks are required. I have not performed those local checks yet.


### Lab batch 04 — Whale Rescue UI (candidate, 2026-12-12)

I audited the local asset inventory: all six mother-whale atlases were absent in each of the three installations (18 missing checks). I added ten narrowly scoped UI recoveries: four 75px material icons using their own surviving 64px art, three mission portraits and three toaster portraits using explicitly marked same-event art. Original responses win; missing donors remain neutral and map atlases are excluded. The event portraits are approximations, not recovered originals. Fourteen regression cases; CI and real-client verification pending. I used AI assistance. I did not alter levels, gates, baby-whale requirements, resources, economy or quest progress. The six original animations remain missing; no unrelated whale replaces them.


### Lab batch 05 — 75% stall diagnostic (partial candidate)

I added a read-only local PowerShell diagnostic for the reported 75% stall. It captures container identity, SQL health, OOM/restart state, bounded recent log counters, gateway/login timing, SQL/invalid-building symptoms, resource MIME/provenance, CPU/memory and an optional structured report without raw log contents or query strings. Run after reproducing the stall: `powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\measure-lab-stall.ps1 -OutputDirectory D:\CityVille-Backups\Diagnostics`. This does not fix the stall or count as ten independent gameplay fixes. I used AI assistance; the Windows self-test checks classifications. Full CI and real local reproduction remain required.


### Lab batch 06 — visit aggregation hardening (partial candidate)

I inspected the actual ProcessVisitsBatch handler after the reported SQL timeouts. I replaced repeated linear identifier searches per object with dictionary lookups, retained flat-id priority and the -1 sentinel, and validate negative counts and checked per-id aggregation before querying or mutating the database. Nine regression cases cover aggregation, numeric aliases, invalid entries, overflow and lookup priority. This does not change customer requirements, harvest rules or the SQL query shape beyond materializing IDs as an array. It does not establish the root cause of SQL timeouts or the 75% stall; real-client verification is deferred. I used AI assistance. Full CI required.


### Lab batch 07 — Whale Rescue compatibility and weather interaction (candidate)

I changed the restoration policy for missing 2013-era art: prefer originals, then explicitly scoped same-family reconstructions. The surviving local baby-whale SW animation (30 frames of 68x48) can now generate the six missing mother atlases and missing baby orientation at request time, with frame-by-frame scaling/mirroring, bounded PNG decode, original priority, same-stage/spelling preference, no-store and explicit reconstructed-whale-atlas provenance. No image data is committed. All three mother states use provisional baby-derived motion; row-major order and original anchors still require a real Flash comparison. I also fixed the documented Whale Rescue build multigates: stages 1–6 recognize only their exact inventory keys and quantities; stage 7 counts four placed baby whales rather than consuming inventory; normal upgrades validate the sequential target and avoid the generic cash-only fallback. The separate paid-upgrade path remains unchanged. Added synthetic grid, middleware, gate and real database-handler tests. I found WeatherStationAssets.swf in the local inventory and a missing ConsumeWeatherItem service compared with the upstream reference, but cannot establish that this is the station's click RPC. Unimplemented WeatherService handlers now return an explicit InvalidData rather than an empty success; no invented weather rewards or service contract. The station dialog and rescue click still need real-client validation. I used AI assistance. CI required; do not promote to Classic before validation.


### validation-2012-lab-batch-08 — partial candidate

I found that OpenBusiness debited goods before checking whether the business was already open or awaiting harvest. I now return InvalidState before debit for those two states, with database tests checking tracked and persisted goods. Harvest returns InvalidState instead of an untyped exception for an unharvestable object; existing regression cases check gold and energy. These changes do not make invalid actions succeed, change payouts or prove that the park office's repeated harvest or 75% stall is solved. I used AI assistance.


I also restored the upstream-reference umbrella-help RPC WeatherService.ConsumeWeatherItem, adapting it to this branch's reward pipeline. It validates the named original NPC reward tables before mutation, requires an umbrella, consumes one, skips the default energy action pack and advances only matching giveWeatherItem tasks. Three SQL integration cases use synthetic definitions (no production rewards hard-coded). This is the rain-helper transaction, not proof of the weather station click/dialog contract. Forecast scheduling, other weather types, exact client validation and real asset availability remain unresolved. Reference: besuper/CityVilleDotnet commit 6232d94e537f5868e95b21fb33303b787f247099. I used AI assistance.


### validation-2012-lab-batch-09 — partial candidate

I hardened WorldObject.UpdateVisits against negative input, stored objects and overflow when adding a valid batch to persisted customer totals. Valid visit accumulation and the original readiness threshold remain unchanged; no new reward cap or harvest shortcut. Two regression cases verify rejected negative/overflow requests leave state unchanged and normal customer counts still close the business for harvest. The stored-object guard needs a dedicated regression and local reproduction. This does not establish the cause of the park office's infinite harvest. I used AI assistance.


### validation-2012-lab-batch-10 — partial candidate

I found that paid batch upgrades charged the first object's price without validating all selected objects. I now validate the configured nonnegative integer price of each upgrade, reject mixed prices, stored/deleted objects and oversized direct-handler requests before debit, and preserve the existing single charge for valid uniform batches. Mixed-price selections are rejected until the original client contract is verified, rather than inventing a new charging formula. Four new cases cover mixed prices, stored upgrades, oversized batches and stored businesses receiving map visits. I used AI assistance. Park office and station click reproduction are still pending.


### validation-2012-lab-batch-11 — validation update

I extended pre-debit business validation to stored, deleted and non-business objects without a supply-state mechanic. I also found a timed-harvest replay risk: a stale client enqueue timestamp could replant a short-cycle object in the past and permit a repeated collection. The candidate rejects positive raw enqueue timestamps at or before the current planted cycle for non-business/non-franchise timed harvests, before energy or rewards; no growth durations are changed. Three SQL regression cases cover ineligible openings and an 8.28-second synthetic municipal cycle, with a repeated timestamp rejected and a fresh collection accepted. Same-second enqueue ambiguity and actual park office behavior require local testing; this is not a verified park fix or full concurrent idempotency. I used AI assistance.


### validation-2012-lab-batch-12 — partial candidate

I added a preflight simulation before ConsumeInventoryGate mutates tracked inventory. It retains original ordering, remove-all and keep-on-complete semantics, rejects insufficient later or repeated keys before any debit. Four regression cases exercise failure and success. This does not establish full transaction idempotency or fix the original station/balloon dialog. I used AI assistance.


### validation-2012-lab-batch-13 — local runtime candidate

I moved the shared game layout from remote Bootstrap 4, Bootstrap Icons, Google Fonts and jQuery CDN resources to the tracked local Bootstrap 5.3.7 and Icons 1.13.1, adapting known navbar/dropdown/cheat collapse controls and font fallbacks. I added read-only mounts for those UI libraries and site.css to the existing Lab asset bind; SQL volumes, keys and saves are untouched. The emulator resolver also no longer falls back to a CDN. Four source-level regressions cover local references, files, mounts and missing-emulator behavior. Browser/menu/style regression and disconnected operation still need local validation; admin layout, imported avatars, optional external authentication and the Flash runtime's archived requests require separate review. I used AI assistance.


### validation-2012-lab-batch-14 — candidate

I restored the explicit pinned CDN contingency while keeping local UI and game services. I validated placement of nondeleted objects and positive construction stage definitions; rejected stored/deleted or inconsistent construction work and absent final definitions before spending energy; checked the final material gate before completing the site or granting expansions; rejected stored/deleted upgrades and deterministic self-targets; counted distinct active baby whales for rescue; restored the upstream power station show_energy_modifier flag on completion; excluded stored/deleted objects from energy modifiers and streak supply. Six new database/domain cases exercise invalid construction metadata, deleted placement, missing final materials, power flag and modifier totals. Synthetic fixtures are not original metadata. Existing imported saves with mismatched counters may be rejected and need separate repair, not automatic rewriting. No change to defined rewards or durations; actual dam and advanced-building interactions remain unverified. I used AI assistance.


### validation-2012-lab-batch-15 — candidate

Lab 14 CI failed at compile time on xUnit2031 (Assert.Single after Where); I corrected the assertion in both repositories. Lab 15 includes that correction and a bounded power-streak catch-up: the original strict elapsed boundary and configured cap/tier progression are retained, changing tiers processed individually and the constant tail applied arithmetically. Saturating arithmetic prevents modifier wraparound; malformed negative energy is clamped to zero. Seven new synthetic cases cover exact boundaries, capped reward tiers, ten years of simulated idle time and supply overflow. This does not prove the real dam's click/quest works. Actual local XML and client behavior still require validation. I used AI assistance.


### validation-2012-lab-batch-16 — candidate

I found a remaining inconsistency: stored infrastructure was excluded from the energy total but still counted in the quest snapshot helpers. Both snapshot helpers now exclude stored objects, and the direct supply quest recorder rejects stored/deleted objects. Two domain regressions verify mixed active/stored/deleted stations and a stored-only world. No change to reward thresholds or mission definitions; the real dam quest and Flash interaction still require local verification. I used AI assistance.


### validation-2012-lab-batch-17 — candidate

I found the normal upgrade RPC accepted negative cash costs and validated ordinary inventory consumption only after selecting a random upgrade. I moved the existing nonmutating material preflight before random target selection, preserved partner/whale checks and validated charged cash prices as nonnegative integers. Four SQL cases test negative/malformed prices, insufficient material and a successful material gate without cash charge. These synthetic cases do not prove the original balloon or Equality district dialog is restored. No change to valid prices, rewards, gate semantics or paid batch RPC. I used AI assistance.


### validation-2012-lab-batch-18 — candidate

I found Place could mutate tracked buildings, expansion grants and grindable overrides before checking purchase funds. The handler now preflights the actual coin price and balance before allocation/placement, while preserving inventory-based placement without purchase cost. Build now validates the configured energy cost as a nonnegative integer before advancing stages. Five synthetic integration cases cover negative bridge price, insufficient funds, inventory placement, negative and malformed construction energy cost. Original prices and durations remain unchanged; this is not a complete placement validator or a verified repair of the real glass factory, airport or bridge UI. I used AI assistance.


### validation-2012-lab-batch-19 — partial candidate

With AI assistance, I extended the CI-approved batch 18 with defensive paid-upgrade request validation. Null arrays, a null first group and duplicate IDs are rejected in validation; deterministic self-target upgrades are rejected before charging or rewarding. Seven new regression cases include a mixed batch and persisted cash/reward checks. The fixture is synthetic. Valid prices, requirements and the original upgrade contract are unchanged. Combined CI and real client validation remain required.


### Lab batch 20 — power quests and energy safety

With AI assistance, I found that StreakData loaded only the requested building and did not evaluate haveEnergyBonus before responding. I added filtered loading of active positive modifiers, targeted active quest refresh, exclusion of stored/deleted objects, preservation of completed/purchased progress and valid thresholds. Supply progress is still recorded only after accepted supply. I saturated aggregate energy and energy capacity at the integer limit and reused the game-item lookup per quest event. Three synthetic tests cover combined modifiers, preserved/purchased progress, malformed data and overflow. CI, SQL handler coverage and real-client mission evidence are still required; this does not establish that all electrical missions work.


### Lab batch 21 — power supply contract

With AI assistance, I validated missing/null/blank actions, malformed reward metadata before charging and negative consumable quantity. Three SQL handler cases use synthetic metadata to check successful supply, replay, insufficient goods and null action, with persisted balance, modifier and quest progress. This is not proof of the original SWF contract or all electrical quests.


### Lab batch 22 — collection and energy costs

With AI assistance, I protected Harvest against negative, malformed and overflowing energy costs before city mutation; a missing coordinate returns ForceReload. Debug reward formatting is now conditional on Debug logging. Four SQL cases, three check persisted state even after SaveChanges. This does not establish that the park office is fixed or change original costs.


### Lab batch 23 — commodity supply and construction

With AI assistance, I preflighted both commodity balances before debiting, rejected negative costs, included non-stored/non-deleted positive energy modifiers in construction, returned ForceReload for missing targets and avoided RemoveEnergy(0). Four SQL mixed-supply cases. Construction regeneration-specific and real-client validation remain pending.


### Lab 24 — Governor's Run and Theater (open investigation)

Reported: a voter described as a vampire remains Coming Soon, blocking the wonder; Theater also needs review. The screenshot shows three acts and nine voter groups. With AI assistance I found a concrete discrepancy between singular and plural manual quest RPCs: singular start omitted initial grants and level/population checks. Both now use StartQuest; malformed names are rejected and response shapes retained. Regression cases verify one-time grants and persistence. This does not establish that the voter uses this RPC and does not force-unlock quests. Local historical XML/SWF inspection is pending. Historical references: https://zynga-blog.blogspot.com/2011/10/guide-to-governors-run-act-3.html and https://fans-cityville-vip.blogspot.com/2011/11/info-cierre-de-campanas-electorales.html. Future batch target: 20 actual changes per track, excluding tests from fix counts.


### Lab 25 — black election news video

Reported: the presenter and Krunsch subtitle are visible but the video area is black. With AI assistance, I added explicit FLV/F4V/MP4/M4V/WebM/MOV/OGV MIME types, local case recovery, standard HTTP byte ranges and HEAD, and an honest no-store 404 for missing video without substituting another clip. Synthetic HTTP tests do not certify decoding or original file availability. The actual SWF media URL and both emulators still need verification. Saves are unchanged.


### Lab 26 — malformed quest metadata isolation

With AI assistance, I guarded coordinate parsing, slot lists, empty mastery/car lists and nonpositive energy thresholds. I preserve existing progress for invalid objectives and reuse the energy total within one evaluation. A synthetic fixture includes eight invalid tasks and one valid task. This does not establish that these definitions exist in the original campaign or replace vampire/theater gameplay tests.


### Lab 27 — direct 2012 archive audit

With AI assistance I verified 32 GovernorSaga quests in nine groups. Vlad/vampire quest 3 erroneously points to student_4; vampire_4 names vampire_3 as its parent. I normalized only that edge in memory and served identical quest bytes to client and server. On login, a missing fourth quest resumes only if its first three quests are completed and requirements are met, without replaying rewards or deleting student_4. Wonder delivery and initial voter activation remain unverified. The municipal theater has four surviving atlases: SE/SW signs 176x90 (four 88x45 cells); SE/SW spotlights 1236x650 (thirty 206x130 cells). I adjusted visual geometry and spotlight playback to 18 fps to preserve the original 15-frame/9 fps cycle duration; exact original paths have priority and gameplay is unchanged. The distinct amphitheater has a June 11–14, 2012 sunset and missing atlases; selective restoration remains pending. No recognized video extensions or FLV/MP4 signatures among extensionless entries; 247 parseable SWFs show no DefineVideoStream/VideoFrame tags, two mislabeled SWFs are JPEG. This does not exclude other embedded media or external streaming. No original assets uploaded. CI and client validation pending.


### Lab 28 — archive atlases and amphitheater

With AI assistance I added six audited atlas routes (lumberjack, two ski hill layers, two soccer stadium layers and bird sanctuary). Declared frame count, FPS and geometry are retained; full animation equivalence is not claimed. The base stage-3/4 amphitheater definitions have 30 state/orientation/contract variants with no surviving original layers; I use the surviving 319x227 stage-3 upgrade composite as a static substitute only when all original layers are missing. Contracts and progression are unchanged. Stages 1/2 and historical sunset remain open. CI and Flash validation pending.


### Lab 29 — Fortune Island

Reported: all five purchased material counters show 10/10 but Finish has no visible effect. Original XML declares macro_keys_dubai, pre_upgrade (five materials x10, unit price 4), ExplodableMacroObjectMechanic and macro_dubai_rect with seven children. I preserved the declared macro_fishing_rect prefix. With AI assistance I guarded capped inventory purchases and price overflow; preflighted rectangle definitions, temporary IDs, parent state and gate balance before consumption. Synthetic SQL tests use original names and offsets. The exact client blockage is not yet confirmed. The scaffold and component textures are absent; SW/SE composites survive, but I did not assign the full island to all seven objects because that would overlap art and risk breaking clicks. CI and client testing remain pending.


### Lab 30 — safe rectangle transformations

With AI assistance I audited 49 referenced explode/macroObject rectangles in the ZIP; declared IDs are unique and child definitions exist. Both RPCs share preflight for parent state, child definitions, construction metadata, coordinate and ID-counter overflow, and duplicate temporary IDs, preserving the -1 sentinel and partial maps. Explode checks inventory before consumption. Non-inventory gates and art are unchanged. Synthetic tests and client validation pending.


### Lab 31 — shared archive recovery

With AI assistance I selectively ported the 24 audited routes and tests from Classic 21, which passed before and after integration. Lab media and atlas handling are preserved; no whole-branch merge or save changes. CI and client verification pending.


### Lab 32 — harvest and quest progress

With AI assistance I corrected harvest quest refresh: when active quests exist, I load all world objects and quest history before evaluation. A stale construction position returns ForceReload without material consumption. Synthetic SQL regressions. This does not establish that energy or vampire quests work in the client; not all object navigations are loaded and full-query cost is not yet optimized.


### Lab 33 — quest objective isolation

With AI assistance I guarded quest evaluation against missing class/name/keyword/capture context and invalid or timed-out regular expressions. Existing progress is preserved and unrelated objectives continue; no artificial completion. Mixed synthetic regression. I also ported 63 routes and tests from Classic 23, approved before and after integration; these are not independent new repairs. CI and client validation pending.

Lab 33 follow-up: CI found a domain regression expecting an exception for an unknown item. I replaced that expectation with preserved progress and a subsequent valid action. Finish checks positive client ID against the coordinate and includes full quest history; omitted IDs retain existing behavior. Added a material preservation regression. CI pending.


### Lab 34 — construction and upgrade compatibility

With AI assistance I fixed a possible Lab 33 regression: Finish accepts a valid temporary ID for the same building as well as its permanent ID, while rejecting stale IDs. UpgradeBuilding returns controlled errors for stale coordinates, missing item definitions and terminal upgrades. Both upgrade routes preflight Business target commodityReq before payment. SQL regressions; not a client certification or comprehensive upgrade-gate implementation. CI pending.
