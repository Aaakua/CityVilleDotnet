# CV-036 — European stadium purple overlays

2026-12-11. Original archive: euro_stadium base SW/SE and icon survive; 28 optional AnimatedBitmap atlases missing (17 SW, 11 SE), including TV, players, crowd and lights. No confetti reference identified. assets/default.png is 40x40 purple RGBA (184,61,186,127), served by fallback middleware for missing PNGs. Strong explanation, not yet a client trace. Candidate omits only known absent layers after ordinary atlas recovery and when original base survives. Preserve all existing/recovered art, geometry, flags, other items and mechanics. Six regression cases; CI and actual client verification pending. Missing flag 3D assets are a separate investigation. No original assets redistributed.


### CV-036 — integrado, 2026-12-11

CI confirmado en ambos candidatos: 962 .NET + 6 Node = 968/968, cero fallidas/omitidas, cero errores y 14 advertencias conocidas. [Privado](https://github.com/Aaakua/CVPRIV/actions/runs/48825195795) / [Público](https://github.com/Aaakua/CityVilleDotnet/actions/runs/48825237445). Integración fast-forward de los mismos commits aprobados en legacy2012 y 2012. Verificación en el cliente real y ejecución posterior en ramas principales pendientes. No se modifica economía ni recursos originales.
