# My historical seasons and asset triage (2012 client)

I maintain this restoration as Aaakua. I use AI assistance for selected code analysis, implementation, regression tests, translation and documentation; I review the evidence and decide what to release. AI assistance does not replace the original authors' work or real-client validation.

I do not modify startDate/endDate or the original SWF to relabel the market. The client has LimitedEditionMarketCellText/DayText/HourText in its ABC strings, and the Spanish locale SWF contains countdown templates, not a proven per-item historical month token. Changing the strings alone cannot substitute a verified date per object. The read-only SeasonCatalog portal separates documented collection dates from XML schedules and flags reversed dates. Seven exact NYE IDs are listed in December 2011: https://fans-cityville-vip.blogspot.com/2011/12/ . The MJ balloon event is documented November 18, 2011: https://zynga-blog.blogspot.com/2011/11/guide-to-mjs-immortal-tour.html?m=0 . Repeated default start 2011-09-14 and extended end dates 2021/22 are not historical release proof. I do not treat guide publication as exact launch day.

Glass Factory guide April 19, 2012 and National Park guide August 29, 2012: https://thegametech.blogspot.com/search/label/CityVille . Equality Plaza (June 29, 2012) is an 8x8 community storage item distinct from the Equality District macro: https://zynga-blog.blogspot.com/2012/06/guide-to-equality-plaza.html?m=0 . District has its own localization and stores multiple building categories, not the same historical release. Decorations catalog includes original Spanish names, XML IDs and sizes, but not release dates: https://pokradex.blogspot.com/2012/12/decoraciones-cnt-show-xml-full-name.html .

Large Vacant Island identified via en_US.xml: terra_tile_grass_land_6x6 and _reskin; construction_6x6_4stage_tile and _reskin. Initial bedrock and workers are original art, not evidence of visual corruption. Missing level2_sand_6x6, level4_grass_6x6 and stage signs; original level3_orange_6x6 exists. No substitute or gameplay change yet because final green land needs genuine art or a verified reversible visual reconstruction. Frozen island guide corroborates staged building but is a separate theme: https://cityville.fandom.com/wiki/Frozen_Island .

Scope: no proprietary images or SWF binaries committed; no park timer changes. Historical sources are selective, not a verified release date for every asset.


## CV-033 and CV-035

I integrated the local catalog (956 tests) with original local icons when available, no external runtime dependencies intended, and historical sources documented rather than embedded. December 2011 source describes three residences, clothing shop, snowboard slope and two New Year decorations; the November 18, 2011 guide documents Michael Jackson's tour and balloon quest reward. I do not turn historical prices into current rules or guide dates into exact launches. The portal light/dark toggle defaults to light, stores preference locally, synchronizes tabs and handles unavailable storage (6 Node tests, 962 total). No change to the SWF, assets, mechanics or balances. Visual checks still needed. WonderCraft (960 candidate tests) remains held pending missing SWF behavior.

[Full earlier engineering record](https://github.com/Aaakua/CityVilleDotnet/blob/1f8af04a7e103082fc631a0f971f96ec248e22d6/docs/historical-season-catalog.md) (historical Spanish notes, preserved in Git; not the current status).
