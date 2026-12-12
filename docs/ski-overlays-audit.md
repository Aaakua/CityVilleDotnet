# CV-042 — Ski slope overlays

I found 7 absent AnimatedBitmap references per orientation for deco_ski_slope and mun_ski_slope (28 references, 4 unique paths) and 6 per orientation for bus_advancedskihill (12 references). Original exact SW/SE bases survive. I preserve original/recovered layers and omit only the named absent paths with the matching base. Eight regression cases, 998 tests passed [CI](https://github.com/Aaakua/CityVilleDotnet/actions/runs/49000837938), integrated. Actual-client render and behavior still need confirmation; I do not claim lost animations are recovered.

[Full earlier engineering record](https://github.com/Aaakua/CityVilleDotnet/blob/1f8af04a7e103082fc631a0f971f96ec248e22d6/docs/ski-overlays-audit.md) (historical Spanish notes, preserved in Git; not the current status).
