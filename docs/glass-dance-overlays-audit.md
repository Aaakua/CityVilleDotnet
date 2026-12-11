# CV-037 — Downtown glass dance club overlays

Original archive inspection, 2026-12-11: both bus_glass_dance_club and bus_glass_dance_club_2 have 16 missing AnimatedBitmap layer references per SW/SE orientation (64 total, including repeated references). Their exact original SW/SE bases and icon survive. Missing layers are lamps, grid, DJ and crowd animation; not a confirmed report from the client. Candidate omits only the identified names within the two item IDs, after ordinary atlas recovery and only with surviving exact base. Do not alter other items, mechanics, or original assets. Seven regression cases; CI and real client pending.

Related investigations: park HQ has only level 1 SE artwork; original upper-level flag atlas and texture survive but their anchors are for absent upper-level sprites. No timer or economic change. Glass factory native dialogs are absent; do not fabricate them. Electric quest popup remains open until real-client trace. No general suppression of missing assets.


### CV-037 — integrado, 2026-12-11

CI de candidatos confirmado: 969 .NET + 6 Node = 975/975 en cada repositorio, cero fallidas/omitidas y errores; 14 advertencias conocidas. [Privado](https://github.com/Aaakua/CVPRIV/actions/runs/48826301734) / [Público](https://github.com/Aaakua/CityVilleDotnet/actions/runs/48826342630). Integración fast-forward de commits aprobados; comprobación del cliente y CI de ramas finales pendientes. CV-036 ya aprobó CI posterior a integración en ambas ramas. Se mantiene la ausencia de animaciones como limitación documentada.
