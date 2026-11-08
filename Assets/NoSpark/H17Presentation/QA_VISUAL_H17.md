# QA visual H17 LAPTOP

TESTED significa comprobación estática ejecutada localmente, no prueba en Unity. Unity importación, Resources.Load, EditMode, PlayMode y build Windows: **NOT_RUN**. No se vuelve a declarar 481/481. La compilación conjunta con CELULAR está pendiente.

Base: verificador oficial mostró BASE_OK files=2112 mismatches=0 antes del trabajo. Commit a1cf323 declarado en encargo, no verificado en Git porque el snapshot no incluye historial. No se dispone del GDD completo. Exportación oficial debe verificar de nuevo todos los originales.

## Recursos inspeccionados

| ID | Dimensiones | Alpha | Resultado |
|---|---|---|---|
| title_background | 1920×1080 | Opaque | PASS estático / Unity NOT_RUN |
| title_logo | 960×320 | Transparent | PASS estático / Unity NOT_RUN |
| menu_continue | 64×64 | Transparent | PASS estático / Unity NOT_RUN |
| menu_new | 64×64 | Transparent | PASS estático / Unity NOT_RUN |
| menu_options | 64×64 | Transparent | PASS estático / Unity NOT_RUN |
| menu_exit | 64×64 | Transparent | PASS estático / Unity NOT_RUN |
| mission_foundry | 640×360 | Opaque | PASS estático / Unity NOT_RUN |
| mission_reservoir | 640×360 | Opaque | PASS estático / Unity NOT_RUN |
| mission_archive | 640×360 | Opaque | PASS estático / Unity NOT_RUN |
| refuge_overview | 1280×480 | Opaque | PASS estático / Unity NOT_RUN |
| return_summary | 1280×480 | Opaque | PASS estático / Unity NOT_RUN |
| campaign_progress | 1280×480 | Opaque | PASS estático / Unity NOT_RUN |
| alpha_limit | 1280×720 | Opaque | PASS estático / Unity NOT_RUN |
| pause_background | 1280×720 | Opaque | PASS estático / Unity NOT_RUN |
| fx_foundry_embers | 512×256 | Transparent | PASS estático / Unity NOT_RUN |
| fx_reservoir_water | 512×256 | Transparent | PASS estático / Unity NOT_RUN |
| fx_archive_echo | 512×256 | Transparent | PASS estático / Unity NOT_RUN |

Se decodificaron los 17 PNG, se comprobaron sus dimensiones contractuales, RGBA y alpha. Los 17 SVG son XML válido con formas editables y sin referencias externas ni fuentes requeridas. El logo está convertido a contornos. Catálogo, GUID, rutas y ajustes de importador coinciden. Los nuevos GUID se compararon con todos los metadatos de la base; no se encontraron colisiones. Cada archivo/carpeta del módulo tiene .meta.

Se inspeccionó visualmente la lámina de revisión con los cuatro flujos a 150 % y las tres tarjetas. Motivos reconocibles por silueta: horno, bomba circular con conductos, anaqueles verticales. La revisión muestra paneles sólidos con espacio para textos cortos, foco de menú y jerarquía de lectura. Se ajustó el encabezado de límite de contenido para contenerlo a 150 %. Los 17 mockups se decodificaron; cuatro flujos por tres escalas, cuatro variantes en gris y una guía de confirmación/error. No se han hecho pruebas con jugadores ni tipografía runtime. La legibilidad estática no garantiza ajuste de todos los textos dinámicos reales.

## Matriz de contraste de colores sólidos

| Texto | Fondo | Relación |
|---|---|---|
| #f0d8b2 | #211b23 | 12.18:1 |
| #f0d8b2 | #342b34 | 9.84:1 |
| #211b23 | #f0d8b2 | 12.18:1 |
| #c6ab94 | #342b34 | 6.26:1 |

Medidas de los colores sólidos de UI, no de píxeles antialias ni de toda la ilustración. Texto dinámico siempre sobre panel. Fondos claros y oscuros se revisan por esos pares; el arte runtime no rasteriza objetivos ni estados. Los símbolos H16 se muestran sobre panel oscuro y conservan etiqueta. La versión en gris es una referencia, no un estudio de percepción ni certificación de accesibilidad.

## V01–V10

| Caso | Estado | Evidencia y límite |
|---|---|---|
| V01 | NOT_RUN | 17 PNG y .meta preparados; carga real en Unity pendiente |
| V02 | PASS estático / NOT_RUN runtime | Portada 1920×1080 y mockup 1280×720. Layout proporcional documentado; probar ejecutable |
| V03 | PASS estático | Tarjetas iguales en escala y distintas en silueta |
| V04 | PASS estático | Arte de refugio neutro; ejemplo retorno solo confirma Fundición |
| V05 | PASS estático | Guías gris, símbolos heredados y etiquetas; confirmar percepción en juego |
| V06 | PASS estático | Solo logo contiene texto rasterizado; fallback documentado |
| V07 | PASS estático | 100/125/150 %, gris y acentos estáticos omitibles; no animación |
| V08 | PASS estático | SVG editables, catálogo y GUID sin colisiones |
| V09 | PASS estático | Exportador compara bytes de base; únicamente adiciones autorizadas |
| V10 | PASS estático | Sin cierre canónico, Vivero restaurado o Corazón abierto |

## Pendientes de integración

Cargar todos los sprites en Unity; revisar filtro y alpha. Comprobar 1280×720 y 1920×1080 con escalas 100/125/150 %, teclado, foco, nuevos/leídos, checkpoint largo y fallback sin cada recurso. Probar error de guardado, confirmación segura de sustitución y retorno sin restauración usando los estados reales. Confirmar que solo restauraciones guardadas activan consecuencias. Ejecutar suite EditMode completa, smoke PlayMode y build Windows con CELULAR. No hay build ni audio en esta entrega.
