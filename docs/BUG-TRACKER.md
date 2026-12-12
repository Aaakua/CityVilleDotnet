# Registro de bugs y validaciones de CityVille 2012

Actualizado 2026-12-10. Estados: investigación, candidato, CI aprobado, integrado, validación visual pendiente, verificado en juego. No cerrar por compilar. Cada cambio debe actualizar este documento, CHANGELOG.md y, cuando cambie arquitectura o reglas, el manual y la especificación de ingeniería inversa.

| ID | Prioridad | Incidencia / evidencia | Estado / siguiente paso |
| --- | --- | --- | --- |
| CV-001 | Alta | BuyUpgradeBuildings devolvía InvalidData en lugar de InvalidState si no había cashCost | Integrado, regresión aprobada; conservar cobro de lote hasta evidencia |
| CV-002 | Alta | Misiones rosa: iconos faltantes; 1.388 referencias sin candidato en auditoría | Parcial, recuperación automática y 19 nuevas pruebas aprobadas; auditar causas funcionales |
| CV-003 | Alta | Distrito Igualdad: macro y componentes con texturas perdidas | Parcial, iconos integrados; validar geometría y cadena en SWF |
| CV-004 | Alta | Parque Nacional nivel 4: faltan vistas; cosecha y misión pendientes | Parcial, iconos integrados; comprobar efectos y contadores; no alterar tiempos |
| CV-005 | Alta | q_roadside_attract_3: mediciones/socios y diálogo | Investigación: PartnerBuildDataService, MeasureDelegate; no fabricar mediciones |
| CV-006 | Alta | q_factory_municipal_1: Show Me/Place bloquea UI | Investigación: GlassFactoryBuildableDoober.xml y DowntownFactory.xml ausentes; no inventar diálogo |
| CV-007 | Media | WonderCraft: planos, madera, cabecera y SWF ausente | Parcial: variantes 75/64; revisar rutas y UI, no fabricar SWF |
| CV-008 | Alta | Geometría al reutilizar orientación | Integrado, 5 regresiones aprobadas; visual pendiente |
| CV-009 | Alta | Atlas: formato inválido/archivo que desaparece puede interrumpir arranque | Integrado, 7 regresiones aprobadas; cabecera IHDR, IO y múltiples atlas; decodificación completa y SWF pendientes |
| CV-010 | Alta | Colocación/movimiento no valida todas las colisiones | Investigación: excepciones, agua, macro, puentes, tamaño y rotación |
| CV-011 | Alta | Mejoras: requisitos crew/población y alias de IDs | Investigación, verificar SWF antes de alterar economía |
| CV-012 | Alta | Expiración de misiones activas basada en nombres de cliente | Investigación: confirmar semántica original de CheckInvalidQuests y fechas |
| CV-013 | Media | Tienda de monedas/CV Cash | Pendiente, controles Flash; conservar moneda interna |
| CV-014 | Media | Clasificación estacional y fechas incoherentes | Investigación histórica, no cambiar fechas automáticamente |
| CV-015 | Alta | Recolección infinita/ciclos cortos (15 objetos auditados) | Solo investigación, prohibida modificación |
| CV-016 | Media | FluorineFX: 14 warnings, SYSLIB0054 y CA2022 | Investigación separada con regresiones AMF |
| CV-017 | Media | Globos, represa, eléctrica, rescate alien, árboles de invierno, tren, rascacielos acuáticos, vecindario 16 | Sustitutos parciales y casos pendientes, ver auditorías originales |
| CV-018 | Alta | Fábrica de vidrio, alas y objetivos Downtown | Parcial; verificar capas, mundo completo y requisitos |
| CV-019 | Media | CI privado no ejecutaba pruebas de legacy2012 | Integrado, workflow privado de solo lectura, 902/902 |
| CV-020 | Media | Assets con case incorrecto y rutas alternativas | Parcial; resolver originales sin ambigüedad, no confundir fallback con original |

| CV-021 | Alta | Build acepta otra etapa tras alcanzar AtGate | Integrado: rechazo antes de gastar energía; 911/911 CI |
| CV-022 | Alta | IDs temporal y permanente pueden resolver al mismo edificio en mejoras múltiples | Integrado: identidad persistida antes de cobrar; 911/911 CI |

| CV-023 | Alta | PlaceFromStorage puede consumir sin colocar; agrupación de StoredObject y Clone incompleto | 914/914 en candidato, integración retenida: recuperación legítima de apilables pendiente |
| CV-024 | Alta | Move carga solo objeto movido y motor recalcula objetivos con mundo parcial | Integrado: recuento y moveByName verificados por CI; cliente y rendimiento pendientes |

| CV-025 | Media | Iconos originales de tamaño compatible se reescalan innecesariamente y pierden nitidez | Integrado: conserva bytes originales; 914/914 CI |

| CV-026 | Media | Donante de icono ilegible, truncado o con extensión PNG incorrecta puede causar fallo o respuesta MIME incorrecta | Integrado: 916/916; validación de donante PNG |

| CV-027 | Alta | Popup de misión terminada reaparece al iniciar | Reabierto por propietario: popup sigue apareciendo; investigar qf_electric_company |
| CV-028 | Alta | Colecciones sin imágenes | Integrado: 27 tokens y 20 variantes; 924/924; comprobar SWF |
| CV-029 | Alta | Zorro muestra cuadro transparente | Verificado en juego por el propietario: zorro correcto |
| CV-030 | Alta | Rascacielos marino roto | Investigación: seis iconos originales; sprites de mapa ausentes |

| CV-031 | Alta | Identificador fijo del XML visual puede permitir reutilización de configuración anterior | Integrado: 933/933; verificar cliente |

| CV-032 | Alta | Villa Igualdad (hood_agnostic_level1..3), sprites neig_neighborhood16 ausentes | Integrado, 946/946; prueba visual pendiente |

| CV-033 | Media | Catálogo contiene enlaces y dependencias remotas | Integrado, 956/956; navegador pendiente |

| CV-035 | Mejora | Interruptor de modo oscuro en frontend HTML | Integrado: 962/962; revisión visual pendiente |

## Registro de validación

- 883/883 inicial; 890/890 iconos; 895/895 orientaciones; 902/902 iconos de cadenas.
- 902/902 después de integración: [CVPRIV](https://github.com/Aaakua/CVPRIV/actions/runs/48604372575) / [CityVilleDotnet](https://github.com/Aaakua/CityVilleDotnet/actions/runs/48604382622).
- No se ha confirmado aquí el render de la ciudad del propietario. Registrar cada prueba local con ID de bug, objeto/misión, mundo, etapa, commit, pasos, resultado esperado/real, log AMF y cabecera X-CityVille-Asset. No publicar datos privados.

- CV-009: 909/909 en ambos candidatos ([privado](https://github.com/Aaakua/CVPRIV/actions/runs/48606045889), [público](https://github.com/Aaakua/CityVilleDotnet/actions/runs/48606132805)); integrado 2026-12-10.

Validación CV-021/CV-022: 911/911 en ambos candidatos, 0 fallidas/omitidas, 14 warnings conocidos. [CVPRIV](https://github.com/Aaakua/CVPRIV/actions/runs/48607213748) / [CityVilleDotnet](https://github.com/Aaakua/CityVilleDotnet/actions/runs/48607352579). Integrados 2026-12-10; prueba en cliente real pendiente.

- CV-023 candidato: [privado](https://github.com/Aaakua/CVPRIV/actions/runs/48609480424) / [público](https://github.com/Aaakua/CityVilleDotnet/actions/runs/48609603076), 914/914 ambos. No integrado por riesgo de bloquear apilables legítimos. Base integrada 911.

### CV-024 — integrado

Move carga el mundo activo completo, relaciones de objetos y recursos necesarios para recalcular objetivos. Se añade una regresión SQL que mueve un objeto ajeno y conserva el recuento de otros edificios, además de incrementar moveByName. 912/912 pruebas aprobadas en ambos candidatos antes de integrar; revisar coste de consultas y semántica entre mundos antes de ampliarla.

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

### 2026-12-11 — CV-030/CV-032 integrados y revisión de CV-027

Las ejecuciones definitivas [privada](https://github.com/Aaakua/CVPRIV/actions/runs/48722894876) y [pública](https://github.com/Aaakua/CityVilleDotnet/actions/runs/48722952550) aprobaron 946/946, sin fallos ni omitidas. Integradas las reconstrucciones estáticas de Villa Igualdad y rascacielos marino; render real pendiente. Zorro confirmado por el propietario. El nuevo log local es anterior a esta integración y confirma pérdidas de atlas de familia alien, plataformas, NPC paraguas, Susie, recompensas gráficas de fábrica y WonderCrafting.swf. No publicar identificadores de jugadores. CV-027 continúa abierto: la captura de la misión con 600 premium_goods y 7000 gold coincide con qf_electric_company del XML original. No se confirma el estado persistido de la misión ni el origen exacto del popup. StreakData registra progreso y PingFeedQuests procesa finalización. QuestRewards no interpretaba premium_goods. Investigación de persistencia y contrato AMF pendiente; no modificar filas históricas ni otorgar premios retroactivos.

### Política de reconstrucción de assets perdidos

Original exacto > variante auténtica > adaptación de geometría > reconstrucción propia documentada. Registrar item, ruta, evidencia, fuente, dimensiones, orientación, anclaje, estado, hashes, licencia y validación. Mantener reconstrucciones separadas y servirlas solo si el original no está presente. Preferir composición estática al perder animaciones; no presentar arte generado como original histórico. No utilizar un SWF genérico como prueba de implementación de un diálogo perdido. Investigar contratos y construir la funcionalidad por separado. Validar transparencia, atlas, silueta, tamaño, offsets, estados, prioridad del original y apariencia dentro del SWF. No publicar assets de terceros sin permiso.

### CV-027 — persistencia y diagnóstico (integrado)

Se incorpora el atributo premium_goods al modelo QuestRewards y se concede mediante AddPremiumGoods exclusivamente en la finalización normal, sin cambiar recompensas definidas ni aplicar premios retroactivos. PingFeedQuests registra estado, progreso y compras de qf_electric_company antes y después de guardar, sin identificadores personales. Dos regresiones SQL con fixture mínimo del premio original (600 premium goods, 7000 gold): finalización persistida, secuela única y premio único tras recargar; una misión ya completada no recibe premio retroactivo. 948/948 aprobadas en ambos candidatos; integrado. Las pruebas no reproducen la animación ni el diálogo Flash, y no demuestran aún que el popup quede resuelto. Mantener CV-027 abierto.

### 2026-12-11 — CV-027 y catálogo local (CV-033)

CV-027: ambas ejecuciones [privada](https://github.com/Aaakua/CVPRIV/actions/runs/48724538691) y [pública](https://github.com/Aaakua/CityVilleDotnet/actions/runs/48724555665) aprobaron 948/948, sin fallidas, omitidas ni errores de compilación. Integrado el soporte de premium_goods y diagnóstico de qf_electric_company. Popup real aún abierto, no se conceden recompensas retroactivas.

CV-033: el propietario prohíbe enlaces de terceros y dependencias externas en el catálogo. Las fuentes se conservan exclusivamente como evidencia en documentación técnica, no como enlaces de la interfaz. El candidato presenta resúmenes históricos propios y fechas locales, resuelve iconos del XML (incluida herencia declarada y diferencias de mayúsculas), rechaza rutas remotas o inseguras y marca imágenes ausentes sin usar arte ajeno. Layout dedicado con Bootstrap e iconos ya presentes en wwwroot, sin CDN, fuentes remotas ni scripts; política de seguridad de contenido local. No cambia disponibilidad ni datos de juego. Se añaden ocho casos de regresión; objetivo 956 sobre 948. Integrado tras 956/956 en ambos repositorios (CV-033). El alcance de la eliminación de dependencias remotas es el catálogo; otros layouts requieren auditoría independiente.

### 2026-12-11 — CV-033 integrado

El catálogo local aprobó 956/956 casos en [CVPRIV](https://github.com/Aaakua/CVPRIV/actions/runs/48725747653) y [CityVilleDotnet](https://github.com/Aaakua/CityVilleDotnet/actions/runs/48725776547); sin fallos ni omitidas. Integrado en legacy2012 y 2012. Verificación real del navegador y ausencia de solicitudes externas pendiente. Las fuentes externas se conservan exclusivamente en documentación, no en la interfaz del catálogo. No cambia la disponibilidad histórica ni el juego.

### 2026-12-11 — CV-035, tema oscuro del portal (integrado)

Interruptor accesible claro/oscuro en los layouts de juego, catálogo, acceso y administración. El tema claro sigue siendo predeterminado; se conserva la elección local por navegador (cityville.portal.theme), se sincronizan pestañas y se admite almacenamiento deshabilitado durante la sesión. CSS y JS locales; catálogo permite scripts exclusivamente del mismo origen. No se modifica Game.2012.swf, su renderizado, assets, mecánicas, datos ni economía. Se añaden seis pruebas Node (estado inicial, persistencia, sincronización, almacenamiento bloqueado y contrato de layouts); se mantienen las 956 pruebas .NET de la base integrada. CI aprobado en ambos repositorios; comprobación visual real pendiente. CV-034 obtuvo 960/960 en ambos candidatos, pero permanece separado hasta verificar el comportamiento de WonderCraft ante el SWF faltante.

Validación CV-035: 956/956 .NET y 6/6 Node (962 pruebas en cada repositorio), 0 fallos, 14 advertencias conocidas. [CVPRIV](https://github.com/Aaakua/CVPRIV/actions/runs/48727763311) / [CityVilleDotnet](https://github.com/Aaakua/CityVilleDotnet/actions/runs/48727991721). Integrado el 2026-12-11. Pruebas visuales en navegador pendientes; no se modifica SWF. CV-034 permanece separado (960/960 en candidato) hasta comprobar WonderCraft.


### CV-036 — candidato, estadio europeo

28 capas de animación ausentes (17 SW, 11 SE); default.png morado. Reparación específica tras recuperar atlas, preservando base, capas originales o recuperadas y mecánicas. Seis regresiones; CI y cliente real pendientes. Ver [auditoría](euro-stadium-overlay-audit.md).


### CV-036 — integrado, 2026-12-11

CI confirmado en ambos candidatos: 962 .NET + 6 Node = 968/968, cero fallidas/omitidas, cero errores y 14 advertencias conocidas. [Privado](https://github.com/Aaakua/CVPRIV/actions/runs/48825195795) / [Público](https://github.com/Aaakua/CityVilleDotnet/actions/runs/48825237445). Integración fast-forward de los mismos commits aprobados en legacy2012 y 2012. Verificación en el cliente real y ejecución posterior en ramas principales pendientes. No se modifica economía ni recursos originales.


### CV-037 — candidato, discoteca de cristal Downtown

Auditoría del ZIP: 64 referencias de capas faltantes en dos variantes y dos orientaciones, incluidas repeticiones; base original presente. Reparación selectiva después de recuperación de atlas, siete regresiones. CI y validación en cliente pendientes. Ver [auditoría](glass-dance-overlays-audit.md).


### CV-037 — integrado, 2026-12-11

CI de candidatos confirmado: 969 .NET + 6 Node = 975/975 en cada repositorio, cero fallidas/omitidas y errores; 14 advertencias conocidas. [Privado](https://github.com/Aaakua/CVPRIV/actions/runs/48826301734) / [Público](https://github.com/Aaakua/CityVilleDotnet/actions/runs/48826342630). Integración fast-forward de commits aprobados; comprobación del cliente y CI de ramas finales pendientes. CV-036 ya aprobó CI posterior a integración en ambas ramas. Se mantiene la ausencia de animaciones como limitación documentada.


### CV-038 — candidato, Área 51 y recepción cosmopolita

ZIP/XML: 24 referencias de animación ausentes en Área 51 nivel 5, 28 en recepción cosmopolita, con base original presente en ambas orientaciones. Lista exacta de rutas, siete regresiones; sin alterar niveles inferiores ni otros objetos. CI y cliente real pendientes. Ver [auditoría](area51-wedding-overlays-audit.md).


### CV-038 — integrado, 2026-12-11

CI de candidatos confirmado: 976 .NET + 6 Node = 982/982 en cada repositorio, cero fallidas/omitidas, cero errores; 14 advertencias conocidas. [Privado](https://github.com/Aaakua/CVPRIV/actions/runs/48829187505) / [Público](https://github.com/Aaakua/CityVilleDotnet/actions/runs/48829232749). Integración fast-forward de commits aprobados. CI de ramas finales y render real pendientes. CV-037 aprobó CI de ambas ramas finales, incluidas sus actualizaciones documentales. No se reconstruyeron las animaciones perdidas.


### CV-023 — segundo candidato, recuperación de apilables estáticos

Confirmado en código: guardado apilable sin StoredObject, retirada descuenta sin crear objeto. Candidato limitado a decoración, carretera, acera y aparcamiento con clase XML inequívoca; no descuenta casos no reconstruibles ni duplica snapshots agrupados. Cinco regresiones; CI pendiente. **Retenido** hasta validar clases restantes y compatibilidad cliente/estado histórico. Ver [auditoría](storage-static-recovery-audit.md). CV-027 permanece abierto.


### CV-023 — segunda iteración, 2026-12-11

Primera iteración aprobada en ambos candidatos: 981 .NET + 6 Node = 987/987, cero fallos/omitidas/errores, 14 advertencias conocidas. [Privado](https://github.com/Aaakua/CVPRIV/actions/runs/48830641725) / [Público](https://github.com/Aaakua/CityVilleDotnet/actions/runs/48830683002). Segunda iteración experimental: reanexar snapshot único de residencia/negocio ordinario no vinculado en vez de Clone, conservar identidad SQL y entidades dependientes, asignar nuevo identificador local igual que antes; impedir agrupación destructiva al guardar un segundo objeto con estado bajo la misma clave. Tres nuevas regresiones SQL. **No integrar aun con CI verde:** bloqueo temporal de segundos objetos legítimos, clases especiales, identidad AMF, referencias de mundo y agrupación histórica requieren solución adicional; no migrar ni reparar datos por inferencia. Cliente real pendiente.


### CV-023 — tercera iteración, 2026-12-11

Segunda iteración aprobada: 984 .NET + 6 Node = 990/990, sin fallidas/omitidas ni errores, 14 advertencias conocidas ([privado](https://github.com/Aaakua/CVPRIV/actions/runs/48832039642), [público](https://github.com/Aaakua/CityVilleDotnet/actions/runs/48832091369)). Ingeniería inversa directa del SWF 2012 (DoABC, no se redistribuye código): GMPlaceFromStorage.completeObjectDrop agrega storageType, storageKey e itemIndex; getItemFromStorage llama getItemBySlot(nombre, índice; negativo se normaliza a cero). BaseStorageUnit.add añade al final del vector para no apilables; getItemBySlot indexa ese vector; TMoveFromStorage.perform llama signedWorldAction('placeFromStorage', params). El backend ignoraba itemIndex y sobrescribía vectores por nombre. Candidato: fila independiente por edificio ordinario no vinculado, vector AMF por nombre ordenado por ID de fila (orden de inserción), recuperación por índice y eliminación de la fila exacta. Dos casos adicionales, incluyendo índice ausente/incorrecto y prueba de mapeo AMF; total esperado 992. Datos agrupados históricos y mezclas no se reparan por inferencia. **Retenido**: comprobar cliente real, concurrencia, clases especiales, límites de almacén y orden de envío; no desplegar ni migrar datos. Base principal 982/982, CI posterior confirmado en ambas ramas.


### CV-023 — cuarta iteración, 2026-12-11

Tercera iteración aprobada en ambos repositorios: 986 .NET + 6 Node = 992/992; cero fallidas/omitidas/errores, 14 advertencias conocidas. [Privado](https://github.com/Aaakua/CVPRIV/actions/runs/48850296448) / [Público](https://github.com/Aaakua/CityVilleDotnet/actions/runs/48850344788). Revisión adicional: SendToStorage permitía borrar apilables no reconstruibles; política compartida de guardado/recuperación para cuatro clases estáticas, rechaza además estado/nombre/contador/vínculo no representable. InitUser y PreloadWorld cargan snapshots y contadores para DTO, sin modificar datos históricos. Tres casos de rechazo y una regresión de respuesta AMF de PreloadWorld. Esperadas 996 pruebas. **Retenido**: la protección no restaura todavía objetos complejos, ni garantiza concurrencia, capacidad, todos los datos dependientes, OpenWorld/LoadWorld ni comportamiento del SWF real. No integrar mientras subsistan regresiones de compatibilidad. No modificar economía, SWF, datos ni repositorios de referencia.


### CV-023 — quinta iteración, 2026-12-11

Cuarta iteración aprobada en ambos repositorios: 990 .NET + 6 Node = 996/996, cero fallidas/omitidas/errores, 14 advertencias conocidas. [Privado](https://github.com/Aaakua/CVPRIV/actions/runs/48852137841) / [Público](https://github.com/Aaakua/CityVilleDotnet/actions/runs/48852184362). OpenWorld y LoadWorld omitían inventario en la consulta del DTO de retorno al mundo. Candidato carga filas, snapshot y contadores solo para propietario autenticado; PreloadWorld restringe la carga ampliada de la iteración anterior al propietario y conserva la carga anterior del visitante. Cuatro regresiones de respuesta AMF (propietario/visitante en LoadWorld y OpenWorld), sin cambios de esquema ni datos históricos. Esperadas 1000 pruebas. **Retenido:** no se ha validado aún el cambio real de mundo en Flash, almacenes ausentes en mundo activo, capacidad, concurrencia ni recuperación de clases especiales. No integrar por cifra de pruebas. Base principal 982.


### CV-023 — laboratorio independiente, 2026-12-11

Quinta iteración aprobada: 994 .NET + 6 Node = 1.000/1.000 en ambos candidatos, cero fallos/omitidas/errores, 14 advertencias conocidas ([privado](https://github.com/Aaakua/CVPRIV/actions/runs/48853126878), [público](https://github.com/Aaakua/CityVilleDotnet/actions/runs/48853172864)). Se añade laboratorio Compose independiente en loopback 5222, DB/volúmenes/red/archivos separados, contraseña aleatoria, cookie de identidad específica y guía manual. No se ha ejecutado el stack real en el equipo del propietario. CV-023 retenido, rama principal intacta. Ver docs/local-lab.md.


### CV-039 — FTUE/tienda del laboratorio, 2026-12-12

Reporte manual: estadio europeo confirmado visualmente en 5221; en 5222 (20d7b76) ciudad nueva nivel 1 carga, tutorial ausente en SWF2ES y Ruffle; tienda con categorías sin traducir y deformación de banner. Log: aplicación y Samantha inicializadas; registro HTTP 302, initUser/onInteractive/preloadWorld en ambos, sin completeTutorial ni excepción AMF visible; antiforgery key mismatch previo al registro; SQL 18456 state 38 inicial seguido de creación CityVilleLab. Configuración de experimentos igual a rama base y referencia besuper; cv_disable_startup_popups=1, cv_suppress_idle_dialogs=1, cv_market_3=3. No se atribuye causalidad todavía. Candidato añade controles A/B opt-in por configuración de laboratorio, log de IsNew/FirstDay/Level/QuestCount, cookie antiforgery propia, 6 pruebas. Sin cambiar SWF, economía ni completar tutorial. Mantener CV-023 retenido; no modificar principal. Probar por separado /Game?labtest=popups, /Game?labtest=market, /Game?labtest=original (XML original; visuales reparados pueden reaparecer defectuosos temporalmente). Volver a /Game para configuración habitual. Esperadas 1006 pruebas; validación real pendiente.


### CV-039 — segunda revisión, 2026-12-12

Validación manual negativa de las tres variantes. CI anterior verde en ambos candidatos (48940850395 / 48940872281), sin demostrar compatibilidad real. Diagnóstico de servidor: cuatro InitUser con IsNew=true, FirstDay=true, Level=1, Quests=1, sin completeTutorial; visita Samantha sí llega a openWorld. Consola SWF2ES: ReferenceError #1056, cuatro HTTP 302 al solicitar WildernessClientData2.txt; portal-theme.js/css 404. ZIP original del propietario: contiene únicamente WildernessClientData14.txt, no Data2; SWF y settings.amf.z coinciden por SHA256 con el diagnóstico. No se inventa terreno ni se sustituye Data2 por Data14. Se corta redirección para ese recurso exacto y se permite recuperar bytes originales si existen; si no, 404 explícito. Banner market2_promoPanel.summeradventure.jpg ausente en ZIP y logs; default.jpg mide 40x40, los 27 paneles conservados miden 207x331. Se genera fondo neutro JPEG a esa dimensión exclusivamente para la ruta faltante, no es arte recuperado ni oferta nueva. Se montan los dos archivos de tema del repositorio directamente en Compose del laboratorio (el bind de wwwroot externo ocultaba los publicados). Cuatro regresiones añadidas; esperado 1010. No afirmar tutorial reparado: falta Data2 original, analizar #1056 con traza completa y revisar contrato FTUE. Mantener candidato aislado y principal intacto. No publicar archivos del diagnóstico ni identificadores del jugador.


### CV-039 — tercera revisión, 2026-12-12

CI previo 1010/1010 (1004 .NET + 6 Node), ambos candidatos, 14 advertencias conocidas. Auditoría directa del gameSettings.xml del ZIP: guides/guide name=Intro trigger=NewUser ejecuta Function(trackCounter FTUE), TutorialStart, DisplayMask, WaitForWilderness percent=50 y Notify Welcome. El log del cliente muestra cuatro errores de carga de WildernessClientData2.txt durante WildernessSim.loadWildernessData. Hipótesis: la espera del terreno impide llegar a Welcome; no confirmada aún en cliente. Se añade exclusivamente al lab un snapshot independiente con hash y no-store, activado por /Game?labtest=wilderness, que omite solo el WaitForWilderness exacto de Intro tras verificar contexto y deja todos los demás pasos. No se completa tutorial ni se inventa terreno, no se altera XML original ni estados. Si el XML no coincide, conserva configuración normal. Seis pruebas; esperado 1016. Probar con labsdemo, observar bienvenida, no continuar si falla terreno o aparece un nuevo error. Volver a /Game para restaurar configuración habitual. CV-023 y CV-039 permanecen retenidos.


### CV-039 — verificación de entrega de experimento D (2026-12-12)

CI confirmado: 1010 .NET + 6 Node = 1016/1016 en ambos repositorios, cero fallos/omitidas/errores y 14 advertencias conocidas (48996140936 / 48996115498). XML del ZIP reabierto: raíz settings, guides/guide Intro NewUser, acción WaitForWilderness percent=50, precedida de DisplayMask y seguida de Notify/notify Welcome. Se añade tools/check-local-lab-probe.ps1 en rama independiente basada en el candidato aprobado: GET únicamente al loopback 5222, muestra estados de recursos y comprueba que ambos XML difieren solo por la espera exacta; no imprime los cuerpos, cookies, credenciales ni estado del jugador. Ejecutar desde el laboratorio con powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\check-local-lab-probe.ps1. La ausencia del XML experimental no cuenta como prueba negativa del tutorial. Script pendiente de ejecución real en Windows; no cambia partida. También excluye respaldos de Git y Docker. Mantener rama de laboratorio aprobada sin cambios hasta validar este candidato.


### CV-039 — validación real y compatibilidad automática de laboratorio (2026-12-12)

El usuario confirma que el experimento D solucionó el bloqueo. Registro local, sin identificadores: 16:36:37 UTC IsNew=true FirstDay=true nivel1; 16:37:22 UserService.completeTutorial; 16:39:49 IsNew=false FirstDay=false nivel2; 16:41:43 completeWelcomeTrainOrder. El terreno continúa en 404 y #1056 sigue presente; ambos XML, CSS, JS y panel neutro responden HTTP 200. El script falló en LoadXml, probable conversión de respuesta binaria a string: ahora lee RawContentStream con XmlReader y BOM, sin DTD, con autoprueba Windows PowerShell. El nivel250 posterior no se toma como evidencia de progresión normal. Nuevo candidato: en Lab únicamente, con configuración AutoIntroWilderness y sin parámetro labtest, seleccionar el snapshot que omite la espera exacta si falta Data2; si existe (incluyendo variación de mayúsculas), conservar espera. labtest=baseline conserva control original; otros experimentos siguen independientes. No modificar DB, no inventar terreno ni completar tutorial en servidor. Seis regresiones .NET nuevas y autoprueba Windows; esperado 1022 pruebas habituales + autoprueba. Validación con cuenta nueva y persistencia pendientes antes de cualquier traslado a principal. Nuevas faltas: promo deco_builder_gold, iconos de misiones y puentes, recursos de aeropuerto y sonido; se investigan aparte. No publicar logs originales.


### CV-039 — segundo panel de mercado (2026-12-12)

Log real de laboratorio: deco_builder_gold.jpg ausente y sustituido por default.jpg. ZIP original confirma ausencia del archivo; se amplía la excepción del panel neutro JPEG 207x331 solo a esa ruta exacta, manteniendo prioridad de archivo original, sin inventar ofertas ni cambiar catálogo. Dos casos nuevos de regresión; esperado 1024 pruebas habituales y autoprueba Windows. Candidato separado, sin modificar rama de lab ya aprobada. CV-039 compatibilidad automática y diagnóstico XML ya aprobados (1022/1022 + Windows en ambos) e integrados únicamente en las ramas de laboratorio. Validación automática del tutorial con usuario nuevo aún pendiente.


### CV-043 — nueva política de promoción (2026-12-12)

Por instrucción del propietario, las correcciones mecánicas, delicadas y de defectos visuales graves pasan primero por Lab Flash (5222) y requieren verificación real antes de promoción a la versión estable 5221. CV-043 candidato anterior aprobó 1007/1007 en ambos repositorios (49001595467 / 49001627472), pero la sustitución provisional por parejas de barandillas exige comprobar alineación y funcionamiento. Se traslada únicamente ese método y sus 9 regresiones a candidato de laboratorio, sin fusionar ramas ni cambiar estados, economía o XML fuente. Esperado 1033 pruebas habituales más autoprueba Windows. Los iconos de puente y recursos no recuperados siguen pendientes. Remaster HTML5 separado: rama remaster-2012-html5, puerto 5223, base de datos de prueba propia. CI previo de paneles del lab 1024/1024 más Windows en ambos (49001720428 / 49001686187), integrado en rama de laboratorio. Sin promoción de CV-043 a principal hasta prueba manual.
