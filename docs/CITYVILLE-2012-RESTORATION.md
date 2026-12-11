# CityVille 2012 — manual técnico y plan de restauración

Última revisión: 2026-12-10. Documento vivo; describe el estado observado, no certifica que todas las mecánicas estén terminadas.

## Objetivo y reglas

Perfeccionar y preservar el cliente original de 2012 (Game.2012.swf, revisión declarada 26346). No convertirlo en 2013 ni inventar assets perdidos. Mantener identidad visual, Samantha, ciudades, usuarios, inventario, progreso y economía. El código de 2013 y los proyectos externos sirven como referencia, no como migración automática.

- Entorno de pruebas del propietario: Aaakua/CVPRIV, rama legacy2012. Es la primera rama para validar en Windows/Docker.
- Rama pública sincronizada: Aaakua/CityVilleDotnet, 2012.
- besuper/CityVilleDotnet y AllGamersRD17/CityVilleDotnet-AllowGames: solo lectura, incluso si se dispone de permisos. Consultar, comparar y reutilizar código compatible con licencia y atribución. Nunca editar, abrir PR o ejecutar escrituras en los originales.
- Conservar GPL-3.0, avisos y créditos del README, incluido el trabajo de recuperación de la comunidad. Los assets originales pertenecen a Zynga; no se publican ZIP, SWF, datos privados ni credenciales.
- Reparaciones automáticas en backend, reproducibles desde GitHub. Nada de copiar texturas manualmente. Conservar el original y priorizarlo cuando reaparezca.
- Validar en rama candidata, revisar diferencias y resultados completos de CI, integrar de forma incremental los cambios ordinarios aprobados en ambas ramas y dejar que el propietario pruebe el cliente real. No declarar validación visual por una prueba de servidor.
- No cambiar precios, rendimientos, tiempos, fechas ni requisitos sin evidencia y evaluación de impacto. Recolección infinita: investigar únicamente. Consultar decisiones delicadas.

## Arquitectura observada

| Capa | Responsabilidad |
| --- | --- |
| CityVilleDotnet.Api | ASP.NET Core, Razor Pages, identidad, administración, endpoints y servicios AMF, compatibilidad de assets |
| CityVilleDotnet.Common | XML, configuración de objetos, misiones, herencia, enumeraciones y utilidades |
| CityVilleDotnet.Domain | Player, World, WorldObject, Quest, inventarios, colecciones, contratos, población y reglas |
| CityVilleDotnet.Persistence | EF Core y SQL Server, DbContext, migraciones y configuraciones |
| FluorineFX | Serialización/deserialización AMF del cliente Flash |
| test/CityVilleDotnet.Test.Domain | Pruebas unitarias de reglas del dominio |
| test/CityVilleDotnet.Test.Integration | Pruebas de servicios y compatibilidad con SQL Server 2022 por Testcontainers |

Flujo: /Game inicia el cliente con flashVars generadas en Pages/Game.cshtml.cs. El cliente carga Game.2012.swf, gameSettings.compat.xml, questSettings.xml y settings.amf.z. POST /flashservices/gateway.php deserializa AMF, selecciona el handler registrado, aplica reglas del dominio y devuelve AMF. Persistencia en SQL Server. Program.cs aplica migraciones, carga configuraciones originales del servidor y genera el XML visual compatible en memoria; SamanthaSeeder conserva la ciudad de referencia.

El código permite seleccionar revisiones alternativas, pero no son objetivo de esta restauración. No modificar la identidad o rutas del servidor desde opciones del cliente.

## Requisitos y operación local

- Docker Desktop con contenedores Linux, Git y assets originales de 2012 en wwwroot/.
- Alternativa para pruebas de código: SDK .NET 11 y Docker para Testcontainers.
- Dockerfile privado: SDK 11.0.101, runtime ASP.NET 11.0.1.
- SQL Server 2022, almacenamiento nombrado cityville2012-db, claves de protección cityville2012-keys. API ligada a localhost:5221 en el compose privado.
- Assets: assets/, lang/, Game.2012.swf, Preloader.swf, EmbeddedArt.swf, FontMapper.swf, gameSettings.xml, questSettings.xml, settings.amf.z y archivos de configuración asociados. Mantener los originales en copia segura. No subirlos al repositorio público.
- compose.fast-assets.yml es opcional: usa un volumen nombrado de assets, con montaje de lectura para la API. Mantener las mismas opciones de compose y nombre de proyecto que ya utiliza el entorno. No volver a copiar assets si no cambiaron.
- Antes de actualizar: comprobar rama, git status y conservar respaldo de base de datos y archivos locales. Nunca ejecutar docker compose down -v, eliminar volúmenes o resetear cambios locales para actualizar.

Desde el repositorio privado ya clonado, y con el árbol limpio:

```powershell
git switch legacy2012
git pull --ff-only origin legacy2012
# Usar exactamente los mismos -f y nombre de proyecto del despliegue existente.
docker compose build api
docker compose up -d --no-deps api
docker compose logs --tail 100 api
```

Si se usa compose.fast-assets.yml, incluirlo en cada comando como en el despliegue existente. Si el SQL Server no está iniciado, iniciar el stack con las opciones habituales. Abrir http://localhost:5221/Game. El arranque puede aplicar migraciones existentes: revisar logs y respaldar datos. No exponer esta configuración local a Internet ni publicar secretos.

## Compatibilidad visual

CompatibleGameSettings.cs prepara una copia de XML visual al inicio; el dominio continúa usando gameSettings.xml original. FallbackAssetMiddleware.cs actúa sobre GET/HEAD de assets cuando la respuesta original es 404. Recupera capitalización, alias configurados, iconos 75 a 64, rutas conocidas, orientaciones y placeholders. La respuesta adaptada no debe almacenarse como original (Cache-Control: no-store); revisar X-CityVille-Asset para conocer su procedencia.

Orden: original exacto > ruta/capitalización verificada > variante de la misma imagen > grupo estático completo de otra orientación > nivel compatible del mismo objeto > sustituto documentado > marcador de ausencia. No sustituir atlas con una imagen estática sin adaptar metadatos. No confundir tamaños de textura con sizeX/sizeY. Conservar offsets, hotspots, capas y estados cuando corresponda. Un recurso temporal no equivale a recuperación histórica.

Cambios integrados en 2026-12-10: recuperación de iconos indexados en XML, alias Igualdad, mixed_tree y panda_balloon; grupos estáticos simples de otra orientación y geometría completa. Verificar en cliente real; las pruebas usan fixtures, no todos los miles de recursos. Los casos ambiguos, composiciones y animaciones requieren reglas específicas. Auditorías originales aportadas por el propietario son material privado de trabajo.

## Mecánicas y cobertura por investigar

Los directorios de servicios muestran WorldService (31 archivos directos), UserService (48), GameMechanicService (24), FranchiseService (8), QuestService (6), PreyService (6), VisitorService (5), LotOrderService (5), TrainService (4), CarService (4), WorkerService (3), CollectionsService (3), TaxiService (2) y otros (crafting, granja, expansión, macros, mastery, clima, zoo, logros). Un archivo no equivale a una mecánica completa.

| Sistema | Requisitos de validación |
| --- | --- |
| Construcción / movimiento / expansión | Etapas, límites, orientación, superposición permitida, puentes, terreno, IDs temporales, persistencia |
| Residencias / municipios / negocios | Población, capacidad, suministros, recompensas originales, mejoras y personal |
| Contratos, cultivos, fábrica y transporte | Ciclos y estados originales, consumo de inventario, producción, reconexión; no cambiar recolección infinita |
| Misiones | Activación, condiciones, objetivos, contadores, expiración, recompensas y diálogos nativos |
| Inventario, almacenes, distritos, macros | Capacidad, almacenamiento y recuperación sin perder estado |
| Vecinos, Samantha, franquicias, trabajadores | Visitas, asistencia, energía, solicitudes, privacidad |
| Colecciones y crafting | Materiales originales, duplicados, recompensas y desbloqueos |
| Tienda y catálogo histórico | Retirar controles de compra de monedas/CV Cash sin eliminar monedas internas; no cambiar precios ni fechas; clasificar con evidencia |
| Identidad y frontend | Inicio de sesión, cuentas, navegación, apariencia clásica modernizada, guardar y reconectar |

El README contiene estadísticas históricas de implementación (2026-11-02); no interpretarlas como métricas actuales hasta recalcularlas.

## Pendientes prioritarios con evidencia

- Distrito Igualdad: iconos y sustitutos visuales existentes; comprobar macro 12x12, componentes 4x4, anclajes y cadena de misiones.
- Parque Nacional: nivel 1 SE como sustituto visual; preservar niveles reales, población y tiempos. Harvest.cs ya emite harvestResidenceByName independientemente de la clase. El contador concreto y visual del nivel 4 aún necesitan validación.
- q_roadside_attract_3: countMeasured_roadAttractions y roadAttractionsBasicCTA; no contar colocaciones como mediciones. Investigar PartnerBuildDataService y estados del SWF.
- q_factory_municipal_1 y fábrica de vidrio: diálogos nativos GlassFactoryBuildableDoober.xml y DowntownFactory.xml ausentes según auditoría. No crear XML vacío ni completar objetivos artificialmente. Verificar las cuatro alas y recuentos de Downtown.
- WonderCraft: iconos de planos/madera, cabecera ausente, WonderCrafting.swf perdido. No inventar SWF. Recuperar variantes originales compatibles.
- Misiones rosas: separar fallo gráfico, diálogo, acción no implementada, expiración y dependencias. Revisar CheckInvalidQuests y ExpireQuest.
- Mejoras múltiples: prueba existente exige cobrar una vez; conservar hasta evidencia del SWF. Revisar IDs equivalentes y requisitos de personal/población.
- Colocación/movimiento: no introducir colisiones genéricas sin documentar excepciones originales.
- Atlas, animaciones, globos, represa, eléctrica, alien rescue, winter trees, tren, water skyscraper y neighborhood 16: revisar individualmente y no ocultar indiscriminadamente recursos perdidos.
- FluorineFX: 14 advertencias conocidas (2 SYSLIB0054 y 12 CA2022); corrección separada y pruebas AMF.

Consultar auditorías existentes: [diálogos](quest-dialog-blockers.md), [logs](runtime-log-followup.md), [fábrica/parque/globos](glass-park-balloon-recovery.md), [Igualdad](equality-bull-asset-recovery.md), [represa](dam-asset-recovery.md), [globos](balloon-picking-audit.md), [alien rescue](alien-rescue-audit.md), [catálogo histórico](historical-season-catalog.md).

## Pruebas y aceptación

Línea base inicial 883 (537 dominio + 346 integración). 890 tras iconos, 895 tras orientaciones, 902 tras iconos de cadenas de misiones. Las dos últimas ejecuciones completas de candidatos aprobaron 902/902, 537 dominio y 365 integración, sin omitidas ni fallidas. 14 advertencias de compilación conocidas.

- CVPRIV candidato d9af0c4652316896526b95c983f2c6d47928c1eb: https://github.com/Aaakua/CVPRIV/actions/runs/48603249031
- CityVilleDotnet candidato 09085e225f35286cd1a15ad22bad7907050a2d77: https://github.com/Aaakua/CityVilleDotnet/actions/runs/48603289395

Ambos candidatos se integraron mediante fast-forward sin sobrescribir commits. El workflow privado legacy2012-regression.yml valida la rama y no importa código de main ni escribe en la base local. Para cada lote: restaurar, compilar, ejecutar toda la suite; añadir regresiones con assertions sobre estado y datos; verificar archivos compartidos por hash; probar en la ciudad local con respaldo. CI no valida el render real ni garantiza la completitud de misiones. No desactivar pruebas para pasar.

Checklist de aceptación visual: abrir misiones Igualdad, Parque Nacional y atracciones; comprobar iconos y texturas, rotar y mover en objetos válidos, verificar offsets, progreso y recarga. Registrar nombre/ID, mundo, etapa, acción, error AMF, ruta ausente, X-CityVille-Asset, captura y commit. No publicar identificadores de usuarios ni credenciales.

## Créditos

Ver README y LICENSE. Referencias: besuper/CityVilleDotnet y AllGamersRD17/CityVilleDotnet-AllowGames, comunidad de preservación xmohamedX1, Captain Rusty, MissTery, Antonio225 y nidzo; Zynga Inc. es titular del juego y sus assets. Aaakua mantiene la restauración de 2012. Registrar procedencia de cada nueva adaptación y mantener avisos de autores y licencias.

## Documentación viva y estado actual

- [Especificación de ingeniería inversa](CITYVILLE-2012-REVERSE-ENGINEERING.md): requisitos, contratos y guía desde cero.
- [Registro de bugs](BUG-TRACKER.md): evidencia, prioridad y estado de validación.
- [Historial de cambios](../CHANGELOG.md): entregas integradas y pruebas.
- CI posterior a integración aprobado 902/902 en ambas ramas (ver tracker). Cada mejora debe actualizar estos registros; separar CI de prueba visual.

### CV-009 integrado

Protección de lectura de atlas opcionales y geometría de múltiples variantes. 7 regresiones adicionales, 909/909 aprobadas en ambos candidatos; integrado en las ramas de uso, prueba visual pendiente. Véase tracker y changelog.

### CV-021/CV-022 integrados

Integridad de construcción y mejoras: dos regresiones aprobadas; integradas en ambas ramas.

Validación CV-021/CV-022: 911/911 en ambos candidatos, 0 fallidas/omitidas, 14 warnings conocidos. [CVPRIV](https://github.com/Aaakua/CVPRIV/actions/runs/48607213748) / [CityVilleDotnet](https://github.com/Aaakua/CityVilleDotnet/actions/runs/48607352579). Integrados 2026-12-10; prueba en cliente real pendiente.

### Fidelidad histórica

Consultar [HISTORICAL-FIDELITY.md](HISTORICAL-FIDELITY.md) para fuentes y criterios de aceptación. CV-023 retenido pese a 914/914; no bloquear decoraciones y traslados legítimos. CV-024 en investigación. Base integrada 911.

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

### 2026-12-11 — validación local y candidatos CV-035/CV-036

El propietario confirma que las texturas de Villa Igualdad y rascacielos marino ya aparecen, aunque borrosas; conservarlas de momento, exclusivamente como último recurso. Prioridad: original exacto, variante original compatible, nivel inferior original, reconstrucción de alta fidelidad validada, y solo al final ampliación del icono de baja resolución. No modificar los sprites actuales en este lote. Zorro sigue confirmado.

CV-035 reabierto: el interruptor no aparece en la instalación Docker. Se comprobó que docker-compose.yml monta ./wwwroot sobre /app/wwwroot, ocultando archivos publicados por la API. Candidato: servir solo los dos recursos del tema desde el ensamblado antes del middleware de estáticos, con MIME correcto, GET/HEAD y no-store, sin copiar ni modificar los assets montados. Cinco casos automatizados nuevos; navegador y arranque real pendientes.

CV-036: el propietario no puede mejorar rascacielos marino. El XML original define SkyscraperWater_upgradeMechanics con UpgradeMechanic y gateName pre_upgrade, no como mecánica inline del item. UpgradeBuilding solo resolvía mecánica inline o fallback municipal/PartnerBuild, por lo que podía entrar en la ruta de pago cash de forma incorrecta. Candidato estrictamente limitado a skyscraper_water_1..5 de clase Skyscraper: resolver pre_upgrade original, validar existencias antes de consumir y mantener el pago cash en su ruta BuyUpgradeBuildings existente. Rechazar configuración sin gate en vez de cobrar por error. No eliminar requisitos, cambiar precios, activar niveles, modificar flags de expiración ni conceder materiales. Las tres regresiones SQL cubren niveles 1 y 2 y falta de materiales; no demuestran que el diálogo Modules.Skyscraper.SkyscraperDialog abra ni que el SWF envíe la transacción. Se verificó que el archivo de assets original no tiene SWF con nombre skyscraper; puede estar incorporado al SWF principal, por lo que no afirmar que se perdió. Candidato pendiente de CI y prueba real. Objetivo: 964 .NET + 6 Node = 970 casos sobre base integrada 962. CV-034 permanece independiente.
