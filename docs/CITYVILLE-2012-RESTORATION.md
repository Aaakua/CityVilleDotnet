# My CityVille 2012 restoration and operations guide

Updated 2026-12-12. I maintain this restoration as Aaakua. I use AI assistance for selected code analysis, implementation, regression tests, translation and documentation; I review the evidence and decide what to release. AI assistance does not replace the original authors' work or real-client validation.

I keep Game.2012.swf (declared revision 26346) as the behavioral reference. I do not upgrade to 2013, invent lost assets, change the economy, or reset a city to conceal a bug. My eventual target is a native HTML5 client. I use external repositories only as read-only references and retain attribution and GPL-3.0 notices.

## Architecture

The ASP.NET Core API generates Flash variables at /Game; the legacy client loads Game.2012.swf, gameSettings.compat.xml, questSettings.xml and settings.amf.z. /flashservices/gateway.php processes authenticated AMF transactions through FluorineFX and domain services. EF Core persists Player, World, WorldObject, Quest, inventory and related data in SQL Server. Common parses original configuration; the API builds a separate visual XML. SamanthaSeeder initializes the reference neighbor. Domain rules continue to use the original functional configuration. See the reverse-engineering specification for details.

## Local installation and updates

I use Windows PowerShell, Git, Docker Desktop Linux containers and an original 2012 resource pack. The existing Compose stack exposes only the local API at 5221, with named DB and data-protection volumes. The optional compose.fast-assets.yml uses a separate asset volume. Keep exactly the same project name and Compose options when updating.

Before pulling, close the client, check git status, verify the database is healthy, make a verified SQL backup outside the repository, and retain the original assets and encryption keys. Never run down -v, remove volumes, or reset local changes just to update. For a fresh checkout see README. For my existing public checkout:

```powershell
git status
git pull --ff-only origin 2012
if ($LASTEXITCODE -ne 0) { throw "Git update failed" }
docker compose config --quiet
if ($LASTEXITCODE -ne 0) { throw "Compose configuration failed" }
docker compose build api
if ($LASTEXITCODE -ne 0) { throw "Build failed" }
docker compose up -d
docker compose ps
docker compose logs --tail 100 api
```

I check the previous account, city, level, inventory and quest progress at http://localhost:5221/Game. If SQL is stopped I start it and wait for healthy status before backing up. A successful build does not establish data recovery; keep an independently verified backup. Existing migrations may run at startup.

## Release policy

I use separate candidate branches and CI, review exact diffs and promote approved commits without force pushes. The Lab uses port 5222, separate database, project, volumes, keys, cookies and assets; the remaster uses 5223. Sensitive mechanics and serious visual changes require real-client tests in Lab before selective promotion. I never merge the entire Lab branch into stable merely because CI passes. The stable and Lab branches are deliberately different. Read the environment-specific instructions on each branch.

## Visual compatibility

I keep exact original assets first, then use verified case/path aliases, same-item variants, compatible atlas or orientation geometry, a lower-level visual only when justified, and clearly marked temporary fallbacks. The generated visual XML is separate from source XML. FallbackAssetMiddleware handles missing assets, logs provenance via X-CityVille-Asset and avoids caching adapted responses as originals. I check atlas dimensions, frames, offsets, hot spots, orientation, layers and state; a texture size is not a gameplay footprint. Do not fabricate a native SWF or dialog, alter economy or hide functional errors with icons.

## Mechanics to validate

Construction, movement and expansion: stages, boundaries, footprint, overlap exceptions, water, bridges, temporary IDs and persistence. Residences and municipal buildings: population, capacity, gates, crew, upgrades. Businesses: supply, collection, visits, income, franchise state. Contracts and farms: plant, grow, wither, harvest, cancellation. Factories and transport: workers, orders, goods and premium goods. Quests: eligibility, progress, rewards, sequels, expiry, native dialog and reconnect. Inventory and storage: quantities, capacity, saved state, macro relations, cross-world and owner/visitor access. Social: Samantha, friends, visits and privacy. Shop: maintain original prices and internal currencies, hide purchase controls only when verified; distinguish historical release evidence from XML availability. Administration must remain separate from ordinary gameplay.

Specific blockers: Equality District 12x12 macro and 4x4 components; National Park level 4 visual/harvest and counters; roadside attractions measurement service and q_roadside_attract_3; glass factory/Downtown missing GlassFactoryBuildableDoober.xml and DowntownFactory.xml; WonderCrafting.swf missing; recurring electric quest popup; placement exceptions; crew/population requirements; balloon hit testing; missing alien character sprites. I do not change harvest timers or award quest progress merely to work around missing art.

## Acceptance and evidence

For each bug I record the ID, commit, world, item/quest, stage, action, expected/actual result, AMF trace and asset header. Remove credentials, cookies and identifying information before publication. Run full .NET integration tests against SQL Server plus frontend tests; keep the existing 14 FluorineFX warnings visible until handled separately. Test real-client visuals, new and old accounts, save/reload and cross-world behavior. The current stable code passed 998 automated tests (992 .NET + 6 Node); that number is not a claim of full game coverage.

[Full earlier engineering record](https://github.com/Aaakua/CityVilleDotnet/blob/1f8af04a7e103082fc631a0f971f96ec248e22d6/docs/CITYVILLE-2012-RESTORATION.md) (historical Spanish notes, preserved in Git; not the current status).


### CV-044 — Classic smoke check (candidate)

I added a read-only PowerShell health check for the existing classic containers and port 5221. It reports only container status and HTTP status codes for the game and tracked portal assets; no credentials, SQL queries, writes, restart or backup operations. It requires SQL healthy, API running and expected HTTP responses. A Windows self-test checks positive and negative classifications. This is not evidence of save integrity or real gameplay. The remaster remains isolated and will be the final migration, never an intermediate dependency of Classic. AI-assisted implementation; actual Docker smoke test pending.

Run `powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\check-classic-health.ps1` after startup, before opening the client.


### Classic batch 01 — read-only diagnostics hardening

I grouped five operational improvements: (1) explicit no-redirect HTTP client, (2) only the local Account/Login redirect counts as a valid Game response, (3) validate CSS/JS MIME to reject HTML fallback pages, (4) check the generated compatible XML response, and (5) verify six essential original resource files inside the running API container. The Windows self-test covers these conditions and stopped services. This batch changes no gameplay, data, assets or runtime server code. I use AI-assisted implementation and require local Docker validation; a green CI is not proof of saved-game integrity. Batches target five to ten related changes per environment, with one CI gate before integration.
