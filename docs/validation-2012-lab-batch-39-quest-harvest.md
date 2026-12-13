# validation-2012-lab-batch-39-quest-harvest

I corrected crop mastery ordering so the harvested crop counts before quest evaluation. I validate incomplete Harvest and Finish payloads, effective item names and base definitions before resource mutation, retaining the stored-object guard. I reject invalid streak thresholds and counters, limit effect recovery to single objectives, and avoid consuming initial materials for ambiguous active rows or negative counters. Duplicate rows need separate diagnosis; I do not delete them. I added synthetic regressions for mastery thresholds, malformed payloads, unknown definitions and material preservation. I did not reproduce the actual whale stall or alter original XML, economy or saves.

I used AI assistance. CI pending; isolated real-client validation is still required.
