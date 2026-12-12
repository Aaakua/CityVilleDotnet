# CV-023 — My storage recovery audit

I found that SendToStorage saves stackable classes without StoredObject, while PlaceFromStorage could consume a unit without creating a map object. AddItem grouped snapshots by name/key, and Clone did not preserve all state. I keep changes restricted to the experimental branch until real-client acceptance.

| Iteration | Evidence and change |
| --- | --- |
| 1 — 987 tests | Reconstruct only simple verified static decoration, road, sidewalk, parking_lot classes; reject ambiguous/missing snapshots before consumption. No currency change. |
| 2 — 990 | Reattach a single ordinary unlinked residence/business snapshot rather than clone; retain SQL identity/dependents and allocate new world-local ID. Temporarily reject a second snapshot under the same key. |
| 3 — 992 | Original SWF DoABC research identified storageType, storageKey and itemIndex in GMPlaceFromStorage.completeObjectDrop; getItemBySlot uses name/index (negative normalized to zero); BaseStorageUnit.add appends stateful entries, TMoveFromStorage uses signedWorldAction. I use separate rows and ordered vectors, retrieve selected index, reject missing/invalid index for multiple entries and preserve historical mixed groups. |
| 4 — 996 | Shared save/restore policy rejects unrepresentable stackable state, custom names, counters and links; load snapshot/counter data in InitUser and PreloadWorld. |
| 5 — 1,000 | LoadWorld/OpenWorld include inventory and snapshot data only for authenticated owner; visitors retain restricted shape. No schema changes. |

I still need to verify real SWF ordering, capacity, concurrency, storage absent from active world, complex dependent data and classes GreenHouse, Airplane, Ship, HarvestableShip and Amphitheater. Historical grouped rows must not be repaired by guesswork. No save migration, retroactive grants or economic changes. A green suite is not a claim of functional parity. The recurring electric mission popup is separate.

Public CI references: [iteration 1](https://github.com/Aaakua/CityVilleDotnet/actions/runs/48830683002), [2](https://github.com/Aaakua/CityVilleDotnet/actions/runs/48832091369), [3](https://github.com/Aaakua/CityVilleDotnet/actions/runs/48850344788), [4](https://github.com/Aaakua/CityVilleDotnet/actions/runs/48852184362), [5](https://github.com/Aaakua/CityVilleDotnet/actions/runs/48853172864). I use AI assistance in code analysis and regression implementation, and require actual gameplay evidence.


[Previous detailed branch record](https://github.com/Aaakua/CityVilleDotnet/blob/5fb1734556ed5c8f4560df02946eb4a6122934ac/docs/storage-static-recovery-audit.md) (archived historical notes).
