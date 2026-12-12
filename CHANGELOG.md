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


### CV-044 — Classic smoke check (candidate)

I added a read-only PowerShell health check for the existing classic containers and port 5221. It reports only container status and HTTP status codes for the game and tracked portal assets; no credentials, SQL queries, writes, restart or backup operations. It requires SQL healthy, API running and expected HTTP responses. A Windows self-test checks positive and negative classifications. This is not evidence of save integrity or real gameplay. The remaster remains isolated and will be the final migration, never an intermediate dependency of Classic. AI-assisted implementation; actual Docker smoke test pending.


### Classic batch 01 — read-only diagnostics hardening

I grouped five operational improvements: (1) explicit no-redirect HTTP client, (2) only the local Account/Login redirect counts as a valid Game response, (3) validate CSS/JS MIME to reject HTML fallback pages, (4) check the generated compatible XML response, and (5) verify six essential original resource files inside the running API container. The Windows self-test covers these conditions and stopped services. This batch changes no gameplay, data, assets or runtime server code. I use AI-assisted implementation and require local Docker validation; a green CI is not proof of saved-game integrity. Batches target five to ten related changes per environment, with one CI gate before integration.


### Classic batch 02 — CV-045 missing 104px portraits

I audited the original archive and XML and found nine missing portrait paths across five item families (neighborhood 22 level 4, Area 51 visual levels 1/2/3/4/6, Louvre, Sydney Opera House, gumdrop factory). Their exact same-item and same-level 75×75 icons survive. I use explicit mappings, preserve original responses, exclude map art and resize to 104px with no-store provenance. Eleven regression cases. No gameplay, prices or level changes. I used AI assistance for analysis and implementation; actual appearance remains to be checked. Bridges remain in Lab. Expected 1009 tests plus Windows self-test.


### Classic batch 02 — tenth increment: bounded startup diagnostic

After my Docker rebuild, the original assets and SQL were present but all HTTP probes returned status 0 until the API completed startup. I added an optional `-StartupWaitSeconds 120` to the read-only Classic health script: retry only connection failures/503 for the Game probe with a bounded budget, then retain all strict redirect/MIME/assets checks. The default remains an immediate probe. 404, 429 and 500 are not silently retried. Added Windows self-test assertions. This completes the ten-change candidate with nine audited UI portraits; no save or economy changes. CI and the Lab visual verification are required before promoting. I used AI assistance.
