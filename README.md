# CityVille .NET — my 2012 restoration

> An independent preservation and remaster project based on the original CityVille 2012 client and the community .NET server.

I maintain this restoration as Aaakua. I use AI assistance for selected code analysis, implementation, regression tests, translation and documentation; I review the evidence and decide what to release. AI assistance does not replace the original authors' work or real-client validation.

My goal is to preserve the original game and eventually replace Flash with a native HTML5 client without losing cities, progress, users, inventory or the original economy. This is a work in progress, not an official Zynga release.

## This branch: native remaster

I run this isolated prototype with compose.html5.yml, not the stable or Lab Compose files. See the [native setup](docs/html5-remaster-roadmap.md#run-the-native-prototype). This branch is based on the Lab before the bridge candidate; it does not contain the latest bridge changes.

## Current status

- **Classic:** the 2012 branch remains the playable legacy client. The latest gameplay code (1f8af04) passed 998 automated tests. The European stadium and fox have real-client confirmation; other visual repairs may still need inspection.
- **Lab:** [experimental branch](https://github.com/Aaakua/CityVilleDotnet/tree/validation-2012-storage-static-recovery) — risky mechanics, tutorial, storage and severe visual defects. I require real-client validation before promotion.
- **HTML5:** [native branch](https://github.com/Aaakua/CityVilleDotnet/tree/remaster-2012-html5) — the first read-only isometric prototype passed 1,031 automated tests; actual startup and gameplay parity are not yet established.

The server supports varying degrees of construction, farming, residences, businesses, expansions, quests, inventory, collections, Samantha, neighbors, franchises, trains, ships, Downtown and Lakefront. I do not claim every feature is fully implemented. The existing legacy client uses SWF2ES or Ruffle.

## Implementation history

The inherited progress report below is a historical snapshot, not an updated measurement of gameplay or HTML5 completion.

<!-- progress:start -->
## Implementation progress
_Last update: 2026-11-02 · 🟡 = partial_

| | Progress | |
|---|---|---|
| Client transactions | <img src="docs/progress/transactions.svg" alt="32%"> 32% | 74 ✅ · 20 🟡 · 138 ❌ |
| World actions | <img src="docs/progress/world_actions.svg" alt="57%"> 57% | 21 ✅ · 3 🟡 · 13 ❌ |
| Quest task actions | <img src="docs/progress/quest_actions.svg" alt="93%"> 93% | 77 ✅ · 2 🟡 · 102 ❌ (% weighted by use) |
| Completable quests | <img src="docs/progress/quests.svg" alt="82%"> 82% | 1075 / 1312 |
<!-- progress:end -->

## Run the classic game (Windows / Docker)

Install Git and Docker Desktop with Linux containers. Obtain the original 2012 resource pack separately from a lawful source.

```powershell
git clone -b 2012 https://github.com/Aaakua/CityVilleDotnet.git CityVille2012
Set-Location CityVille2012
New-Item -ItemType Directory -Force wwwroot,logs
# Extract the original resource pack into wwwroot before continuing.
docker compose config --quiet
docker compose build api
if ($LASTEXITCODE -ne 0) { throw "Build failed" }
docker compose up -d
docker compose ps
```

Open http://localhost:5221/Game. For an existing installation, follow the [update and backup guide](docs/CITYVILLE-2012-RESTORATION.md); never delete database volumes to update. Use the existing Compose project name and options. Do not expose the local development database to the internet.

The lab and HTML5 environments have their own setup guides on their respective branches. Do not share their databases or run their Compose files together.

## Assets and ownership

The original game assets are copyrighted by Zynga. I do not include or redistribute them here. The resource pack needs assets/, lang/, Game.2012.swf, Preloader.swf, EmbeddedArt.swf, FontMapper.swf, gameSettings.xml, questSettings.xml, effectsConfig.xml, bootstrap.xml and settings.amf.z at the root of wwwroot/. Preserve the original files and their hashes; do not replace them with generated visual configuration.

## Tests and architecture

Run `dotnet test` with .NET 11 and Docker (SQL Server Testcontainers); run `node --test test/frontend/portal-theme.test.mjs` for the classic portal. See Actions for the complete CI logs. CI does not validate the actual SWF render.

- CityVilleDotnet.Api — ASP.NET Core, Razor Pages, identity, AMF handlers and asset compatibility.
- CityVilleDotnet.Common — XML settings, enums and utilities.
- CityVilleDotnet.Domain — game rules, entities and DTOs.
- CityVilleDotnet.Persistence — EF Core, migrations, SQL Server.
- FluorineFX — AMF serialization; test/ — domain, integration and frontend tests.

## Documentation

- [Restoration and installation guide](docs/CITYVILLE-2012-RESTORATION.md)
- [Game behavior and reverse engineering](docs/CITYVILLE-2012-REVERSE-ENGINEERING.md)
- [Historical fidelity](docs/HISTORICAL-FIDELITY.md)
- [Issue and validation tracker](docs/BUG-TRACKER.md)
- [Changelog](CHANGELOG.md)
- [HTML5 remaster roadmap](docs/html5-remaster-roadmap.md)

I maintain these public documents in English. Earlier detailed Spanish research notes are preserved by commit links rather than erased.

## Credits

Thanks to everyone who helped bring CityVille back:

- **[besuper/CityVilleDotnet](https://github.com/besuper/CityVilleDotnet)** — upstream server implementation and preservation work.
- **[AllGamersRD17/CityVilleDotnet-AllowGames](https://github.com/AllGamersRD17/CityVilleDotnet-AllowGames)** — complementary implementation and research reference.
- **Zynga Inc.** — original CityVille game, artwork, audio and client; the GPL license for this server does not grant rights to the original game assets.

I preserve upstream authorship, the license and notices. I treat the reference repositories as read-only; my restoration changes belong only in my own branches. I maintain the modified server under the existing GPL-3.0 license and do not redistribute the original game assets.

-   **xmohamedX1** huge contribution on the assets: recovery, fixes
-   **Captain Rusty** helped build the first prototype in 2011 and scraped assets from the wiki
-   **MissTery** hosts the [raise the Empires Discord](https://discord.gg/xrNE6Hg) server & helping with assets
-   **Antonio225** carried on maintaining the first prototype and helps a lot on discord
-   **nidzo** helped recreate Samantha's city and with the assets

## License

This project is licensed under the GPL-3.0 license - see the [LICENSE](LICENSE) file for details.
