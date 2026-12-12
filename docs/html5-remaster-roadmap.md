# CityVille 2012 — remaster HTML5 nativo

## Objetivo y límites

Eliminar la dependencia de Flash, SWF2ES y Ruffle en el cliente final, no sustituir un emulador por otro. Mantener identidad 2012, Samantha, assets originales, reglas y economía, usuarios, ciudades, inventario y progreso. No copiar assets propietarios al repositorio público. El SWF de 2012 sigue siendo el oráculo de comportamiento durante la transición.

Tres líneas: 5221 estable; 5222 laboratorio de correcciones delicadas, mecánicas y defectos visuales graves con prueba real antes de promoción; 5223 remaster aislado (rama remaster-2012-html5, CityVilleHtml5, volumen, cookie y puerto propios). No compartir DB ni credenciales entre instancias. No migrar partidas reales aún. CI no sustituye cliente real.

## Fase 0 — primer incremento

GET /Native?handler=Snapshot autenticado, solo identidad propia, mundo principal, sin SaveChanges ni mapeadores que cambien estado. Contrato JSON versionado: ciudad, recursos, límites, rectángulos, objetos vivos no almacenados, coordenadas, estado, orientación. Sin datos de terceros. Canvas 2D nativo con proyección isométrica provisional, profundidad, zoom, desplazamiento y selección de marcadores. La vista es esquemática: no representa todavía texturas originales, dimensiones de ocupación, orden de sprites exacto, expansión, colisiones, construcción ni animación. No hay acciones de escritura. Seis pruebas de JS y una de snapshot. El servidor sigue usando los archivos originales para arrancar; el cliente /Native no descarga SWF ni importa emuladores. /Game se conserva solo como referencia y para probar una cuenta en la instancia aislada.

## Fases siguientes y criterios de aceptación

1. Inventario de contratos: extraer mapa de clases, sprites, offsets, atlas, animaciones, guías y diálogos desde recursos 2012; validar métricas y coordenadas comparando ciudades reales. No reconstruir arte perdido sin etiquetarlo.
2. Render: terreno, calles y edificios con PNG originales; animaciones atlas, sombras, rotaciones y picking, selección con ocupación real, zoom/pan, rendimiento de ciudades grandes. Capturas comparativas por orientación.
3. Adaptador de comandos JSON autenticado: reutilizar reglas de dominio y transacciones existentes, antiforgery, idempotencia, concurrencia, validación de servidor. Paridad de construir, mover, rotar, cosechar, vender, almacenamiento, economía y expansión. No confiar en cálculos de cliente.
4. Tutorial, Samantha, misiones, diálogos, tienda, vecinos, eventos, trenes, distrito y mecánicas especiales. Validar cambios delicados primero en 5222. Pruebas de secuencias y persistencia con cuentas nuevas y antiguas.
5. Paridad visual/funcional, recuperación de datos, rendimiento, accesibilidad y compatibilidad. Pruebas de migración sobre copia de BD; no cambiar producción hasta aceptación manual. Retirar emuladores y dependencias SWF de ejecución del cliente solo al lograr paridad. Mantener legado como referencia histórica.

## Instalación experimental (solo tras CI aprobado)

Clonar rama remaster-2012-html5 en D:\CityVille2012-Html5. Ejecutar tools/start-local-html5.ps1 -AssetSource D:\CityVille2012\wwwroot desde esa carpeta. Requiere assets locales y genera .env independiente; no copia usuarios ni DB. Abrir http://localhost:5223/Account/Register, crear cuenta exclusivamente de prueba y abrir /Native. Opcionalmente usar /Game en 5223 para generar una partida de ensayo, luego volver al visor. No se ha ejecutado Docker ni navegador real en esta fase.
