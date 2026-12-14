# Lab 49 · Local material icons

Lab now consults the inventory, quest and feed XML when the usual static assets and previous recovery paths have failed. Non-placeable materials may use a single sibling icon declared on the same item. Other declared square UI paths may use a matching filename stem in the same directory. Only the two flat feed and municipal material archives can share viral-prefixed names. Map images and animation metadata exclude a path from this lookup.

A valid square PNG is centered on transparent pixels or reduced to fit. A size-free inventory reference defaults to 64 pixels. Smaller sources stay at native scale. Missing burst decoration and padding can differ from the historical version. This is a local approximation reported as `X-CityVille-Asset` with the value `same-material-variant` and a no-store response. An exact original takes precedence. Restart the API after changing XML. No artwork, account data or database changes ship with this block.

Run the integration suite including AssetRecoveryTests. Check the PNG dimensions, transparent margins, HEAD length, original precedence, malformed dimensions, conflicting declarations and unindexed map cases. For local validation, compare the entire XML path inventory with the previous responses by status, recovery header and SHA-256. Keep the inventory and PNG files out of Git.

The optional local sign editor pack covers 56 title glyphs. Match the XML character code, including the historical C_breve filename for U+011E and I2 for U+0130. Title glyphs have separate paths from both directions of the map letters. Verify transparent margins and both dotted I sprites. The local artwork is approximate.

Startup reads gameSettings.xml and craft_collections.xml with read-only access. In Docker, verify startup with the webroot mounted read-only and the key and log folders writable separately.
