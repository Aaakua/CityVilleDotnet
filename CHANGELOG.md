# Changelog — restauración CityVille 2012

Los cambios integrados se distinguen de candidatos. Mantener créditos, GPL-3.0 y archivos originales. Consultar [registro de bugs](docs/BUG-TRACKER.md), [manual](docs/CITYVILLE-2012-RESTORATION.md) y [especificación de ingeniería inversa](docs/CITYVILLE-2012-REVERSE-ENGINEERING.md).

## 2026-12-10 — línea base integrada

### Correcciones
- CV-001: orden correcto de validación del coste de mejoras múltiples, sin cambiar cobro.
- CV-002/CV-003/CV-004/CV-005: recuperación automática de iconos indexados en XML, Equality District, mixed_tree y panda_balloon; original tiene prioridad.
- CV-008: reutilización de grupos visuales estáticos simples con geometría y anclajes de una orientación superviviente.
- CV-019: CI privado en legacy2012 sin importación de main.
- Créditos ampliados con referencias a besuper, AllGamersRD17 y Zynga; GPL y autores existentes conservados.

### Pruebas
- 883 -> 890 -> 895 -> 902 aprobadas; 537 dominio y 365 integración. Sin omitidas ni fallidas. 14 warnings FluorineFX conocidos.
- Validación posterior a integración [privada](https://github.com/Aaakua/CVPRIV/actions/runs/48604372575) y [pública](https://github.com/Aaakua/CityVilleDotnet/actions/runs/48604382622).
- Visual real y mecánicas pendientes según tracker. No cambios en tiempos, balance, datos de usuarios ni assets originales.

### Documentación
- Manual maestro, especificación funcional/no funcional de ingeniería inversa, registro de bugs y este historial. Actualizar cuando se integren mejoras.

## 2026-12-10 — CV-009 integrado

- Validación de cabecera PNG IHDR de atlas opcionales y tolerancia a errores de lectura; no modificar grupos con múltiples assets de calidad. 7 pruebas nuevas; 909/909 aprobadas en ambos candidatos antes de integrar. No se valida decodificación completa ni se altera gameplay.

## 2026-12-10 — CV-021/CV-022 integrados

Rechazar Build tras completar etapas y alias duplicados en mejoras múltiples antes de mutar. Dos regresiones nuevas, 911/911 aprobadas antes de integrar. Sin cambios en coste de lote.

Validación CV-021/CV-022: 911/911 en ambos candidatos, 0 fallidas/omitidas, 14 warnings conocidos. [CVPRIV](https://github.com/Aaakua/CVPRIV/actions/runs/48607213748) / [CityVilleDotnet](https://github.com/Aaakua/CityVilleDotnet/actions/runs/48607352579). Integrados 2026-12-10; prueba en cliente real pendiente.

## 2026-12-10 — investigación histórica

CV-023: 914 pruebas candidatas aprobadas, integración retenida por compatibilidad de almacén. CV-024: detectado recálculo de misiones con mundo parcial al mover. Añadido catálogo de [referencias históricas](docs/HISTORICAL-FIDELITY.md). Sin cambios funcionales en esta entrega documental.

### CV-024 — integrado

Move carga el mundo activo completo, relaciones de objetos y recursos necesarios para recalcular objetivos. Se añade una regresión SQL que mueve un objeto ajeno y conserva el recuento de otros edificios, además de incrementar moveByName. 912/912 pruebas aprobadas en ambos candidatos antes de integrar; revisar coste de consultas y semántica entre mundos antes de ampliarla.

Validación CV-024: 912/912 en ambos candidatos, integrado 2026-12-10. [CVPRIV](https://github.com/Aaakua/CVPRIV/actions/runs/48610967084) / [CityVilleDotnet](https://github.com/Aaakua/CityVilleDotnet/actions/runs/48611186017). CV-023 sigue retenido por compatibilidad histórica.

### CV-025 — integrado

Los iconos PNG donantes que coincidan en ancho y alto con el tamaño solicitado se entregan sin reescalado ni márgenes adicionales, conservando bytes, transparencia y detalle originales. Los donantes de otras dimensiones mantienen la adaptación existente. Se mantiene no-store y la identificación de fallback. Dos pruebas adicionales, 914/914 aprobadas en ambos candidatos; integrado, revisión visual pendiente. No modifica economía, XML ni SWF.

Validación CV-025: 914/914 en ambos candidatos, 0 fallidas y omitidas, integrado 2026-12-10. [CVPRIV](https://github.com/Aaakua/CVPRIV/actions/runs/48613326167) / [CityVilleDotnet](https://github.com/Aaakua/CityVilleDotnet/actions/runs/48613447396). No confundir con las 914 pruebas de la rama de almacenamiento retenida.

### CV-026 — candidato, no integrado

Validar firma e IHDR PNG y dimensiones del donante antes de decodificar; utilizar los mismos bytes para validar y servir, omitir donantes opcionales ilegibles y conservar el fallback neutral documentado. No alterar archivos originales ni ampliar el conjunto de sustituciones. Dos regresiones para JPEG con nombre PNG y cabecera truncada; objetivo 916 sobre base integrada 914. Pendiente CI y cliente real.
