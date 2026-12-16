# Lab 65 | Distinct mission stages

Twenty mission routes previously shared an icon with another stage. Use the matching unnumbered 64 px local artwork for glass factories (four colors, two stages each), cruise director (four), city sign (three), national park tree (three) and Equality Plaza (two). Display the stage of the referenced icon rather than inferring it from a quest ID. The plaza uses the unnumbered source to avoid overlaying its surviving first-stage badge.

The middleware runs on a miss after original, case-insensitive and verified local artwork resolution. It draws the digit in memory without system fonts or downloads and reports `mission-stage` in X-CityVille-Asset. Missing or incorrectly sized sources continue through existing fallback logic. No quest definitions, completion conditions or saves change.

Grouped local checks cover GET, HEAD, priority, image dimensions, the badge area, original file integrity, XML and prior artwork. No images are included in this repository.