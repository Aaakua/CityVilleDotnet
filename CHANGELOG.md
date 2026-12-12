# My CityVille 2012 changelog

I maintain this restoration as Aaakua. I use AI assistance for selected code analysis, implementation, regression tests, translation and documentation; I review the evidence and decide what to release. AI assistance does not replace the original authors' work or real-client validation.

I separate integrated code from lab-only candidates and real-client confirmations. The full earlier chronological record is linked below.

## 2026-12-12

- Classic CV-040: selectively omit unrecoverable optional layers from cinema, floating museum and Halloween park, preserving exact original bases. 990 tests passed.
- CV-041: exclude database backups from Git and Docker, mount tracked portal theme files. Integrated after CI.
- CV-042: ski slopes — 40 missing layer references; preserve original bases, eight regression cases. 998 tests passed after integration ([CI](https://github.com/Aaakua/CityVilleDotnet/actions/runs/49000837938)).
- CV-039 (Lab only): missing WildernessClientData2.txt causes repeated load failures. I verified the native Intro guide waits for wilderness before Welcome; the experiment omits just that wait. A real test completed the original tutorial, saved the state and reloaded at level 2. The automatic missing-file selection, raw XML diagnostic fix and two neutral market panels are integrated into Lab; the automatic path still needs real-client validation. No terrain is invented.
- CV-043 (Lab only): matched level-1 day/night bridge art if both upgraded rails are missing; logical level unchanged. 1,033 automated tests passed; keep out of classic until visual/gameplay verification.
- HTML5 phase 0: separate native branch, read-only authenticated JSON and schematic Canvas viewer. 1,031 tests plus Windows diagnostic passed; no claim of playable remaster.
- Public documentation: I reorganized the active guides in English, preserving previous engineering records through immutable Git links and original credits. I disclose AI assistance.

## 2026-12-11

- CV-023: storage candidate progressed through 987, 990, 992, 996 and 1,000 tests; still Lab only.
- CV-027: electric quest popup investigation; persisted completion and one-time reward tests, but popup not resolved.
- CV-028/029: collections and fox; fox confirmed in game.
- CV-030/032: marine skyscraper and Equality Villa visual approximations; missing original art documented.
- CV-031: version visual XML by content hash.
- CV-033: local historical catalog, 956 tests.
- CV-034: WonderCraft candidate held, 960 tests.
- CV-035: portal theme, 962 tests.
- CV-036/037/038: stadium, glass dance club, Area 51 and wedding optional overlays; 968, 975 and 982 tests respectively. Stadium later confirmed in real play.

## 2026-12-10

- CV-001–009: improve validation and asset recovery, preserve originals; 883 → 902 → 909 tests.
- CV-021/022: construction stages and duplicate upgrade aliases, 911.
- CV-024: complete world for Move quest counters, 912.
- CV-025/026: original icon bytes and valid PNG donor checks, 914 → 916.
- I retain upstream credits, GPL and the original resource archive; no proprietary assets or private save data published.

[Full earlier engineering record](https://github.com/Aaakua/CityVilleDotnet/blob/1f8af04a7e103082fc631a0f971f96ec248e22d6/CHANGELOG.md) (historical Spanish notes, preserved in Git; not the current status).


[Previous detailed branch record](https://github.com/Aaakua/CityVilleDotnet/blob/5fb1734556ed5c8f4560df02946eb4a6122934ac/CHANGELOG.md) (archived historical notes).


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


### Lab batch 07 — Whale Rescue compatibility and weather interaction (candidate)

I changed the restoration policy for missing 2013-era art: prefer originals, then explicitly scoped same-family reconstructions. The surviving local baby-whale SW animation (30 frames of 68x48) can now generate the six missing mother atlases and missing baby orientation at request time, with frame-by-frame scaling/mirroring, bounded PNG decode, original priority, same-stage/spelling preference, no-store and explicit reconstructed-whale-atlas provenance. No image data is committed. All three mother states use provisional baby-derived motion; row-major order and original anchors still require a real Flash comparison. I also fixed the documented Whale Rescue build multigates: stages 1–6 recognize only their exact inventory keys and quantities; stage 7 counts four placed baby whales rather than consuming inventory; normal upgrades validate the sequential target and avoid the generic cash-only fallback. The separate paid-upgrade path remains unchanged. Added synthetic grid, middleware, gate and real database-handler tests. I found WeatherStationAssets.swf in the local inventory and a missing ConsumeWeatherItem service compared with the upstream reference, but cannot establish that this is the station's click RPC. Unimplemented WeatherService handlers now return an explicit InvalidData rather than an empty success; no invented weather rewards or service contract. The station dialog and rescue click still need real-client validation. I used AI assistance. CI required; do not promote to Classic before validation.
