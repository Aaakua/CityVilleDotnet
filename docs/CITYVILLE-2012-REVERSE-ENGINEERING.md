# CityVille 2012: especificación de ingeniería inversa y reconstrucción compatible

Revisión 2026-12-10 | Estado: especificación evolutiva, no reconstrucción exhaustiva certificada.

## 0. Alcance, evidencia y convenciones

El objetivo es que un equipo pueda implementar un nuevo servidor compatible, o diseñar una nueva aplicación inspirada en el comportamiento de CityVille, sin confundir el juego de Zynga con las decisiones del emulador actual. El cliente de referencia es Game.2012.swf, revisión declarada 26346. La compilación exacta es más importante que el año de lanzamiento de una función. No se incorporan automáticamente recursos de 2013. Las referencias externas besuper/CityVilleDotnet y AllGamersRD17/CityVilleDotnet-AllowGames son exclusivamente de lectura; preservar créditos y licencias. Assets de Zynga no incluidos en el código GPL.

Leyenda: **O** = observado en el código actual; **H** = evidencia histórica/original documentada; **R** = requisito de una reconstrucción compatible; **P** = pendiente de validar mediante XML original, SWF, trazas o juego real. Una regla observada no prueba por sí sola que Zynga hiciera exactamente lo mismo. Los archivos de prueba no son el catálogo original. Las auditorías aportadas registraron 9.553 definiciones del servidor, 9.418 del cliente y 1.312 misiones; no asumir que todos son jugables. Reproducir esos recuentos con el paquete de referencia antes de publicar métricas nuevas.

Fuentes primarias inspeccionadas: Program.cs, Pages/Game.cshtml.cs, Features/Gateway/Endpoint/GatewayService.cs, Common/Amf/CityVilleResponse.cs, servicios WorldService, QuestService, Player.cs, World.cs, WorldObject.cs, Quest.cs, Player.Quests.cs, GameSettingsManager.cs y QuestSettings.cs. Consultar [manual operativo](CITYVILLE-2012-RESTORATION.md), [registro de bugs](BUG-TRACKER.md) y [cambios](../CHANGELOG.md). No confundir descripciones de diseño con una captura del protocolo original.

## 1. Contexto, actores y ciclo principal

**R:** juego isométrico de gestión urbana persistente. El jugador administra recursos, coloca objetos, construye, recolecta, expande y cumple misiones; el progreso abre sistemas adicionales. Los ciclos de ingresos, población, capacidad, mercancías y energía se conectan, pero las reglas exactas dependen del item y su configuración. El tiempo transcurre entre sesiones; no simular un segundo como un día real sin consultar tuning. Actores: jugador propietario, vecino visitante, Samantha (ciudad de referencia), administrador autorizado, servidor, cliente y repositorio de assets. Separar acciones de administración del juego normal. El servidor debe ser autoridad del estado persistente; el cliente presenta animación y solicita acciones. No otorgar recompensas solo porque la interfaz las muestra.

Ciclo de sesión: autenticación -> cargar configuración y estado -> elegir mundo -> acciones locales y AMF -> validación -> cambio de dominio y persistencia -> respuesta y actualización UI -> guardar/recargar. Ciclo económico general: obtener bienes/monedas/energía según reglas -> invertir en construcción/contratos -> recolectar/abastecer -> experiencia y misiones -> desbloqueos. No generalizar costes de energía, bonos ni ritmos para todos los objetos.

## 2. Arquitectura de referencia y opción desde cero

**O:** ASP.NET Core .NET 11 + Razor Pages + FluorineFX AMF + EF Core/SQL Server 2022; capas Api, Common, Domain, Persistence. **R:** cualquier lenguaje puede implementar el protocolo y el modelo; estas tecnologías son una opción de referencia, no un requisito del formato histórico.

Componentes mínimos: autenticación y sesiones; bootstrap del cliente; servidor estático y manifiesto de assets; catálogo de objetos y misiones con herencia; gateway AMF; enrutador de servicios; reglas de mundo; economía; máquina de estados de objetos; motor de misiones; sistemas sociales y especializados; almacenamiento transaccional; logs y pruebas. Separar datos de configuración inmutables, estado del jugador y representaciones visuales derivadas. Implementar adaptadores de protocolo por versión. Mantener un núcleo de dominio independiente de HTTP, AMF y persistencia. Un cliente nuevo podría consumir una API diferente, pero su comportamiento debe verificarse contra el modelo y no presentarse como SWF original.

## 3. Inicio y contrato de comunicación

**O:** /Game genera flashVars; swfLocation=Game.2012.swf, flashRevision=26346, game_config_url=/gameSettings.compat.xml?v=7, quest_url=/questSettings.xml?v=1, amf_settings_url=/settings.amf.z. Las URLs llevan host/base del despliegue. El servidor carga gameSettings.xml y questSettings.xml originales, genera el XML visual compatible y siembra Samantha. No sustituir el XML funcional por la versión visual. El cliente puede requerir Preloader.swf, EmbeddedArt.swf, FontMapper.swf, lang/, bootstrap.xml, effectsConfig.xml y recursos dinámicos. Revisar la configuración de reproductor SWF2ES/Ruffle/nativo realmente utilizada.

**O:** POST /flashservices/gateway.php usa FluorineFX para leer un mensaje AMF, identifica al jugador autenticado, interpreta transacciones agrupadas, resuelve servicios por paquete/clase y entrega respuesta AMF. La respuesta se serializa como AMFMessage(3), Content-Type application/x-amf. Los parámetros se vinculan con AmfParam por índice o nombre. Los handlers deben conservar tipos AMF, posiciones, claves y forma de respuesta; no enviar JSON convencional al SWF. Ejemplo lógico (no captura de bytes):

```json
{"errorType":0,"errorData":"","metadata":{},"data":{},"serverTime":0}
```

serverTime en segundos Unix; 0 es solo ilustrativo. CityVilleResponse admite metadata.gamedata y metadata.pushdata, además de QuestComponent en servicios que actualizan misiones. Correlacionar responseUri/targetUri con cada solicitud. No inventar un envelope exacto para las funciones todavía sin captura.

Códigos observados: 0 NoError, 1 ErrorAuth, 2 UserDataMissing, 3 InvalidState, 4 InvalidData, 5 MissingData, 6 ActionClassError, 7 ActionMethodError, 8 ResourceDataMissing, 9 NotEnoughMoney, 10 OutdatedGameVersion, 25 TransportFailureGeneral, 26 AuthNoUserId, 27 AuthNoSession, 28 RetryTransaction, 29 ForceReload. Validación de datos, ausencia de recursos y estado inválido no son intercambiables. No devolver éxito artificial ante método no implementado.

Ejemplos de parámetros comprobados:
| Servicio | Contrato parcial observado |
| --- | --- |
| WorldService.LoadWorld | índice 0 TargetUsedId, índice 1 WorldType |
| WorldService.Place | índice 1 Building (position, className, state, itemName, deleted, direction, id, buildTime), índice 3 Params (mapOwner) |
| WorldService.Build | índice 1 Building.position |
| WorldService.Finish | índice 1 Building.position e id |
| WorldService.Move | índice 1 Building.id, position, direction |
| WorldService.Harvest | índice 1 Building.position, índice 2 ClientEnqueueTime |
| WorldService.StartContract | índice 1 Building.state, contractName, id; índice 2 ClientEnqueueTime |
| WorldService.BuyUpgradeBuildings | índice 3 Params int[][] |
| WorldService.SendToStorage | índice 1 Building.position, índice 3 Storage |
| QuestService.HandleQuestProgress | índice 0 ActionType |
| QuestService.CheckInvalidQuests | índice 0 QuestNames string[] |

**P:** catálogo de todas las firmas, captures AMF de entrada/salida, orden exacto de bootstrap, sincronización de colas, semantics de reintentos y errores del cliente. Para documentar un servicio nuevo: guardar nombre exacto, versión, tipos, obligatoriedad, ejemplos anonimizados, precondiciones, mutaciones, errores, metadata, comportamiento al repetir y pruebas. No publicar identificadores reales, cookies ni claves.

## 4. Modelo de información lógico

| Entidad | Campos y relaciones esenciales observados |
| --- | --- |
| ApplicationUser / Player | Identidad autenticada, Guid, Snuid, username, opciones, Gold, Goods, PremiumGoods, Cash, Level, Xp, SocialLevel, SocialXp, Energy, EnergyMax, TimeBeforeNextEnergy, mundos, quests, inventario |
| World | WorldName, WorldType, SizeX/Y, Population, PopulationCap, PopulationMin/Max, PotentialPopulation, NextBuildingId, MapRects, Objects, macro objects, temas, órdenes de tren |
| WorldObject | Id interno, WorldFlatId, TempId, ItemName, ClassName, X/Y/Z, Direction, State, Deleted, ContractName, BuildTime, PlantTime, TargetBuildingName/Class, Stage, RequiredStages, Builds, HarvestEndTime, upgrade counts, crew, slots, storage, workers, macros |
| Quest | Name, Progress[], Purchased[], QuestType, Order, Location, CreatedAt |
| InventoryItem | Identidad de item y cantidad; claves de almacenamiento y objeto conservado cuando aplique |
| Collection / CollectionItem | Grupo y piezas; canje según configuración |
| Otros agregados | Friend, Franchise, FranchiseLocation, Coupon, Flag, SeenFlag, LicenseItem, Mastery, PreyGroup, FeatureRollCounter, GlobalTableOverride, LotOrder, VisitorHelpOrder, TrainOrder, Wishlist |

**O:** WorldType Main=0/world_main, Downtown=1/world_downtown, Lakefront=2/world_lakefront. WorldFlatId es identidad de objeto dentro de mundo y TempId permite reconciliar colocaciones del cliente. GetBuildingByClientId busca temporal antes del permanente; GetBuildingByCoord excluye almacenados. **R:** no confundir identificador de base de datos, de jugador y de objeto; no modificar otra ciudad. Usar integridad referencial, unicidad por ámbito, transacciones, migraciones versionadas. **P:** auditar constraints exactos, concurrencia y colisiones de IDs equivalentes. No reemplazar estado existente con una reconstrucción desde el XML.

## 5. Configuración y catálogo

**O:** GameSettingsManager indexa items, colecciones, crafting, niveles, reputación, tablas aleatorias, validadores, world rects, expansiones, tuning de gates, prey groups y configuración de farming. QuestSettingsManager indexa misiones y acciones. Resolver derivesFrom antes de interpretar propiedades, detectar ciclos y padres ausentes; no convertir ausencia en cero sin conocer semántica. Diferenciar base item, variante, construcción, mejora, componente macro, estado visual, decoración, contrato, material, item de evento, recurso de UI. El identificador interno es estable; textos localizados no son claves.

**R:** conservar costes, energía, producción, requisitos, premios, huella y fechas originales. Distinguir sizeX/Y de width/height visuales. Interpretar gates (material, personal, efectivo, composite, cupón y otros) según tipo y evento. No clasificar objetos de temporada solo por fecha técnica o nombre. Verificar disponibilidad histórica, buyable, requisitos, mundo, eventos, procedencia. Catálogo independiente de la tienda.

## 6. Máquinas de estados y requisitos funcionales

Los valores siguientes son **O**, los flujos son contratos mínimos **R** que se deben probar. Los nombres AMF/estados se conservan exactamente.

WorldObjectState: Open=0/open, Closed=1/closed, Static=2/static, Planted=3/planted, OpenHarvestable=4/openHarvestable, ClosedHarvestable=5/closedHarvestable, Grown=6/grown, Plowed=7/plowed, Base=8/base. No todas las clases admiten todos los estados. Construcción tiene además su propio estado, etapas y destino.

| ID | Función | Criterios de aceptación y comportamiento |
| --- | --- | --- |
| RF-001 | Identidad y sesión | Crear/cargar jugador autorizado, conservar opciones y progreso; negar escrituras cruzadas; volver a entrar no duplica ciudad ni regalos |
| RF-002 | Tutorial y Samantha | Cargar mundo inicial y FTUE; avanzar banderas con acciones válidas; ciudad Samantha accesible como referencia, sin modificar la del propietario |
| RF-003 | Mundos | Cargar/cambiar Main, Downtown, Lakefront; conservar inventario/estado y ámbito de cada objeto; desbloquear según requisitos |
| RF-004 | Colocación | Resolver item, propiedad, inventario o precio, asignar ID estable/temp, crear construcción si definida, progreso placeByClass/Name/Keyword; una acción inválida no gasta recursos |
| RF-005 | Terreno y movimiento | Verificar huella y dirección, territorio, puentes, agua y excepciones de superposición; conservar estado al mover; no imponer colisión global sin evidencia |
| RF-006 | Construcción | Place -> construction site -> Build etapas con energía -> Finish al completar -> item final, gates/materiales y progreso; evitar doble recompensa |
| RF-007 | Residencia | Población, alquiler/recolección según item, energía y loot; conservar población y ciclos al guardar, mejorar o almacenar |
| RF-008 | Municipio | Aumentar capacidad poblacional, personal y materiales cuando aplique, recompensas y nivel propios; no tratar todas las construcciones como residencias |
| RF-009 | Negocio | Abrir, abastecer, visitas, ingresos, estado de cosecha; consumo de bienes y recompensas según configuración y franquicia |
| RF-010 | Cultivo/contrato | Plow, StartContract, crecimiento, cosecha o marchitez, Clear/CancelContract; respetar timebase y estado específico de cada clase |
| RF-011 | Fábricas | Contratos y mercancía premium, trabajadores y bonus, alas y macro según XML, objetivos Downtown; distinguir efectos visuales de producción |
| RF-012 | Economía | Monedas, Cash, Goods, PremiumGoods, energía, XP, reputación y niveles; validar saldo antes de gastar; no cambiar tasas ni permitir doble cobro por reintento |
| RF-013 | Energía/tiempo | Regenerar con tiempo y nivel/configuración; soportar desconexión y reconexión; usar timestamps con unidades explícitas; no alterar ciclos cortos históricos sin evidencia |
| RF-014 | Mejoras | Resolver destino o variante aleatoria, requisitos, gates, recompensas, población y flags; preservar ID/ubicación y distinguir nivel lógico de imagen. El test actual de lote exige cobrar una vez; pendiente verificar SWF |
| RF-015 | Misiones | Activar por requisitos, procesar objetivos, reclamar recompensas y secuelas una vez; conservar progreso y orden; no completar por ausencia de asset |
| RF-016 | Inventario | Añadir/consumir cantidades, materiales, regalos y objetos, validar saldo y conservar claves; no duplicar ni perder al recargar |
| RF-017 | Almacenamiento | Distinguir stackable de objeto conservado; guardar/restaurar nivel, estado y asociación; respetar capacidad y progreso de misión |
| RF-018 | Macro/distritos | Descomponer componentes, mantener relación padre/hijos y desplazamientos; mover, vender y guardar sin duplicar partes; Igualdad es caso crítico |
| RF-019 | Expansiones | Licencias, permisos, territorio, requisitos, expansiones incentivadas y gratuitas; no duplicar MapRect |
| RF-020 | Colecciones/crafting | Piezas, loot, wishlist, canjes, materiales, recetas, desbloqueos; recompensas verificadas y consumo atómico |
| RF-021 | Vecinos y visitas | Cargar ciudad ajena, ayuda y recompensas sociales autorizadas; distinguir propietario/visitante; validar órdenes y no confiar en identidad del cliente |
| RF-022 | Franquicias | Sede, nombre, suministro, ubicación, ventas y bonus diarios; separar propietario y anfitrión |
| RF-023 | Transporte | Trenes, barcos, taxis, aeropuerto y contratos según feature; órdenes/estado, recogida y costes; validar por cada variante |
| RF-024 | Especiales | Zoo, animales, prey/hubs, mastery, coches, clima, noche, NASDAQ, parques, maravilllas y atracciones; implementar únicamente contratos demostrados |
| RF-025 | Tienda | Categorías, precios y desbloqueos históricos; ocultar compra de monedas/CV Cash según decisión del propietario sin eliminar recursos internos; no editar SWF sin evidencia |
| RF-026 | Catálogo histórico | Registrar fecha, evidencia, clasificación, estado de assets; consulta sin mutar disponibilidad |
| RF-027 | Localización y UI | Claves traducidas, iconos, diálogos, animación, botones nativos, prioridades de recursos; interfaz funcional y clásica |
| RF-028 | Administración | Roles y permisos, diagnóstico y operaciones autorizadas; no mezclar herramientas de cheats con acciones normales |
| RF-029 | Persistencia | Reiniciar API/DB y volver a entrar con estado idéntico; backup/restore, sin reset de volúmenes ni migración destructiva |
| RF-030 | Compatibilidad visual | Resolver assets automáticamente, preservar originales, geometría/atlas y registrar sustitutos; no alterar lógica por recuperación gráfica |
| RF-031 | Reintentos y errores | Manejar solicitudes repetidas, inválidas o incompletas sin mutaciones parciales, respuesta AMF adecuada y recarga cuando corresponda |
| RF-032 | Desbloqueos y experimentos | Flags, cupones, niveles, variantes y requisitos; no activar todo indiscriminadamente |

### 6.1 Economía y recolección

**O:** Harvest.cs comprueba CanHarvest salvo franquicia suministrada, retira energía cuando aplica, invoca Harvest con tiempo de acción, calcula loot, actualiza prey y objetivos, guarda y devuelve retCoinYield, retCashYield, secureRands, objectPopulation y worldPopulation más QuestComponent. Las acciones harvestResidenceByName y harvestResidenceByRegEx se emiten sin comprobar clase. Las de negocio están condicionadas a Business. Los contratos emiten harvestContractByName. No duplicar ganancias al implementar el mismo evento en dos capas. **P:** fórmulas exactas de bonus, tiempo de simulación, multiplicadores, tablas loot, experimentos y cada clase. Los 15 ciclos sospechosos se investigan sin cambiar tiempos.

### 6.2 Motor de misiones

**O:** QuestType Active=1, Pending=2, Completed=3, Expired=4. XML quest con name, spawns_from, worlds, validate, visible, level_block, population_block, experiment, tasks, init, sequels, resourceModifiers, consumption. Cada task action/type/total/groupId/gate/slots/autoComplete/cashcost/streak y overrideTable. Progress y Purchased son arrays alineados con orden de tareas. IsCompleted requiere long(progress+purchased)>=total por cada tarea y tamaños correctos. StartQuest evita duplicar por nombre y concede grantItemOnInit o mapeo histórico. ClaimRewards contempla gold/xp/goods/item/itemUnlock/energy/grantHQ/coupon. StartSequels crea activos; TODO de pending. EnsureTaskCount ajusta arrays por índice; cambiar orden de XML requiere migración explícita. CheckInvalidQuests actualmente acepta nombres del cliente y ExpireQuest marca una activa como Expired; validez histórica de esta política pendiente.

**R:** distinguir contadores de evento, snapshots de mundo/inventario y tareas compradas; recalcular snapshots con mundo completo; no confiar en recuentos parciales. Aplicar requisitos de nivel/población, mundos y dependencias documentadas. Registrar transiciones y consumo. Pruebas de activación, progreso, compra, recompensa, secuela, expiración, reconexión, duplicados, objetivos desconocidos. El rosa puede ser icono faltante o fallo independiente de flujo. Los diálogos nativos faltantes no se arreglan con recompensas inventadas.

### 6.3 Familias de transacciones identificadas

Inventario de clases directas de Services (O; no certifica que todas estén completas):
- WorldService: Build, BuildFloor, BuyMechanicDataGate, BuyStatusGate, BuyUpgradeAction, BuyUpgradeBuildings, CancelContract, Clear, ClearWithered, CompleteTutorial, Finish, Harvest, LinkedObjectMoveCompact, LoadWorld, Move, OpenBusiness, OpenWorld, Place, PlaceFromStorage, Plow, PreloadWorld, RecordFTUEProgress, Replace, RollUpgradeItemName, Sell, SendToInventory, SendToStorage, SetCurrentThemes, StartContract, UpdateWorldSummary, UpgradeBuilding.
- QuestService: CheckInvalidQuests, DoTravelTask, HandleQuestProgress, RequestManualQuest, RequestManualQuests, UpdateQuestOverrides.
- GameMechanicService: ContractHarvest, ContractInstaReady, ContractPlant, Explode, GivenFreeItem, GlobalTableModifiers, GreenHouseClear, GreenHouseHarvest, GreenHouseStorage, HarvestEndTS, HarvestState, InitialTrees, Loot, MacroObject, MechanicDataTransfer, Name, Remodel, Slots, Storage, StreakData, Supply, SupplyState, Toaster, Tutorial.
- UserService: InitUser, compras, permisos, flags, energía, opciones, tutorial, crew, vecinos, nivel social y nocturno, nombres y progreso. Revisar cada archivo para su firma exacta.
- FranchiseService, VisitorService, LotOrderService, TrainService, CarService, TaxiService, WorkerService, PreyService, CollectionsService, CraftingService, FarmService, IncentivizedExpansionsService, MacroObjectService, MasteryGateService, MasteryGoalService, ZooService, WeatherService, AchievementsService.

## 7. Render, assets y XML

**O:** CompatibleGameSettings genera una copia visual en memoria al arranque. FallbackAssetMiddleware responde a 404 de GET/HEAD de assets, registra X-CityVille-Asset y no-store. Las rutas originales existentes tienen prioridad. Grupos de render usan name/direction, width/height, capas image y asset, offsetX/Y, hotX/Y, className, numFrames, frameWidth/Height. Una textura atlas contiene celdas, no un edificio completo. Comprobar firma, IHDR, dimensiones reales, división de celdas y capacidad >= numFrames; no variar frames para ocultar un error. Distinguir visual static, construction, present, icon, night, dialog y efectos. Reutilizar geometría completa de una orientación válida cuando el grupo sea simple; conservar mundo y lógica. No rotar arbitrariamente texto o elementos asimétricos. Sustituto de nivel inferior debe mantener nivel lógico y estado. No rellenar SWF/XML de diálogo perdidos con archivos vacíos.

**R:** resolver coincidencia original, capitalización única, alias de procedencia comprobada, variante exacta, orientación del mismo objeto, nivel inferior compatible, fallback neutral documentado. Registrar original solicitado, donante, motivo, regla, hash, resultado y versión. Separar recursos ausentes, ilegibles, ambiguos, internos, externos y realmente perdidos. No publicar assets protegidos. Un cliente nuevo debe implementar el mapeo isométrico, selección, cámara, zoom, capas y animaciones; fórmulas y orden de profundidad todavía requieren extracción y trazas.

## 8. Requisitos no funcionales y criterios medibles

| ID | Requisito | Verificación |
| --- | --- | --- |
| RNF-001 | Fidelidad | Comparar XML funcional y estado antes/después; cambios visuales no alteran economía ni huella |
| RNF-002 | Integridad | Operación inválida sin escrituras; recarga conserva ciudad; pruebas SQL reales |
| RNF-003 | Seguridad | Sesión/roles, autorización de propietario, rutas de assets confinadas, no credenciales en logs; servidor local no expuesto |
| RNF-004 | Disponibilidad | Asset opcional ausente no tumba servidor; XML funcional esencial inválido falla con diagnóstico explícito |
| RNF-005 | Recuperación | Backup y restore ensayados; volúmenes conservados; no down -v |
| RNF-006 | Compatibilidad | Cliente 2012, AMF, Linux case-sensitive y entorno Windows/Docker; probar SWF real |
| RNF-007 | Rendimiento | Medir arranque, carga de mundo, latencia AMF, uso memoria/CPU y tiempo de assets; cachés acotadas; fijar SLO tras medir, no inventar cifras |
| RNF-008 | Observabilidad | Logs por servicio, errores y fallback con ruta y procedencia; anonimizar PII, métricas de casos no resueltos |
| RNF-009 | Mantenibilidad | Separación dominio/protocolo/configuración; reglas explícitas, documentación y regresiones por cambio |
| RNF-010 | Reproducibilidad | Git, SDK/imagen versionados, CI y fixtures, hashes de recursos, migraciones y configuración por entorno |
| RNF-011 | Licencia/preservación | Atribución, GPL y avisos intactos; no distribuir binarios históricos sin permiso |
| RNF-012 | Accesibilidad/localización | Traducciones, textos legibles, no bloquear navegación con un icono; compatibilidad de idioma y cliente |
| RNF-013 | Escalabilidad/concurrencia | Evitar cambios perdidos/dobles cobros; carga paralela y límites medidos; no afirmar soporte multijugador masivo sin pruebas |
| RNF-014 | Trazabilidad | Cada bug tiene ID, evidencia, prioridad, commits, pruebas y estado de validación visual separados |

## 9. Plan para implementar desde cero

1. Preparar catálogo de evidencias: hashes de SWF/XML, inventario de assets y configuración, versiones, archivos perdidos y diferencias servidor/cliente; conservar copias originales.
2. Crear parser de configuraciones con herencia, validación de referencias y fixtures mínimos. Escribir modelo de dominio y almacenamiento, sesiones, migraciones, backups.
3. Reproducir bootstrap y AMF con capturas locales anonimizadas; tests de contrato para tipos, respuestas y errores. Implementar mundo inicial, Samantha, InitUser/LoadWorld.
4. Implementar transacciones de colocación, construcción, movimiento, contratos y cosecha. Verificar economía y persistencia antes de añadir features.
5. Motor de misiones y recompensas con eventos y snapshots; cadena tutorial completa, desbloqueos y tiendas.
6. Sistemas de inventario, almacenamiento, macros, colecciones y mejoras; verificar IDs, estados y duplicados.
7. Sistemas sociales, transporte, fábrica, parques y resto de features según evidencia; registrar lo no implementado.
8. Motor visual y diagnóstico: recuperación automática, atlas, orientación, textos y diálogos; comparar cliente real con original histórico.
9. CI con unitarias, integración SQL, contrato AMF, auditoría XML, assets y escenarios end-to-end. Entregas pequeñas, cambios aprobados, compatibilidad de migraciones.
10. Validación de partida completa: cuenta nueva y ciudad existente, tutorial, progreso, desconexión, reinicio, visitas, rollback y pruebas de larga duración. Documentar excepciones y limitaciones.

## 10. Validación y huecos de investigación

Línea base actual 902 pruebas aprobadas en ambos repositorios; no prueba cobertura total. La lista de acciones del README es histórica y requiere recálculo. Pendientes críticos: firmas AMF de todos los servicios, configuración real de cada objeto y misión, tablas de balance y loot, fechas y experimentos, transforms isométricos, comportamiento de diálogos Flyfish, PartnerBuildDataService y medición de atracciones, WonderCraft, selección de globos, Parque Nacional nivel 4 y trazas de errores. Para cada caso conservar escenario reproducible, versión, datos, estado previo, acción, salida, mutaciones y captura. Cuando falta evidencia marcar P, no inventar detalles. Ver [BUG-TRACKER](BUG-TRACKER.md) y [manual](CITYVILLE-2012-RESTORATION.md).

## 11. Créditos

Zynga Inc. (juego original), besuper y AllGamersRD17 (referencias de implementación), xmohamedX1, Captain Rusty, MissTery, Antonio225 y nidzo (preservación según README), comunidad Raise the Empires, Aaakua (restauración 2012). Preservar LICENSE y avisos originales. No afirmar afiliación con Zynga.
## 12. Actualización de compatibilidad CV-009 (2026-12-10)

El backend valida firma PNG e IHDR completo antes de adoptar un atlas opcional; omite candidatos con error de lectura y grupos con múltiples elementos asset. Comprueba divisibilidad y capacidad de fotogramas sin cambiar numFrames. Esto no equivale a decodificar todo el PNG. 909/909 pruebas aprobadas en ambos candidatos; integrado, render real pendiente. No hay cambio en requisitos funcionales ni economía.

## 13. Integridad de acciones (CV-021/CV-022 integrados)

Build rechaza construcción con etapas completas antes de gastar energía o avanzar contador. Finish conserva su contrato. Las mejoras múltiples comprueban unicidad de identidad persistida tras resolver IDs de cliente y antes de cobrar. La regla de cobro por lote sigue intacta. 911/911 aprobadas antes de integrar.

Validación CV-021/CV-022: 911/911 en ambos candidatos, 0 fallidas/omitidas, 14 warnings conocidos. [CVPRIV](https://github.com/Aaakua/CVPRIV/actions/runs/48607213748) / [CityVilleDotnet](https://github.com/Aaakua/CityVilleDotnet/actions/runs/48607352579). Integrados 2026-12-10; prueba en cliente real pendiente.

## 14. Evidencia histórica de almacenamiento, herramientas y mundos

Ver [referencias y pruebas de fidelidad](HISTORICAL-FIDELITY.md). Zynga documentó reorganización mediante almacén, recursos compartidos y contribuciones de objetivos entre Main y Downtown. Diferenciar ocultar misiones de expirar, rotación permitida de sustitución visual, y almacenamiento apilable de objetos individuales. CV-023 tiene 914/914 en candidato, pero no se integra por falta de prueba de recuperación legítima. CV-024: Move carga mundo parcial, lo cual puede reducir recuentos de objetivos. La semántica exacta entre mundos continúa pendiente del SWF/XML.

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
