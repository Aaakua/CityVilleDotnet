# Local-first reconstruction plan

I am restoring the 2012 client, not silently merging the later 2013 game. I use historical guides as research evidence, not live dependencies. I keep the original local XML, SWF and saved game data as the primary source, and use AI assistance to reconstruct missing code or art. Unknown mechanics stay explicitly unresolved until their input, state transitions, requirements, rewards and persistence can be established.

## Evidence and scope

| Feature | Historical evidence | Local evidence | Next validation |
| --- | --- | --- | --- |
| Weather station | A July 20, 2011 community archive identifies the building as mun_weatherstation. A December 2011 material list mentions barometer, thermometer, weather balloon, building grant and city seal. | Prior local inventory reports WeatherStationAssets.swf (59,435 bytes); the rain-helper umbrella transaction is implemented in Lab, but the station click RPC is still unknown. | Compare the actual building XML, SWF dialog classes, weather tasks and captured AMF requests; do not invent a live weather API. |
| Wonders | Historical guides are secondary evidence; exact recipe amounts must come from local metadata. | Prior logs show missing assets/rad/WonderCrafting/WonderCrafting.swf and missing recipe/mission icons; the separate WonderCraftingAssets.swf (78,047 bytes) was listed locally. | Distinguish executable RAD module from artwork library; recover the dialog contract and recipe/quest transitions. Do not substitute one SWF for another merely because the names resemble each other. |
| Airport | The archived January 24, 2012 CityVille announcement describes cargo planes, destination goods, route mastery and level-3 souvenirs. | Prior inventory lists AirportAssets.swf (87,630 bytes). This does not prove that all transactions work. | Verify the local 2012 cargo terminal/route definitions, timers, mastery, payouts and arrival/collection persistence; audit passenger/private jet only if present in the 2012 data. |
| Attractions and hotels | An August 18, 2011 guide describes timed attractions, maintenance, hotel check-ins and separate mall actions. | Prior inventory lists AttractionsAssets.swf and HotelsAssets.swf. | Verify local supply, readiness, maintenance and guest-related transitions. |
| Stock exchange and university | Historical research pending. | Prior inventory lists StockExchangeAssets.swf and UniversityAssets.swf. | Establish actual XML and RPC contracts before claiming these features are incomplete. |

## Research references (development only)

- https://pokradex.blogspot.com/2011/07/ — July 20, 2011 building identifier; community archive.
- https://zynga-blog.blogspot.com/2011/12/cityville-all-links.html — December 2011 materials list; community archive. Old gift links are not used.
- https://zyngacityville.wordpress.com/ — January 24, 2012 airport announcement.
- https://zyngacityville.wordpress.com/2011/08/18/cityville-bits-pieces-guide/ — 2011 attraction/hotel/mall interaction guide.

## Acceptance rule

After initial installation, the core game must authenticate locally, load assets from its own server, run game actions through local AMF/API services and persist them without contacting retired services. Multiplayer may communicate with our own server. External research links never become runtime asset URLs. Optional external integrations must not be prerequisites. Builds may require package restore; disconnected play is a separate acceptance test. No claim of full offline support until an actual browser run with outbound connectivity blocked completes.

## Approved engine contingency exception

Local SWF2ES and Ruffle remain the default. An explicit engine=cdn request selects a fixed upstream version for the chosen Flash emulator; a missing local file never automatically selects external code. Only the emulator is an intentional exception to the local-first runtime goal. A CDN script runs with page privileges, so this mode requires trust in the selected provider and is not the disconnected acceptance test. Native HTML5 remains local-only. I will test the four Flash combinations independently and compare actual building actions, not simply whether the preloader appears. The next advanced-construction investigation covers power-station streaks, dam upgrades, bridge expansions, municipal gates, zoo enclosures, airport routes, wonders, factories, special district and balloon progression; exact rewards and contracts require local evidence. I used AI assistance.
