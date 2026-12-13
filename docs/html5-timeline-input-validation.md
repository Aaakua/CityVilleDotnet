# HTML5 remaster — batch 16: SWF input validation

With AI assistance, I added validation of the complete timeline before playback, not just the visible frame. I reject null records, invalid event chronology, unsupported tags and depths, malformed identifiers and flags, matrices and color transforms. I preserve trailing non-visible events and warnings for incomplete placements. Five new synthetic regression tests cover these cases. This does not execute ActionScript or reconstruct artwork. CI and real local metadata validation are required before promotion; this is not a Classic update.

Batch 17: both independent candidates passed CI; I combined this with the material quantity inspector. Combined CI is required before promotion.
