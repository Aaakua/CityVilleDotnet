# Lab 52 · Market artwork

Twelve reviewed market panels can use local illustrations when the game archive has no original. The package stays outside Git. Each card in local-art-v1 must match its manifest SHA-256, declared dimensions and file encoding. The panel size is 207 × 331 pixels. The original URL, category, button and event conditions are unchanged. A missing local package retains previous fallback behavior.

The new backgrounds and compositions are approximations. The French shop, builder, lake house, market house, Chinese cottage, castle, treasure chest, summer store, subway, tower, pumpkin castle and winter castle use local catalog references. Thematic choices do not establish which models appeared on the historical cards.

Tests cover GET and HEAD for all twelve paths, priority of restored originals, invalid dimensions, stale hashes, incorrect encoding and unreviewed paths.