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


### Classic batch 02 — CV-045 missing 104px portraits

I audited the original archive and XML and found nine missing portrait paths across five item families (neighborhood 22 level 4, Area 51 visual levels 1/2/3/4/6, Louvre, Sydney Opera House, gumdrop factory). Their exact same-item and same-level 75×75 icons survive. I use explicit mappings, preserve original responses, exclude map art and resize to 104px with no-store provenance. Eleven regression cases. No gameplay, prices or level changes. I used AI assistance for analysis and implementation; actual appearance remains to be checked. Bridges remain in Lab. Expected 1009 tests plus Windows self-test.


### Classic batch 02 — tenth increment: bounded startup diagnostic

After my Docker rebuild, the original assets and SQL were present but all HTTP probes returned status 0 until the API completed startup. I added an optional `-StartupWaitSeconds 120` to the read-only Classic health script: retry only connection failures/503 for the Game probe with a bounded budget, then retain all strict redirect/MIME/assets checks. The default remains an immediate probe. 404, 429 and 500 are not silently retried. Added Windows self-test assertions. This completes the ten-change candidate with nine audited UI portraits; no save or economy changes. CI and the Lab visual verification are required before promoting. I used AI assistance.
