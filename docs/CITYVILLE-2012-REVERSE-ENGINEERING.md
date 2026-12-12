# My CityVille 2012 game behavior and reverse-engineering specification

I maintain this restoration as Aaakua. I use AI assistance for selected code analysis, implementation, regression tests, translation and documentation; I review the evidence and decide what to release. AI assistance does not replace the original authors' work or real-client validation.

I use the original revision 26346 as my reference, not 2013 assets or assumptions about later features. I distinguish observed server behavior (O), historical evidence (H), compatibility requirements (R) and pending validation (P). The reference audit recorded 9,553 server item definitions, 9,418 client definitions and 1,312 quests; these are not completion metrics. I retain the full prior specification in Git history.

## Game loop and system boundaries

R: a persistent isometric city-building game. The owner manages resources, places objects, constructs, supplies, harvests, expands, completes quests and visits neighbors. Samantha is a reference city, not a replacement for the player's save. Time progresses between sessions according to item configuration. The client presents actions, the server validates and persists them. Administration and cheat tools are not normal progression.

O: ASP.NET Core / Razor Pages, Common settings, Domain entities, EF Core SQL Server, FluorineFX. Bootstrap at /Game uses Game.2012.swf, revision 26346, generated versioned visual XML, original questSettings.xml and settings.amf.z. Original gameSettings.xml is the functional source. The compatibility XML is a visual representation, not a change to economic rules.

O: POST /flashservices/gateway.php receives AMF3, dispatches authenticated service calls, binds AmfParam by name or index, returns application/x-amf with errorType, errorData, metadata, data and serverTime (Unix seconds). metadata may contain gamedata/pushdata and QuestComponent. Preserve responseUri/targetUri association and exact typed fields. JSON is not a drop-in AMF replacement. For the native client I will add an explicit versioned JSON contract sharing the domain rules, not emulate SWF transport forever.

Observed errors: 0 NoError, 1 ErrorAuth, 2 UserDataMissing, 3 InvalidState, 4 InvalidData, 5 MissingData, 6 ActionClassError, 7 ActionMethodError, 8 ResourceDataMissing, 9 NotEnoughMoney, 10 OutdatedGameVersion, 25 TransportFailureGeneral, 26 AuthNoUserId, 27 AuthNoSession, 28 RetryTransaction, 29 ForceReload. I do not return artificial success for an unsupported action.

Partial observed signatures: LoadWorld takes target user and world type; Place takes building position/class/state/name/deleted/direction/id/buildTime and mapOwner params; Build and Finish use position and ID where relevant; Move uses building ID, position and direction; Harvest includes position and client enqueue time. Verify exact signatures in handlers before implementing commands.

## Persistent model

Player owns worlds, balances (Gold, Cash, Goods, PremiumGoods, Energy, XP, level), flags, quests, inventory and social links. World contains map rectangles, population/capacity, objects, theme and macro state. WorldObject includes item/class/contract, logical state, orientation, position, world-local ID, construction/upgrade state, workers, crew, mechanics, storage and related entities. Distinguish SQL identity from temporary and world-local IDs. Keep stored or deleted objects out of active map rendering. Preserve inventory quantity, keys, snapshot identity, attached entities and ownership; do not infer repairs to existing rows. Configuration contains item inheritance, costs, time, requirements, population, loot, visual groups and quest definitions; preserve original values unless evidence supports a change.

## Functional contract and regression checklist

| ID | Behavior I need to preserve |
| --- | --- |
| RF-001–004 | Authentication, session bootstrap, new player tutorial, world loading, Samantha, owner/visitor authorization and world selection |
| RF-005 | Placement/movement: bounds, size, orientation, collision and terrain exceptions, position and state |
| RF-006 | Place → construction site → Build stages → Finish; gates and materials; no duplicated reward or energy charge |
| RF-007–009 | Residences: population and collection; municipalities: capacity and crew; businesses: open, supply, visits, collection, franchise state |
| RF-010–011 | Plow, StartContract, growth, wither, harvest, clear/cancel; factory workers, premium goods, wings and Downtown goals |
| RF-012–013 | Currency, goods, energy, XP, reputation and levels; balance validation, time units, reconnect and retry safety |
| RF-014 | Upgrade destination, materials, population, crew, gates and identity; current batch test charges once; legacy semantics still need evidence |
| RF-015 | Quests: eligibility, counters, purchases, completion, reward, sequels and expiry once only |
| RF-016–017 | Inventory quantities and keys; static stacks vs stateful snapshots, capacity, safe storage restoration |
| RF-018–019 | Macro/district parent-child links and offsets; expansion permits, territory and unique map rectangles |
| RF-020 | Collections, loot, wishlist, crafting recipes and atomic consumption/rewards |
| RF-021–022 | Neighbors, visits, help, privacy, franchises and daily bonuses; distinguish owner from visitor |
| RF-023–024 | Train/ship/taxi/airport orders, zoo, prey, mastery, weather, night, NASDAQ, park and other feature-specific contracts |
| RF-025–027 | Market categories, original prices/unlocks, seasonal evidence, localization and native UI; remove cash/coin purchase controls without removing currencies |
| RF-028–032 | Admin permissions, save/reload, asset compatibility, errors/retries, flags and experiment-based unlocks |

O: Harvest checks CanHarvest except applicable supplied franchise, energy, item harvest with action time, loot and quest events; returns retCoinYield, retCashYield, secureRands, objectPopulation and worldPopulation. harvestResidenceByName/RegEx are emitted independently of class; business-specific events depend on Business; contract events include harvestContractByName. P: exact bonus formulas, timebase, special cycles and each item. I will not modify the investigated 15 short-cycle cases without evidence.

O: quest states Active=1, Pending=2, Completed=3, Expired=4. XML defines name, spawns_from, worlds, validate, visible, level/population blocks, experiment, tasks, init, sequels, modifiers, consumption. Tasks have action/type/total/groupId/gate/slots/autoComplete/cashcost/streak and overrides. Progress and Purchased arrays align with task ordering. Completion requires progress+purchased >= total for each task; StartQuest prevents same-name duplicates; ClaimRewards handles gold/xp/goods/item/unlock/energy/HQ/coupon; sequels can start active quests. Pending behavior and historical expiry semantics remain incomplete. R: distinguish event counters from world/inventory snapshots and paid tasks; use complete scoped worlds, preserve array order and avoid repeated rewards. Missing dialogs do not justify automatic completion.

## Service inventory (observed, not a completeness claim)

WorldService: Build, BuildFloor, BuyMechanicDataGate, BuyStatusGate, BuyUpgradeAction, BuyUpgradeBuildings, CancelContract, Clear, ClearWithered, CompleteTutorial, Finish, Harvest, LinkedObjectMoveCompact, LoadWorld, Move, OpenBusiness, OpenWorld, Place, PlaceFromStorage, Plow, PreloadWorld, RecordFTUEProgress, Replace, RollUpgradeItemName, Sell, SendToInventory, SendToStorage, SetCurrentThemes, StartContract, UpdateWorldSummary, UpgradeBuilding.
QuestService: CheckInvalidQuests, DoTravelTask, HandleQuestProgress, RequestManualQuest(s), UpdateQuestOverrides.
GameMechanicService: contracts, Explode, GivenFreeItem, GlobalTableModifiers, greenhouse, HarvestEndTS, HarvestState, InitialTrees, Loot, MacroObject, MechanicDataTransfer, Name, Remodel, Slots, Storage, StreakData, Supply, SupplyState, Toaster, Tutorial.
UserService: initialization, purchase, flags, energy, options, crew, neighbors, tutorial, social level, night and progress. Other families: Franchise, Visitor, LotOrder, Train, Car, Taxi, Worker, Prey, Collections, Crafting, Farm, IncentivizedExpansions, MacroObject, MasteryGate, MasteryGoal, Zoo, Weather, Achievements.

## Graphics and native-client mapping

Visual XML contains image group name/direction/width/height, image layers and asset URLs, offsetX/Y, hotX/Y, className, numFrames, frameWidth/Height. An atlas is not a full sprite; validate actual PNG dimensions, divisibility and capacity. Preserve construction, present, static, icons, night and effects; copy complete geometry only with justified orientation donors. Preserve gameplay footprints and true levels. R: native renderer needs tile transform and inverse, ordered layers and sprite anchors, animation clock, depth, hit testing, camera, zoom, picking and actual client parity. The phase-0 Canvas projection is provisional, not proof of original tile metrics. Missing SWF/Flyfish UI requires evidence, not a fabricated dialog.

## Nonfunctional requirements

I require fidelity, transactional integrity, authorization, safe asset paths, no secrets in logs, resilient optional resources, explicit failures for invalid essential configuration, backups/restore, 2012 AMF compatibility during transition, measured performance, bounded caches, reproducible builds, localization/accessibility, concurrency/idempotency, auditability and licensing. I record each regression and real-world validation separately. No destructive migrations or fabricated performance metrics.

## Rebuild order and open research

I start with evidence and configuration, then persistent model, protocol/authentication, world loading, actions and economy, quests, inventory/storage/macros, social and special systems, renderer, integration tests and save compatibility. Current blockers include special storage classes and capacities, measurement/partner actions, glass factory native dialogues, Wonderland/WonderCraft assets, national park, recurring electric quest, balloons, missing alien sprites, time/loot formulas, placement rules and complete world scope. The exact tutorial wait workaround has been confirmed in the Lab; automatic selection still needs a fresh-account test. See the tracker and HTML5 roadmap. I will retain behavioral evidence for subsequent remaster implementation.

[Full earlier engineering record](https://github.com/Aaakua/CityVilleDotnet/blob/1f8af04a7e103082fc631a0f971f96ec248e22d6/docs/CITYVILLE-2012-REVERSE-ENGINEERING.md) (historical Spanish notes, preserved in Git; not the current status).
