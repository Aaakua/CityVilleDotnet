# CV-042


### CV-042 — pistas de esquí (2026-12-12)

Auditoría del ZIP original: deco_ski_slope y mun_ski_slope tienen 7 referencias AnimatedBitmap ausentes por orientación cada uno (28 referencias, 4 rutas únicas). bus_advancedskihill tiene 6 por orientación (12 rutas). Las bases originales exactas de los tres objetos sobreviven en SW y SE. Omitir solo esas rutas explícitas si siguen ausentes después de la recuperación ordinaria de atlas y si la base exacta está presente. No modificar XML fuente, economía, jugabilidad ni SWF. Ocho pruebas nuevas, esperado 998 total. Candidato no integrado, render real pendiente. CV-041 aprobado por CI e integrado; validación Compose real pendiente.

Validar ambos ángulos y funcionamiento original. No se recuperan animaciones que ya no existen.
