# CV-036 — European stadium purple overlays

I found both exact base orientations and the icon, but 28 missing optional AnimatedBitmap references (17 SW, 11 SE) including TV, players, crowd and lights. The default PNG is 40×40 RGBA (184,61,186,127); that explains likely purple overlays, not a verified confetti reference. I omit only audited missing layers after normal recovery and preserve base geometry, flags, other objects and mechanics. Six regressions, 968 tests approved [CI](https://github.com/Aaakua/CityVilleDotnet/actions/runs/48825237445), integrated. I later confirmed the stadium looks correct in the real 5221 client. Missing flag 3D assets remain separate. No original assets redistributed.

[Full earlier engineering record](https://github.com/Aaakua/CityVilleDotnet/blob/1f8af04a7e103082fc631a0f971f96ec248e22d6/docs/euro-stadium-overlay-audit.md) (historical Spanish notes, preserved in Git; not the current status).
