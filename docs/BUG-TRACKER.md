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


### validation-2012-classic-batch-05 — partial candidate

I found two unbounded metadata traversals: upgrade chains and item derivation. I replaced recursive derivation with iterative traversal and added cycle rejection to both, preserving valid chains and missing-parent behavior. Seven synthetic regression cases cover normal paths, missing targets, self/multi-node cycles and deep ancestry. These safeguards do not establish that a particular existing building has a cycle; they address a code-level risk of a frozen request or stack overflow. I used AI assistance. Candidate remains outside stable Classic.


### validation-2012-classic-batch-06 — partial candidate

I hardened the conversion of queued AMF timestamps against integer overflow while preserving the original 60-second queue window. Ten regression cases cover null, negative, zero, future, stale, boundary and overflowing timestamps. This is a shared timer safeguard, not a verified fix for the park office's repeated collection. I used AI assistance. The candidate also includes the previously CI-approved batch 05 cycle checks; stable Classic remains unchanged.


### validation-2012-classic-batch-06 — validation update

CI caught two xUnit theory argument type mismatches: Int32 literals could not bind to nullable Int64. I corrected both literals to Int64 and retained the failed run as evidence. No stable promotion; rerun required.


### validation-2012-classic-batch-07 — partial candidate

I found recursive composite gate traversal could hang or overflow on malformed circular references. I replaced it with iterative active-path cycle detection, preserving leaf order, repeated shared children and existing gate type rules. Six synthetic cases test self/multi-node cycles, recipe override cycles, missing and shared children. No confirmed cycle in an actual building; candidate only. I used AI assistance.


### validation-2012-classic-batch-08 — local runtime candidate

I removed the SWF2ES CDN fallback, including the former engine=cdn override. The game now resolves only the local emulator file and exposes a visible error with an explicit local Ruffle option when initialization fails. Two static regression checks verify resolver and error markup. This is a candidate; it does not yet remove the shared portal CDN dependencies or certify Ruffle/archived SWF networking. I used AI assistance.


### validation-2012-classic-batch-09 — candidate

I restored an explicit per-request CDN contingency for SWF2ES 0.1.51 and Ruffle 0.7.1 while retaining local execution as the default, visible startup failure, four selectable modes and visible external-code notice. No automatic CDN fallback or changes to saved data. Pinned versions are documented upstream, not verified on the actual CityVille client; remote executable code has the page's privileges and requires trust, and Ruffle archived network requests remain to be audited. I used AI assistance.


### validation-2012-classic-batch-10 — candidate

I consolidated the earlier RAD safeguard into the cumulative Classic candidate: exact/case-recovered originals retain priority, missing interactive modules return a labeled 404 with no-store instead of an unrelated default SWF. Three regression cases include the documented WonderCrafting path, a synthetic weather path and original priority. This does not reconstruct either dialog or verify real client error handling. Local engines remain default; pinned CDN contingency remains available. I used AI assistance.


### validation-2012-classic-batch-11 — candidate

I consolidated the nine exact 104px same-object portrait recoveries previously tested in Classic batch 02 into the cumulative candidate (neighborhood level 4, Area 51 levels 1/2/3/4/6, Louvre, Sydney Opera and gumdrop factory). Eleven regression cases cover same-object dimensions, original priority and map-art exclusion. These are previously implemented repairs, not nine newly discovered defects; no missing map sprite or building interaction is claimed fixed. I used AI assistance.


### validation-2012-classic-batch-12 — candidate

I bounded recovered UI portrait reads to a single snapshot of at most 8 MiB and rejected PNG dimensions exceeding 8192 pixels on either axis or eight million pixels overall before decode. A truncated or growing donor is rejected rather than allocating beyond the budget. Three regression cases cover oversized file and header dimensions. Exact originals served by static middleware are unaffected; this safeguard only applies to recovered UI thumbnails, not all assets or total process memory. I used AI assistance.


### validation-2012-classic-batch-13 — candidate

I corrected emulator failure visibility for both early and late script-load failures and layered the error and CDN contingency notices above the mobile game canvas. Local remains default, pinned CDN choices remain voluntary, and no gameplay data or runtime settings changed. Two static regression checks cover the event timing and CSS layering; real mobile browser layout remains unverified. I used AI assistance.


### Classic batch 14 — repair of candidate 13

The previous CI failed because the emulator error notice called itself recursively and the catch did not use the common path. With AI assistance, I fixed both and added two tests executing the actual function with a simulated DOM (early/late loading and missing element). This is not real-browser validation. The accumulated candidate remains separate from Classic.
