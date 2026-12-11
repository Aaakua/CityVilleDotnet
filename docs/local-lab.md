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
