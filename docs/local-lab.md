# My isolated CityVille 2012 lab

I use this lab for delicate mechanics, severe visual defects and compatibility experiments before promoting individual verified changes to the stable game. I keep the original client and economy intact and do not copy my existing production save into this environment. I use AI-assisted analysis, implementation, tests and documentation; real-client evidence is required for promotion.

## First setup (Windows)

```powershell
Set-Location D:\
git clone -b validation-2012-storage-static-recovery https://github.com/Aaakua/CityVilleDotnet.git CityVille2012-Lab
Set-Location D:\CityVille2012-Lab
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\start-local-lab.ps1 -AssetSource D:\CityVille2012\wwwroot
```

The installer copies local resources without copying player pictures or database backups, generates a random SQL password in an ignored .env file and runs the standalone cityville2012-lab Compose project. SQL is not exposed; port 5222, CityVilleLab database, volumes, keys, cookies and network are separate. Use a separate browser profile. Do not rerun setup to overwrite an existing installation.

## Update my existing lab

```powershell
Set-Location D:\CityVille2012-Lab
git pull --ff-only origin validation-2012-storage-static-recovery
if ($LASTEXITCODE -ne 0) { throw "Git update failed" }
docker compose -p cityville2012-lab -f compose.lab.yml config --quiet
if ($LASTEXITCODE -ne 0) { throw "Compose configuration failed" }
docker compose -p cityville2012-lab -f compose.lab.yml build api
if ($LASTEXITCODE -ne 0) { throw "Build failed" }
docker compose -p cityville2012-lab -f compose.lab.yml up -d
docker compose -p cityville2012-lab -f compose.lab.yml ps
```

Open http://localhost:5222/Game. Stop with the same Compose arguments and stop; never use down -v. Preserve the test saves. I verify that the stable port 5221 remains independent.

## CV-039: native tutorial experiment and market

The original Intro guide (NewUser) calls TutorialStart, DisplayMask, WaitForWilderness at 50%, then Notify Welcome. Data2 is missing from the local original archive; Data14 is not equivalent. Earlier logs showed initUser/onInteractive/preloadWorld but no completeTutorial in either emulator. Popup/market variants and original XML did not unblock it. The explicit wilderness experiment succeeded: completeTutorial reached the server, a later session retained level 2 with IsNew=false and FirstDay=false, and the welcome train completed. I do not interpret later administrative level changes as normal progression.

The automatic compatibility selection now uses the precisely scoped Intro snapshot only if Data2 is missing, retaining original behavior if it is present. Fresh-account validation of the automatic path remains outstanding. No fabricated terrain or server-side completion. The missing terrain returns explicit 404 and Flash error #1056 remains under investigation. Two absent market promotions (summeradventure and deco_builder_gold) receive clearly marked neutral 207x331 JPEG panels rather than distorted 40x40 defaults; original art takes priority. Theme files are mounted separately. I do not change offers, costs or availability.

- /Game: automatic compatibility.
- /Game?labtest=wilderness: explicit experiment D.
- /Game?labtest=baseline: original wait control.
- /Game?labtest=popups, market, original: isolated diagnostic variants, not fixes.

Run `powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\check-local-lab-probe.ps1` to compare the XML snapshots and HTTP asset responses. The raw-stream XML decoder passed a Windows CI self-test (UTF-8 BOM, UTF-16 BOM and ASCII). A successful script verifies delivery, not gameplay.

## CV-023: storage validation

Use a dedicated test account and acquire storage normally. Place two identical static decorations, store/retrieve both and check quantity and map after reload. Store two ordinary buildings with distinct states and retrieve the second before the first, verifying identity, state and remaining inventory. Visit Samantha and return, switch worlds and sign out/in. Test special classes only with disposable objects; unsupported objects should not disappear. Capacity, concurrency and complex classes remain unresolved. I do not promote this branch wholesale.

## CV-043: upgraded bridge visual validation

Only when both upgraded rails are absent, the compatible XML uses a matching pair of original level-1 rails, with their original geometry for the same theme/direction. Test both day/night and available orientations on levels 2–4. Verify logical level, attached decoration, placement and behavior remain intact. Missing higher-level art is still missing, not recovered. Nine regression cases passed; real-client validation is required before promotion.

When reporting issues I record version, world, item/quest, expected and actual action, screenshots and sanitized logs. I never publish credentials, cookies or player identifiers.


[Previous detailed branch record](https://github.com/Aaakua/CityVilleDotnet/blob/b578c78607694663d0c164dd37146d282ab6a603/docs/local-lab.md) (archived historical notes).
