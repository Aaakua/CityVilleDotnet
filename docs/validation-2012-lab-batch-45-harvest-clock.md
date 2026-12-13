# validation-2012-lab-batch-45-harvest-clock

I inspected my original ZIP XML: mun_national_park_hq_1 declares growTime=0.00002775 and _4 growTime=0.00001207729468 with 82800 seconds per game day and multiplier 1. These are 2.2977 and approximately 1 second; level four uses a fixed 1500 coin modifier table. Harvest could backdate the next cycle by up to 60 seconds using the client enqueue timestamp. All four park offices now start their next cycle at server time, preserving XML durations and rewards. I reject ambiguous coordinates, deleted objects and stale IDs, preserve quest history, load stations with timers, reconcile power timers before quest snapshots and prevent AMF timestamp overflow. Four regression cases. This is not proven concurrent replay protection and does not change the very short archived cadence.

I used AI assistance. CI pending; isolated real-client testing remains necessary.
