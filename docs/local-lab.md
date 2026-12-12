# Laboratorio local CityVille 2012 (experimental)

CI del candidato previo: 1.000/1.000 (994 .NET y 6 Node) en ambos repositorios, sin fallos, omitidas ni errores. [Privado](https://github.com/Aaakua/CVPRIV/actions/runs/48853126878) / [Público](https://github.com/Aaakua/CityVilleDotnet/actions/runs/48853172864). La base principal permanece en 982.

## Inicio (Windows PowerShell)

Desde D:\CityVille2012, con Docker Desktop iniciado y autenticación GitHub disponible:

```powershell
Set-Location D:\CityVille2012
git fetch origin validation-2012-storage-static-recovery
if ($LASTEXITCODE -ne 0) { throw 'Fetch failed' }
git worktree add --detach D:\CityVille2012-Lab FETCH_HEAD
if ($LASTEXITCODE -ne 0) { throw 'Worktree failed; do not overwrite existing lab' }
Set-Location D:\CityVille2012-Lab
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\start-local-lab.ps1 -AssetSource D:\CityVille2012\wwwroot
```

No ejecutar si existe un laboratorio previo sin verificar su estado. El script copia los recursos locales a una carpeta separada, genera una contraseña SQL aleatoria en .env ignorado por Git y usa exclusivamente compose.lab.yml con proyecto cityville2012-lab. No combina archivos Compose ni reutiliza volúmenes principales; SQL no publica puerto. Puerto local 5222, DB CityVilleLab, red, claves, logs y cookies de identidad separados. No exporta partidas ni publica assets. Puede consumir disco y memoria adicionales. Si no arranca, revisar logs; no detener/actualizar el principal. Usar perfil de navegador separado (también aísla cookies de preferencias, antiforgery y almacenamiento local, que no se aíslan por puerto).

## Prueba manual CV-023

Abrir http://localhost:5222/Game tras comprobar que API está funcionando. Registrar cuenta nueva, completar tutorial y obtener un almacén por la vía normal; no copiar ciudad principal. Si el almacén no está disponible todavía, detener el caso en ese punto. Guardar y recuperar dos decoraciones iguales; comprobar cantidad y mapa después de recargar. Guardar dos negocios ordinarios iguales con estados distintos y retirar el segundo; comprobar que el primero permanece y recuperar después. Visitar Samantha y regresar, comprobar almacén; repetir con cierre de sesión. No probar contra la cuenta principal. Objetos especiales no soportados deben seguir en la ciudad, no desaparecer. Reportar versión, acción, captura y mensaje, sin credenciales, cookies ni identificadores.

## Pausa

```powershell
Set-Location D:\CityVille2012-Lab
docker compose -p cityville2012-lab -f compose.lab.yml stop
```

Conserva datos de prueba. No usar down -v. El laboratorio no está desplegado en una URL pública y no se ha ejecutado en Docker Desktop del propietario desde este chat. Validar configuración y arranque en la máquina real. No declarar CV-023 integrado aunque CI esté verde.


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
