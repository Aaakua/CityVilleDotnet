# CityVille 2012 — referencias históricas y fidelidad visual

Revisión 2026-12-10. Fuentes consultadas: separar las guías contemporáneas de Zynga, archivos comunitarios y documentación del servidor restaurado. No copiar imágenes ni textos protegidos al repositorio. La revisión 26346 y sus XML tienen prioridad para confirmar las reglas específicas.

| Evidencia | Fecha / fuente | Prueba o criterio |
| --- | --- | --- |
| Tutorial guiado, construcción, recursos y economía social | [CityVille Explained 1](https://www.gamedeveloper.com/design/-i-cityville-i-explained-part-1), [parte 2](https://www.gamedeveloper.com/design/-i-cityville-i-explained-part-2), 2010 | Cuenta nueva: tutorial, construir, cosechar y visitas sin recompensas inventadas |
| Almacén para reorganizar ciudad | [Zynga Tips and Tricks](https://zyngacityville.wordpress.com/2011/04/26/cityville-tips-and-tricks/), 26 abril 2011 | Guardar/recuperar objetos y conservar unidades |
| Iconos contextuales, suministro, cosecha, mejoras, mantenimiento, hotel y centro comercial | [Zynga Bits & Pieces](https://zyngacityville.wordpress.com/2011/08/18/cityville-bits-pieces-guide/), 18 agosto 2011 | Capturas de estados, distinguir las funciones de cada botón, mantener el arte nativo |
| Inventario con categorías y ampliación en 2012 | [Inventory](https://cityville.fandom.com/wiki/Inventory), wiki comunitaria | Categorías, conteos, materiales y decoración; fecha histórica no implica mismo límite en cada revisión |
| Rotación limitada según objeto, Store, Move, Rotate, Remove; rediseño abril 2012 | [Tools Menu](https://cityville.fandom.com/wiki/Tools_Menu), wiki comunitaria | Probar vistas disponibles, límites originales, almacenamiento y recuperación entre mundos. No forzar cuatro orientaciones |
| Vista previa temporal y tienda renovada julio 2012; categoría de híbridos añadida enero 2013 | [Build Menu](https://cityville.fandom.com/wiki/Build_Menu), wiki comunitaria | No persistir preview; conservar menú 2012 y no introducir categorías de 2013 |
| Downtown, portal único, recursos compartidos, valor/capacidad, excepciones de objetos y objetivos entre mundos | [Blog oficial Zynga](https://zyngacityville.wordpress.com/), guía Downtown y anuncios marzo-abril 2012 | Viajar, trasladar objetos permitidos y comprobar objetivos de ambos mundos; determinar alcance por task XML/SWF antes de sumar todos los mundos |
| Ocultar misiones mediante gestor de objetivos | [Blog oficial Zynga](https://zyngacityville.wordpress.com/), abril-mayo 2012 | Ocultar no equivale a expirar ni completar; preservar progreso |
| Arcoíris: niveles, materiales, estado conservado al retirar | [Blog oficial Zynga](https://zyngacityville.wordpress.com/), marzo 2012 | Conservar nivel al devolver a inventario; comprobar recompensas y puertas por nivel |
| Ferry Marina y Aloha Island; colocación costera/agua y acciones Show Me/Place | [Blog oficial Zynga](https://zyngacityville.wordpress.com/), marzo 2012 | No imponer reglas de terreno genéricas; verificar diálogos y huella |
| Parque temático: negocio y almacenamiento de atracciones | [Theme Park](https://cityville.fandom.com/wiki/Theme_Park), wiki comunitaria | Separar de Parque Nacional, validar slots especiales y atracciones |
| Arte de interfaces de misiones | [CityVille - Zynga, Behance](https://www.behance.net/gallery/4697623/CityVille-Zynga), 2012, resultado indexado; página no accesible en consulta | Referencia por verificar, no copiar ni asumir medidas sin abrir |
| Parque Nacional | [TheGameTech](https://thegametech.blogspot.com/2012/08/guide-to-cityville-national-park.html), agosto 2012, resultado indexado; página no accesible en consulta | Contrastar niveles con XML real, no imponer cifras sin evidencia |

## Regla de aceptación visual

Conservar perspectiva isométrica, paleta, siluetas, iconos, tipografía, animaciones, diálogos y disposición nativa del SWF. El frontend exterior puede modernizarse sin sustituir la experiencia de juego. Una adaptación de textura es una sustitución documentada, no un original recuperado. Comparar original disponible y candidato para escala, capas, anclaje, orientación y estado. No ampliar rotación permitida ni cambiar footprint por una textura. No usar iconos genéricos para ocultar errores funcionales ni completar misiones por ausencia de assets.

## Casos actuales

CV-023: ambas suites candidatas 914/914, pero la protección aislada rechaza entradas apilables que el juego histórico debía recuperar. No integrar hasta validar recuperación legítima; no migrar ni eliminar filas históricas. CV-024: corregida la carga parcial en Move; regresión de recuentos completos aprobada, cliente real pendiente. Los objetivos entre mundos requieren contratos específicos, no se cambian globalmente por una guía. Ver BUG-TRACKER y especificación de ingeniería inversa.

Validación CV-024: 912/912 en ambos candidatos, integrado 2026-12-10. [CVPRIV](https://github.com/Aaakua/CVPRIV/actions/runs/48610967084) / [CityVilleDotnet](https://github.com/Aaakua/CityVilleDotnet/actions/runs/48611186017). CV-023 sigue retenido por compatibilidad histórica.

### CV-025 — integrado

Los iconos PNG donantes que coincidan en ancho y alto con el tamaño solicitado se entregan sin reescalado ni márgenes adicionales, conservando bytes, transparencia y detalle originales. Los donantes de otras dimensiones mantienen la adaptación existente. Se mantiene no-store y la identificación de fallback. Dos pruebas adicionales, 914/914 aprobadas en ambos candidatos; integrado, revisión visual pendiente. No modifica economía, XML ni SWF.

Validación CV-025: 914/914 en ambos candidatos, 0 fallidas y omitidas, integrado 2026-12-10. [CVPRIV](https://github.com/Aaakua/CVPRIV/actions/runs/48613326167) / [CityVilleDotnet](https://github.com/Aaakua/CityVilleDotnet/actions/runs/48613447396). No confundir con las 914 pruebas de la rama de almacenamiento retenida.

### CV-026 — integrado

Validar firma e IHDR PNG y dimensiones del donante antes de decodificar; utilizar los mismos bytes para validar y servir, omitir donantes opcionales ilegibles y conservar el fallback neutral documentado. No alterar archivos originales ni ampliar el conjunto de sustituciones. Dos regresiones para JPEG con nombre PNG y cabecera truncada; 916/916 en ambos candidatos; integrado. Cliente real pendiente.

### Informe de pruebas locales y candidatos, 2026-12-10

CV-026: 916/916 en ambos repositorios, integrado antes de este lote ([privado](https://github.com/Aaakua/CVPRIV/actions/runs/48621395765), [público](https://github.com/Aaakua/CityVilleDotnet/actions/runs/48621523710)). CV-027: el usuario reporta que ¡Al corriente de todo! vuelve a mostrar finalización en cada inicio. Inconsistencia observada: UserDto construía savedQuestSequence con activos que QuestComponent excluía si había fila completada homónima; candidato unifica selección, sin cambiar recompensas, filas ni estados. No se demuestra aún que sea causa única del popup. CV-028: XML original contiene 462 piezas distintas, 435 con icono presente, 415 con initial presente (comparación sin distinguir mayúsculas); 27 tokens sin imágenes tienen icono original de objeto homónimo sin sufijo _token; 20 referencias faltantes cuentan con variante icon/initial del mismo item. Candidato aplica solo al XML visual; conservar originales. CV-029: zorro zoo y parque, atlas SE 51x48 original de 306x288 (36 celdas para 35 frames), textura original 128x128; reparar combinación shader y ambas orientaciones cuando faltan. CV-030: rascacielos marino skyscraper_water_1..6: seis iconos 75x75 originales, ninguna textura SW principal ni animación de nivel 6 en ZIP. Requiere reconstrucción visual proporcional basada en iconos o recuperación auténtica, no usar un edificio ajeno. CV-003 Igualdad y CV-017 Alien Rescue reabiertos por pruebas locales; macro y componentes requieren contraste con XML servido y logs, sprites de los cuatro aliens ausentes, no confundir icono grupal con personaje individual. Ocho regresiones nuevas previstas (924 sobre base 916), sin modificar tiempos, economy, huella o datos. Los candidatos de este lote no están integrados.

### Regresión CV-027: resultado inicial y corrección del fixture

Las ejecuciones iniciales [CVPRIV](https://github.com/Aaakua/CVPRIV/actions/runs/48627916719) y [CityVilleDotnet](https://github.com/Aaakua/CityVilleDotnet/actions/runs/48628263793) terminaron 923/924 (537/538 dominio; 386/386 integración). El constructor de Player crea q_rename_city; la nueva prueba esperaba solo qm_visitor_center aunque ambas misiones legítimas estaban presentes. El duplicado completado estaba correctamente excluido. Se corrige la expectativa del fixture y se refuerza la prueba para conservar ambas misiones, verificar secuencia ordenada, QuestComponent y ausencia del duplicado en otros menús, sin cambiar estados persistidos ni código funcional. Reejecución completa pendiente; no integrar hasta aprobación y mantener validación del popup real abierta.

### CV-027/028/029 — integración aprobada

Las ejecuciones corregidas [CVPRIV](https://github.com/Aaakua/CVPRIV/actions/runs/48628905381) y [CityVilleDotnet](https://github.com/Aaakua/CityVilleDotnet/actions/runs/48628928008) aprobaron 924/924 (538 dominio, 386 integración), sin fallidas ni omitidas. Integradas en legacy2012 y 2012 el 2026-12-10. Validación real de popup, zorro y colecciones pendiente; no alterar registros de jugadores ni recompensas. El caso de almacenamiento CV-023 continúa retenido.

### CV-017 — nave Alien Rescue, integrado

Revisión del ZIP original: los composites mun_ufo_mothership_lv2_SW.png (208x185) y SE.png (204x185) sobreviven, incluyendo sombras y colores; se inspeccionaron visualmente. En las etapas deco_alien_rescue_ship_1..8 las capas de construcción, cúpula y luces faltan. Candidato: reemplazar únicamente grupos static de familia totalmente ausentes con el composite original de la misma orientación y dimensiones verificadas; anclajes aproximados de la sombra original final (-30,-9 SW; -21,-9 SE). No alterar etapas, huella 4x4, misiones, costes ni datos. Cuatro regresiones nuevas aprobadas; 928/928 en ambos candidatos; cliente real y anclaje pendientes. Los cuatro personajes (ocho definiciones) conservan su incidencia abierta, sin atlas confirmado. CV-030: las cuatro vistas por nivel del rascacielos marino usan planted/grown, phase upgrade/wonder; dimensiones visuales varían 137x240 a 178x430, huella lógica 4x4. Los seis iconos originales tienen siluetas distintas; no son atlas ni sprites de mapa. Sin sustitución instalada todavía. CV-003: revisar XML servido y caché (game_config_url usa v=7 fijo), las texturas de componentes siguen ausentes en ZIP; no declarar cerrado. No hay evidencia de que caché sea la causa del fallo reportado.

Validación CV-017 (nave): [CVPRIV](https://github.com/Aaakua/CVPRIV/actions/runs/48630390959) y [CityVilleDotnet](https://github.com/Aaakua/CityVilleDotnet/actions/runs/48630505767), 928/928 (538 dominio, 390 integración), sin fallidas ni omitidas. Integrada el 2026-12-11. Personajes, animaciones y validación visual siguen abiertos.

### CV-031 — versión de configuración visual (integrado)

El game_config_url de la revisión 2012 usaba v=7 constante. La configuración compatible se genera al arrancar, pero el cliente podría reutilizar una versión anterior. Candidato: snapshot inmutable de los bytes generados, hash SHA-256 en la URL, respuesta XML no-store y misma instancia para el arranque y el endpoint. Conservar las rutas explícitas rev y el comportamiento de ZCache; no cambiar XML original ni datos. Cinco regresiones nuevas: hash estable, cambio de URL, copia defensiva, cabecera y flashVars. 933/933 aprobadas en ambos candidatos; integrado. No se ha demostrado que caché sea causa única de Igualdad ni de otros defectos visuales.

### 2026-12-11 — validación local y candidatos CV-030/CV-032

El propietario confirma el zorro correcto; Villa Igualdad y rascacielos marino siguen rotos. El locale_es_ES.swf original confirma hood_agnostic_level1/2 = Villa Igualdad, distinto de macro_equality. Familia neig_neighborhood16: solo icono 75x75; faltan capas static y house1/2/3. Se propone usar un único grupo estático del nivel inferior si existe, o icono original escalado proporcionalmente a un lienzo estimado 320x394; no alterar grupos con capas supervivientes. Los seis iconos originales del rascacielos permiten sprites estáticos del mismo nivel con dimensiones XML originales; se omite solo el atlas opcional del nivel 6 si falta y hay imagen base o icono. Reconstrucciones de baja resolución, no originales recuperados, alineación y aspecto pendientes en cliente. 13 regresiones nuevas, objetivo 946; no integrado. CV-031: 933/933 aprobadas ([privado](https://github.com/Aaakua/CVPRIV/actions/runs/48720287303), [público](https://github.com/Aaakua/CityVilleDotnet/actions/runs/48720428200)), integrado. Sin cambios en estado, huella lógica, datos ni economía.
