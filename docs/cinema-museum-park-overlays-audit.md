# CV-040 — auditoría de capas visuales


### CV-040 — cine nocturno, museo flotante y parque Halloween (2026-12-12)

Auditoría directa del ZIP original: 18 referencias AnimatedBitmap ausentes en bus_night_movie_theater (SW10/SE8), 22 en deco_floating_museum y mun_floating_museum (SE11 cada uno; SW conserva sus atlas), 20 en hall_mun_ghoulish_amusement_park (10 por orientación). Bases originales presentes. Se preservan originales y atlas recuperados por el algoritmo previo; únicamente se omiten referencias permitidas todavía ausentes cuando la base exacta está presente. No se modifican economía, SWF, lógica ni XML fuente. Ocho regresiones, esperado 990 pruebas. Candidato separado de CV-023/CV-039; no integrar hasta CI. Estadio europeo CV-036 confirmado por usuario en 5221; estas nuevas visuales aún requieren cliente real.

Los 60 son referencias, no archivos únicos ni necesariamente 60 supresiones: los atlas SW del museo pueden recuperarse por orientación con la validación existente. No se reconstruye arte inexistente. Validar ambas orientaciones, icono y funcionamiento original en el cliente.
