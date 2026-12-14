# NO SPARK IS YOURS · Bloque B

**Capas ambientales de Trama para revisión de Dirección** · 25/11/2026

El agua sigue las dos orillas y el peldaño delantero del panorama aprobado. La superficie azul petróleo usa ondulaciones de escala creciente hacia el primer plano y reflejos fríos con ámbar localizado. La bruma se mantiene bajo las chimeneas y el vapor sale de una unión de tubería visible. Los overlays acentúan la iluminación ya pintada en el taller, algunas ventanas y superficies frías.

## Recursos y fuentes

| Recurso | Entrega |
| --- | --- |
| Agua | [Atlas y cadencia](Agua/Agua.json), [máscara fija](Agua/Mascara_cauce.png), [fotograma 00](Agua/Agua_estatica_00.png). **24 cuadros × 100 ms**, vuelta de **2,4 s**. |
| Bruma y vapor | [Bruma](Vapor/Bruma.json), [vapor de tubería](Vapor/Vapor_tuberia.json) y [bruma fija](Vapor/Bruma_estatica_00.png). Cada capa tiene **24 cuadros × 300 ms**, vuelta de **7,2 s**. |
| Iluminación | [Taller](Iluminacion/Taller_Tesa.png), [ventanas](Iluminacion/Ventanas_arquitectonicas.png) y [reflejo azul](Iluminacion/Reflejo_azul.png). PNG RGBA independientes y anclados al panorama. |
| Fuentes | [Agua](Fuentes/Agua_Trama.aseprite), [bruma y vapor](Fuentes/Bruma_y_vapor.aseprite) e [iluminación](Fuentes/Iluminacion_Trama.aseprite). Lienzo de 1920 × 1080 con celdas editables y capas separadas. |
| Rueda | [Prueba de encaje con el color original](Preview/Comprobacion_rueda.png). Referencia directa a TramaC03, con eje **(1648, 618)**, rectángulo **[1532, 502, 232, 232]** y pivote **(0,5, 0,5)**. |

Las capas son arte rasterizado de este bloque con trazado directo sobre el máster. El agua tiene una base fija, una capa de ondulación y otra de reflejos. La máscara de control se guarda oculta en la fuente. Bruma y vapor conservan sus celdas y anclajes independientes. La [especificación de Aseprite](https://raw.githubusercontent.com/aseprite/aseprite/main/docs/ase-file-specs.md) se utilizó para escribir y cotejar los tres archivos editables. Se verificaron su estructura y sus celdas mediante lectura binaria.

## Composiciones de referencia

| Estado | Composición a 1920 × 1080 |
| --- | --- |
| Nueva | [Canal seco y rueda en reposo](Preview/Nueva_partida.png). |
| Continuar con caudal confirmado | [Captura](Preview/Continuar_caudal.png) y [montaje animado APNG](Preview/Continuar_muestra_7s.png). Una pasada de 7,2 s a 10 cuadros/s que incluye tres vueltas de agua, una vuelta atmosférica y rotación de la rueda original en el montaje. |
| Continuar con caudal y movimiento reducido | [Composición fija](Preview/Continuar_movimiento_reducido.png), con agua 00, rueda en reposo, bruma fija al 64 %, luz fija y vapor ausente. |

Las vistas se compusieron fuera de Unity. El caudal fue una condición explícita de cada montaje y **Continuar sin caudal** comparte el cauce seco y la rueda en reposo. El APNG se reproduce en visualizadores compatibles con PNG animado.

## Validación

- Se cotejaron **72 cuadros de atlas** y **147 celdas de las fuentes**, entre ellas las celdas vinculadas. Se comprobaron orden, duración, posición, CRC, hash, rectángulos y márgenes transparentes. El agua estática coincide con el cuadro 00.
- Los **167.988 píxeles** de la silueta de agua conservan el mismo alfa en los 24 cuadros. Hay **0 píxeles fuera de la máscara** y **0 con RGB residual bajo alfa cero**. La inspección visual contrastó la huella con ambos muros y las escaleras del fondo.
- Entre el último cuadro de agua y el primero, la diferencia media RGBA fue **1,756 sobre 255**. Los pares interiores quedaron entre **1,733 y 1,905**. Bruma y vapor se mantuvieron también dentro de su rango interno con el color ponderado por alfa. Se decodificaron los **72 cuadros del APNG** y se cotejaron con sus composiciones de origen.
- En Nueva, el rectángulo del agua reproduce los píxeles del máster. Las dos imágenes con caudal reproducen la máscara y la composición prevista. Nueva y movimiento reducido comparten la pose de la rueda. La prueba de rotación conserva el recurso original y su pivote.

## Evaluación técnica

- **Agua.** El trazado anterior queda descartado para esta geometría. La compuerta cerrada forma parte de la ilustración. El caudal se lee como un cambio del cauce, con la compuerta estática. Una compuerta que cambie de estado o una descarga explícita desde la rueda necesitarían arte independiente y una oclusión cerca de la piedra.
- **Rueda.** La escala encaja. El cobre original tiene un contraste alto para el nicho. Las vistas de estado usan un tinte RGB de **(0,88; 0,91; 0,98)** como prueba reversible de composición. El PNG y su importador conservan sus hashes. Dirección puede comparar la vista original con las vistas de estado.
- **Coste de textura.** Las dos páginas de agua sumarían unos **29,2 MiB** si se mantuvieran ambas residentes como RGBA32 sin compresión. Los cinco atlas en conjunto sumarían unos **49,2 MiB** en ese supuesto. Es una estimación de texeles, separada de la memoria medida en Unity. El punto a revisar en integración es la residencia simultánea de atlas, especialmente en equipos modestos.
- **Importación futura.** El manifiesto propone sRGB, alfa recto, textura sin reescalado y filtrado puntual como referencia inicial. Los atlas dejan 2 px transparentes a cada lado de cada celda. Se recomienda usar los rectángulos de intercambio para conservar dimensión y pivote. El PPU queda abierto a la ruta de integración.

La entrega reside en [ArtSources/Menu/BloqueB](.). El proyecto oficial conserva el Bloque A, la rueda y su importador. Los ajustes de este bloque constan en [Alineacion.json](Alineacion.json) y [MANIFIESTO.json](MANIFIESTO.json). Las comprobaciones corresponden a archivos y montajes de revisión. La validación del aspecto en Unity y la aceptación artística quedan pendientes de Dirección.
