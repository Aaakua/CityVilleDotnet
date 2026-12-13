# My CityVille 2012 HTML5 remaster roadmap

I maintain this restoration as Aaakua. I use AI assistance for selected code analysis, implementation, regression tests, translation and documentation; I review the evidence and decide what to release. AI assistance does not replace the original authors' work or real-client validation.

My final goal is to remove Flash, Ruffle and SWF2ES from the running game client, not just replace one emulator with another. I want the same 2012 game, Samantha, city, mechanics, economy, users, inventory and progress. The original client remains my behavioral reference during the transition.

| Environment | Branch | Role |
| --- | --- | --- |
| Classic :5221 | 2012 | Stable Flash-era client |
| Lab :5222 | validation-2012-storage-static-recovery | Delicate mechanics, severe visual defects, real-client verification |
| Native :5223 | remaster-2012-html5 | Isolated HTML5 engine development |

I keep separate databases, keys, cookies, project names and local asset directories. I promote only the verified change, not the whole experimental branch.

## Current milestone (2026-12-12)

Phase 0 is implemented on the [native branch](https://github.com/Aaakua/CityVilleDotnet/tree/remaster-2012-html5): authenticated read-only JSON snapshot, Canvas 2D isometric markers, camera, zoom, object inspection and a separate Docker configuration. [CI](https://github.com/Aaakua/CityVilleDotnet/actions/runs/49002975412) passed 1,019 .NET and 12 Node tests, plus Windows PowerShell diagnostics. This is a schematic viewer, not a playable remaster. Docker/browser startup, accurate projection metrics, actual sprites, write actions and gameplay parity remain unverified. The server still needs the original resource pack at startup. The native page itself uses no Flash emulator.

## Delivery stages

1. Inventory original XML, assets and client contracts: item classes, states, orientation, offsets, atlas metadata, dialogs and tutorial sequences. Compare a real legacy city to the native projection.
2. Render original terrain, streets, buildings and animations; verify sprite geometry, depth, footprints, hit testing and camera performance. Mark missing or reconstructed art honestly.
3. Expose authenticated JSON commands using the same server-side rules and transaction boundaries. Test authorization, idempotency, concurrency, costs, rewards, collision exceptions, building, rotation, movement, harvest, storage and expansion. Never trust client-calculated balances.
4. Recreate the 2012 interface and flows: Samantha, tutorial, quests, shop, collections, inventory, neighbors, trains, Downtown, districts, factories, airport and special events. Use Lab to validate sensitive legacy behavior first.
5. Prove parity and save compatibility with new accounts and isolated copies of existing cities. Test reconnects, performance, localization, accessibility, backup/restore and rollback.
6. Retire runtime Flash dependencies only after functional and visual acceptance. Keep the old client available as a historical reference, not a production requirement.

I will not publish an invented completion percentage or call automated tests proof of complete gameplay. No original assets are included in this repository.

## Run the native prototype

```powershell
Set-Location D:\
git clone -b remaster-2012-html5 https://github.com/Aaakua/CityVilleDotnet.git CityVille2012-Html5
Set-Location D:\CityVille2012-Html5
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\start-local-html5.ps1 -AssetSource D:\CityVille2012\wwwroot
```

I use a new test account at http://localhost:5223/Account/Register, then open http://localhost:5223/Native. The legacy /Game page is available in this isolated environment for a reference tutorial and city creation. It is not the native renderer. The setup uses a distinct CityVilleHtml5 DB and .env, named volumes and cookie; never copy a real save yet. Docker and browser smoke tests remain outstanding.


## HTML5 phase 1A — visual metadata inspection (candidate)

I added a lazy catalog from the same generated visual XML snapshot used by the legacy client. It preserves raw item inheritance references, footprint fields, group states/directions, layer order, offsets, hot spots and atlas metadata. The authenticated city snapshot includes only entries for its own visible object IDs. Paths are restricted to relative local PNGs; metadata does not prove file availability. The native inspector exposes these details without drawing guessed sprites or modifying saves. This does not resolve inheritance, theme overrides, state/direction transforms or actual sprite rendering yet. Two catalog regressions and expanded stored-object exclusion assertion; pending CI and browser validation. The native client remains read-only.


## HTML5 phase 1B — native PNG and atlas inspector (candidate)

I added an on-demand preview for local PNG paths from the visual catalog, using browser image decoding and Canvas 2D. It rejects non-local paths, redirects, non-PNG responses and marked substitutes other than case recovery; the preview reports dimensions and provenance header. For AnimatedBitmap it validates atlas cell divisibility and declared capacity and shows a first-frame crop with provisional row-major coordinates. I preserve the original aspect ratio and release decoded image resources. Four Node regression cases. This is a resource inspection tool, not in-world sprite composition or verified legacy animation order. The native client remains read-only and isolated; only after full parity and save migration acceptance will it replace Flash in the main game. Browser and Docker validation pending. AI-assisted code and documentation.


## HTML5 phase 1C — orientation-adjusted object footprints (candidate)

I use the existing domain GetSize rule on the original functional item definition for each visible object, rather than guessing its footprint from texture dimensions. The snapshot carries nullable orientation-adjusted sizes; unknown or invalid sizes retain the marker fallback. The Canvas viewer draws projected footprint polygons and uses inverse projection for picking, including elevated objects and camera zoom. The world-coordinate corner assumption and depth ordering remain provisional and must be compared with the original client. This is not placement validation or sprite composition. One .NET regression and two Node tests; expected 1,040 tests plus Windows diagnostic. AI-assisted implementation. The native branch remains isolated and read-only until final parity.


## Remaster batch 01 — state, camera and asset preflight

I grouped five related changes: (1) effective item names use the domain GetItemName rule, with original and effective catalog entries; (2) preserve contract, target and raw construction stage/state in the snapshot; (3) use the original wire state descriptions instead of enum casing; (4) fit the camera to map edges and visible footprints, retaining camera on refresh; (5) preflight PNG signature/IHDR dimensions before decoding to avoid excessive allocations. One .NET and two Node regression cases; expected 1,043 automated tests plus Windows diagnostic. This remains a schematic read-only viewer, not construction or rendered sprite parity. AI-assisted implementation. The remaster is the final migration only.

### Static SWF evidence extraction

I tested a separate local Python extractor against the original resource archive: 249 .swf paths, 247 parseable SWFs (FWS/CWS/ZWS supported), two JPEG-signature files excluded. Parsed 6,157 timelines, 21,996 placement/removal/label events and 8,056 symbol name records (counts include duplicate archive paths); 115 files have trailing compressed-stream metadata warnings. The JSON records SHA-256, FPS, stage twips, declared/observed frames, nested sprites, symbol/class bindings, affine transforms, color transforms, depth and ABC hashes. This is static evidence, not a full SWF renderer or ActionScript decompiler. Filters, masks, sound, vector geometry and scripted animation require further analysis. I keep generated metadata and original art local, never publish proprietary resource packs. The standalone utility and handoff prompt are delivered separately; this repo records the method, not the extracted archive.


## Remaster batch 02 — static SWF timeline playback

I grouped five increments: validate extracted JSON and timeline identities; frame clock with loop/clamp; depth-ordered display list with placement, moves, replacement and removal; preserve affine matrices, color transforms, masks, labels and unsupported-tail warnings; local HTML5 metadata inspector with selection, seek and pause/play. Five Node regression cases. I inspected the actual tutorialArrow.swf metadata: 60 FPS, 60 root frames, symbol 2 at depth 1 moves between x=3.95 and 20.95 pixels at y=3.1 and returns to 20.95 at the final frame. I used AI-assisted analysis and implementation. No original extracted metadata is published; the file picker reads JSON locally without uploading. This is a static display-list inspector, not a vector renderer, nested-timeline compositor or ActionScript runtime. Expected 1,048 automated tests plus Windows diagnostic. Browser and Docker validation remain pending. The remaster is isolated until final parity.


## Remaster batch 03 — camera and responsiveness (candidate)

I responded to a real local screenshot where the city was clipped by distant infrastructure. My ten changes are: remove the forced minimum fit zoom; allow manual zoom below the old floor; bound padding on small viewports; compute bounds without variadic argument limits; focus on positive-area map rectangles; offer a separate full-world view; preserve viewport center on resize and skip identical backing-store allocation; coalesce redraws into animation frames; cache projected footprints per snapshot; cancel superseded snapshot/PNG requests with explicit timeouts. Five new Node regressions cover the pure geometry. I used AI-assisted implementation. The PNG/snapshot cancellation and browser camera still need real-client testing. This does not render original sprites, change population data, or modify saved games. CI pending; do not promote before validation.


## Remaster batch 04 — opt-in static PNG map overlay (candidate)

I added an optional original PNG overlay, disabled by default, for simple roads, sidewalks, residences, businesses and decorations. Ten implementation increments: class/state eligibility; direct effective-item metadata; ordinary rotation matching; unambiguous single-layer selection; exclusion of atlas/portrait paths; original PNG provenance and MIME checks; bounded streamed download and dimensions; deduplicated cache with three concurrent loads and a decoded pixel budget; approximate aspect-preserving bottom-center placement; reset/cancel/dispose lifecycle with schematic fallback. Six new Node regression cases cover the pure selection, placement and provenance rules. SW/SE and anchoring are provisional, not established Flash parity. Browser runtime and actual available sprite coverage still require local verification. I used AI-assisted implementation; no saved data, economy or gameplay writes.


## Remaster batch 05 — atlas inspector playback (candidate)

I added ten inspector increments: a bounded elapsed-time clock; loop from the selected frame; play/pause; manual seek; a visible frame counter; selectable 6/12/24 FPS; pause in hidden tabs or collapsed details; single active bitmap ownership with cleanup on selection and page exit; a 4096-frame playback ceiling; and streamed PNG download limits with strict original-response MIME/provenance. Five Node regression cases cover the clock and its bounds. Frame order and preview FPS are provisional, not verified Flash timing or map animation. I used AI assistance. Real-browser validation is deferred; full CI required. No gameplay or saved data writes.


### validation-2012-html5-batch-06 — partial candidate

I added support for a unique shared ALL-direction static group with exact orientation priority, actual decoded-sprite viewport overlap (tall buildings may extend beyond their footprints), and bounded nearby prefetch. Four Node cases cover shared groups, tall sprites, bounds and invalid geometry. Very distant uncached tall art can still be missed until approached. Browser comparison remains pending; no gameplay writes. I used AI assistance.


### validation-2012-html5-batch-07 — partial candidate

I fixed an identified cache lifetime defect: the first 48 unique sprite paths could permanently occupy all slots until a full reset. Demand now follows the viewport, deduplicates paths, selects nearest candidates deterministically, evicts out-of-demand bitmaps, aborts requests and discards late results. The original 48-path, 8-million-pixel and three-request limits remain. Three pure Node regressions cover demand selection; real browser lifecycle and memory tests remain pending. A failed pixel-budget load can remain schematic until demand changes or reload. I used AI assistance. No gameplay writes.


### validation-2012-html5-batch-08 — partial candidate

I implemented optional on-map playback of simple original single-layer AnimatedBitmap atlases for static decorations and rainbow decorations with matching orientation. The frame grid and source are validated, each frame is cropped, and the shared sprite cache retains its existing bounds. The 6 FPS diagnostic clock pauses in hidden tabs and skips cache-demand recomputation on animation-only redraws. Four new Node regressions cover eligible metadata, exclusions, malformed grids and frame cropping/wrapping. This is not original Flash timing/anchoring; complex layers, reconstructed atlas provenance and real-browser performance still need validation. No gameplay writes. I used AI assistance.


### validation-2012-html5-batch-09 — validation update

I corrected pointer release handling to use the final displacement even without a final move event, retain the drag threshold after crossing it, avoid unnecessary reverse-array allocation for object picking, and handle capture loss/cancel for the matching pointer. I also abort stale snapshot requests on pagehide and restore the optional sprite/animation controls after back-forward cache restoration. Four Node regressions exercise drag and picking geometry. Browser event lifecycle still requires local testing; no gameplay writes. I used AI assistance.


### validation-2012-html5-batch-10 — partial candidate

I preserved unambiguous selection across snapshot refresh and normalized incomplete optional visual catalog data. Invalid layer/group structures remain schematic rather than silently dropping a layer and pretending the sprite is complete. Three Node regressions cover valid order, malformed structures and missing/duplicate selection IDs. Real-browser refresh still needs verification; no gameplay writes. I used AI assistance.


### validation-2012-html5-batch-11 — local runtime candidate

I enforced a same-origin Content Security Policy on the native page (local scripts/styles/fonts/connections, no embedded objects or base override, local form actions), no-referrer and explicit same-origin snapshot routing without redirects. Two source-level tests check the policy, local markup and snapshot path. Browser enforcement and disconnected playback still need real validation. No saves are written. I used AI assistance.


### validation-2012-html5-batch-12 — candidate

I exposed saved finishedBuilds and requiredStages in the authenticated read-only snapshot and added construction progress, explicit invalid-counter display and an independent inspector even when visual metadata is missing. A completed progress bar denotes completed work, not material-gate success. Three Node cases and one .NET test cover progress, invalid metadata and nonmutation. Native HTML5 remains same-origin and independent of the Flash CDN contingency; no new write actions. I used AI assistance.


### validation-2012-html5-batch-13 — candidate

I exposed persisted streak length, energy modifier, activation and inactivity timestamps in the authenticated read-only native snapshot. The inspector displays recorded infrastructure state even if artwork is missing, and explicitly marks inconsistent data; it does not infer live timer expiry or enable supply actions. Two Node tests and one .NET test cover saved state, invalid values and nonmutation. I used AI assistance.


### validation-2012-html5-batch-14 — candidate

I added a local read-only building navigator: case-insensitive multi-term search across IDs, class, item/effective/target names; independent construction and infrastructure filters; sorted results capped at 200 with total and refinement notice; globally ambiguous IDs excluded; retained result when possible; camera focus on a selected footprint or point; inspector reuse without writes. Four pure Node regressions cover search, filters, limits, duplicates and projection. Browser interaction and real city performance remain unverified. I used AI assistance.


### validation-2012-html5-batch-15 — candidate

I added direct XML gate metadata (ordered gate kinds, keys, amounts, viral and consumption attributes) and declared upgrade target/price to the native catalog. Snapshot includes the construction target's direct metadata; inspector displays it separately from the current construction site. Composite references remain references; missing or malformed amounts are not guessed. Two .NET and two Node tests cover raw extraction/display. This is not an eligibility engine, does not resolve inherited gates or nested validators, does not expose player inventory or enable write actions. Browser verification pending. I used AI assistance.


### validation-2012-html5-batch-16 — candidate

I added read-only material counts for the authenticated player's exact inventory keys referenced by direct gate metadata of visible objects and construction targets. Only un-stored inventory is counted; irrelevant items, crew and composite reference names are excluded unless independently referenced as real material keys. Missing stock is zero; malformed negative or duplicate client entries remain unknown. The inspector shows recorded quantities without claiming all gates are satisfied, reserving items, or writing saves. Two .NET and two Node regressions cover scoped counts, malformed quantities and gate distinctions. Inherited and nested conditions and real browser performance still require validation. I used AI assistance.


### HTML5 batch 18 — prototype performance

With AI assistance, I cached terrain projection and searchable metadata per snapshot, clipped off-screen terrain with a stroke margin, bounded materialized search results, reused a number formatter, removed per-tick sprite-plan array copies and avoided redundant footprint projection during picking. Four Node tests cover clipping, camera scaling, search and fallback picking. No original art, projection, rules or saves changed; real-browser benchmarks remain pending.


### HTML5 batch 19 — prototype diagnostics

With AI assistance, I added a saved-city summary for construction gates, invalid counters, infrastructure states and valid recorded modifiers, excluding ambiguous IDs. I added a navigator filter for inconsistent states and reused the material index per snapshot. Three Node tests; this does not calculate live readiness, eligibility or modify saves. Real-browser validation is pending.


### HTML5 batch 20 — incremental metadata playback

With AI assistance, I retained an event cursor for forward playback, rebuilt on rewind/loop and returned independent samples. I bounded DOM output to 250 visible layers and 100 recent labels with counts, skipped parsing superseded files, and paused hidden playback. Four Node regression cases. This does not render SWF geometry or execute ActionScript or modify saves. Real performance measurement remains pending.


### HTML5 batch 21 — declared evolution paths

With AI assistance, I added authenticated read-only lookup of explicit upgrade targets for saved buildings, starting from the saved item. I bounded chains to 32 steps and reported cycles and missing targets, retained raw prices and exposed the path in the inspector. Four synthetic cases include a 20-level chain. This does not infer absolute level, eligibility, random or inherited upgrades.


### HTML5 batch 22 — campaign and theater diagnostics

With AI assistance, I added authenticated read-only inspection of related quest definitions and saved status (up to 256), tasks, progress, purchased counters, level/population gates, experiments, missing sequels and ambiguous rows. Three synthetic tests. No availability inference or wonder unlocks. The exact reported vampire voter's ID is still unknown; local XML and client testing are required.


### HTML5 batch 23 — local media diagnostics

With AI assistance, I added FLV/SWF/ISO BMFF/EBML/Ogg header inspection, a 128 MiB cap, voluntary local blob playback, codec error messages and cleanup on file changes/page exit. No Flash execution, uploads or SWF cutscene replacement; header detection does not certify codecs. Synthetic Node tests.


### HTML5 batch 24 — original Governor campaign

With AI assistance I implemented a GovernorSaga catalog from XML, with three acts and nine groups in the audited archive, declared rewards, saved quest counts, invalid-group and sequel diagnostics. Definitions are cached per process. No other player data, eligibility inference or reward granting. Synthetic tests; CI and browser validation remain pending.


### HTML5 batch 25 — original catalog and island macro groups

With AI assistance I audited the archive XML: 9,553 items, 1,455 derivesFrom declarations, 532 phase groups and 6,998 FPS layers. The catalog preserves derivation, phase, hotspots, layer type, asset roles and FPS. The inspector supports whole-decimal geometry and declared rates between 0.5 and 60. The map does not infer phase states. I exposed original macro layouts and own saved groups, with a local preview of the surviving Fortune Island SW composite, without inferring construction state or duplicating the sprite across its children. This is not full layer rendering or write access. CI and browser validation remain pending.


### HTML5 batch 26 — atlas clocks and repeated macro declarations

With AI assistance I verified 27 macro items with rectangles; 17 repeat identical rectangle/prefix/gate across modes and two differ (district and equality). I deduplicate only equivalent declarations; conflicting layouts remain unresolved. Opt-in map playback uses valid declared FPS, six FPS fallback, and a maximum 24 Hz sample rate (fast atlases may skip frames). Audited original aliases are accepted by provenance, not generic substitutions. No city writes. CI and browser validation pending.


### HTML5 batch 27 — shared original archive routes

With AI assistance I ported only the 24 routes and tests from CI-approved Classic 21, allowing the native client to receive the same relocated original PNGs with audited provenance. No proprietary assets, saves or whole-branch merge. CI and browser validation pending.


### HTML5 batch 28 — layered composition

With AI assistance I audited archive groups: 1,771 have two to eight surviving layers under an initial filter, not all supported by the renderer. I added explicit compatible-group preview using XML order, offsets, cells and FPS; up to eight layers, excludes shaders and unresolved anchors, bounds bytes and pixels, pauses and releases bitmaps. It does not reproduce Flash anchors or change the map or saves. Node regressions and browser validation pending.


### HTML5 batch 29 — on-demand animation redraw

With AI assistance I changed animation sampling to compare rendered visible atlas cells and request redraw only when a cell changes, rather than scanning all sprite plans each tick. Slow, static and one-frame atlas regressions. Actual FPS has not been measured. I also ported 63 routes and tests previously approved in Classic 23, without proprietary assets. CI and browser validation pending.


### HTML5 batch 30 — canvas budget

With AI assistance I bounded the map canvas to eight million pixels and 8192 per side, adjusting render scale without changing CSS coordinates or camera. Sprite decodes that finish after their timeout are discarded. Synthetic large-screen and invalid-input tests. Actual performance remains unmeasured; CI pending.
