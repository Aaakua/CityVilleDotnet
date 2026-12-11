# Historical seasons and asset triage (2012 client)

Do not modify startDate/endDate or the original SWF to relabel the market. The client has LimitedEditionMarketCellText/DayText/HourText in its ABC strings, and the Spanish locale SWF contains countdown templates, not a proven per-item historical month token. Changing the strings alone cannot substitute a verified date per object. The read-only SeasonCatalog portal separates documented collection dates from XML schedules and flags reversed dates. Seven exact NYE IDs are listed in December 2011: https://fans-cityville-vip.blogspot.com/2011/12/ . The MJ balloon event is documented November 18, 2011: https://zynga-blog.blogspot.com/2011/11/guide-to-mjs-immortal-tour.html?m=0 . Repeated default start 2011-09-14 and extended end dates 2021/22 are not historical release proof. Do not treat guide publication as exact launch day.

Glass Factory guide April 19, 2012 and National Park guide August 29, 2012: https://thegametech.blogspot.com/search/label/CityVille . Equality Plaza (June 29, 2012) is an 8x8 community storage item distinct from the Equality District macro: https://zynga-blog.blogspot.com/2012/06/guide-to-equality-plaza.html?m=0 . District has its own localization and stores multiple building categories, not the same historical release. Decorations catalog includes original Spanish names, XML IDs and sizes, but not release dates: https://pokradex.blogspot.com/2012/12/decoraciones-cnt-show-xml-full-name.html .

Large Vacant Island identified via en_US.xml: terra_tile_grass_land_6x6 and _reskin; construction_6x6_4stage_tile and _reskin. Initial bedrock and workers are original art, not evidence of visual corruption. Missing level2_sand_6x6, level4_grass_6x6 and stage signs; original level3_orange_6x6 exists. No substitute or gameplay change yet because final green land needs genuine art or a verified reversible visual reconstruction. Frozen island guide corroborates staged building but is a separate theme: https://cityville.fandom.com/wiki/Frozen_Island .

Scope: no proprietary images or SWF binaries committed; no park timer changes. Historical sources are selective, not a verified release date for every asset.

### 2026-12-11 — catálogo local (CV-033)

Sin enlaces externos ni dependencias de Internet en el catálogo. Conservar las fuentes exclusivamente en documentación técnica. La publicación de diciembre de 2011 identifica tres residencias, una tienda de ropa, una pista de snowboard y dos decoraciones de Año Nuevo 2012. La guía de 18 de noviembre de 2011 documenta la gira de Michael Jackson y un globo como premio de la cadena de misiones. Mostrar resúmenes propios y las fechas verificadas, con iconos originales locales si existen. No convertir los precios históricos en reglas actuales ni copiar imágenes de blogs. Candidato pendiente de CI y navegador.

### 2026-12-11 — CV-033 integrado

El catálogo local aprobó 956/956 casos en [CVPRIV](https://github.com/Aaakua/CVPRIV/actions/runs/48725747653) y [CityVilleDotnet](https://github.com/Aaakua/CityVilleDotnet/actions/runs/48725776547); sin fallos ni omitidas. Integrado en legacy2012 y 2012. Verificación real del navegador y ausencia de solicitudes externas pendiente. Las fuentes externas se conservan exclusivamente en documentación, no en la interfaz del catálogo. No cambia la disponibilidad histórica ni el juego.

### CV-034 — resolución de recursos y diálogos (candidato)

Dos alias configurados devolvían PNG de 75x75 para solicitudes de 64x64 (polo azul de fábrica, identificador original bule, y helio de atracciones). Se retiran para usar el redimensionador existente con su donante original. WonderCrafting.swf ausente no se sustituye por default.swf: devuelve 404 con X-CityVille-Asset: missing-native-dialog y no-store; un SWF original exacto o recuperado por mayúsculas conserva prioridad. Esto identifica una funcionalidad no recuperada, no la implementa; comprobar el comportamiento de error del cliente antes de integrar. Cuatro casos de regresión adicionales, objetivo 960 sobre 956; no se alteran assets originales ni mecánicas. CV-007 continúa abierto.
