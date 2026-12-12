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


[Previous detailed branch record](https://github.com/Aaakua/CityVilleDotnet/blob/b578c78607694663d0c164dd37146d282ab6a603/CHANGELOG.md) (archived historical notes).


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
