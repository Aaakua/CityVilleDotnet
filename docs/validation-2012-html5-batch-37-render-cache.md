# validation-2012-html5-batch-37-render-cache

I added a viewport render cache preserving painter order, projected objects, footprints, visible terrain polygons, visual classification and sprite rectangles. Animation-only ticks traverse visible entries and reuse source frames by path/grid/FPS; tall sprites remain visible and schematic fallback remains available. Camera, canvas size, snapshot and sprite changes invalidate the cache. Five new Node tests. Real FPS and Flash anchor parity are not measured; no save writes.

I used AI assistance. CI pending.
