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

### CV-026 — candidato, no integrado

Validar firma e IHDR PNG y dimensiones del donante antes de decodificar; utilizar los mismos bytes para validar y servir, omitir donantes opcionales ilegibles y conservar el fallback neutral documentado. No alterar archivos originales ni ampliar el conjunto de sustituciones. Dos regresiones para JPEG con nombre PNG y cabecera truncada; objetivo 916 sobre base integrada 914. Pendiente CI y cliente real.
