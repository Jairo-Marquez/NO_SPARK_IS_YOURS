# NO SPARK IS YOURS · Bloque A

**Máster de producción del fondo de Trama para revisión de Dirección** · 25/11/2026

El taller de Tesa y el alojamiento hidráulico ocupan la derecha. El canal seco conduce la vista hacia los tejados, el acueducto y la Fundición al fondo. La arquitectura en sombra deja libre la zona izquierda para el futuro menú. El PNG queda a sangre, sin Miga, personajes, texto, interfaz, agua ni rueda incorporada.

## Archivos

| Archivo | Uso |
| --- | --- |
| [Trama_Panorama_Menu.png](Trama_Panorama_Menu.png) | Máster 16:9 de 1920 × 1080, PNG RGB de 8 bits por canal. |
| [Trama_Panorama_Fuente.ora](Trama_Panorama_Fuente.ora) | Fuente OpenRaster con cuatro zonas editables de pintura. Rueda de comprobación y guías en dos capas ocultas. |
| [Vista_previa.png](Vista_previa.png) | Vista limpia a 960 × 540. |
| [Guia_alineacion.png](Guia_alineacion.png) | Comprobación estática anotada a 1920 × 1080. |
| [Alineacion.json](Alineacion.json) | Coordenadas lógicas, contorno de referencia y pivote. |
| [Materiales](Materiales/) | Original de ImageGen y registro del prompt. |
| [MANIFIESTO.json](MANIFIESTO.json) | Formatos, dimensiones, hashes SHA-256, procedencia y configuración de importación. |

El original mide **1672 × 941**. La ampliación de aproximadamente **1,15×** usa vecino más próximo, que conserva el borde de los píxeles sin interpolar. La textura de origen conserva su nivel de detalle. Se inspeccionaron el máster y la vista a 960 × 540 con los hitos arquitectónicos legibles en ambos tamaños. Se verificó que los **2.073.600 píxeles** de la composición OpenRaster coinciden con el PNG, sin huecos ni solapes entre las capas visibles. La generación de origen es rasterizada. Las cuatro capas editables son zonas de la misma ilustración y tienen límites de selección; moverlas revelaría huecos.

## Alineación y reutilización

Coordenadas sobre 1920 × 1080, con origen arriba a la izquierda. Los rectángulos se expresan como `[x, y, ancho, alto]`.

| Recurso actual | Comparación y trabajo pendiente |
| --- | --- |
| `TramaC03/roofs.png` | El panorama anterior conserva valor como referencia de Trama. El nuevo máster recompone el taller a la derecha y libera el lado izquierdo. El original permanece en su ruta. |
| `TramaC03/wheel.png` | Reutilizable como capa gráfica. El montaje de comprobación encaja en `[1532, 502, 232, 232]` con eje **(1648, 618)** y pivote **(0,5, 0,5)**. El radio alfa máximo escalado es **110,2 px** dentro de un radio de marco de **116 px**. El montaje es estático. La armonización del tono cálido queda a criterio de Dirección. |
| `TramaC03/flow.png` | Necesita un trazado nuevo. En su posición actual, **0 de 5.890** centros de píxel con alfa caen dentro del contorno orientativo del cauce nuevo. La guía marca el umbral **(1189, 769)–(1349, 769)** y un posible punto de descarga lateral junto al lecho. El contorno sirve como referencia de alineación para producción de capas. |

**Opinión técnica.** La reserva oscura y la separación del alojamiento permiten una interfaz más ligera y una rueda independiente. El desnivel y la perspectiva del nuevo canal hacen inviable trasladar la capa antigua de agua sin redibujar su huella. La compuerta del fondo está pintada cerrada. Si en otro encargo se exige que también cambie de estado, necesitará arte independiente. El máster ya sirve como base seca para **Nueva**. Los estados de **Continuar** y **Movimiento reducido** conservan como referencia el caudal confirmado del perfil y la inmovilidad de la rueda en modo reducido.

## Preservación

Proyecto oficial `D:/Unity/NO SPARK IS YOURS`. Estado inicial de Git comprobado en `desarrollo/fundicion-base-saneada-20261124`, `9d047af574ca6e7cfbbe9f1bdb54c084b8d485a1`, con 37 archivos modificados y 40 sin seguimiento. La entrega reside en `ArtSources/Menu/BloqueA`, dentro del proyecto y fuera de `Assets`. La configuración del manifiesto corresponde a una futura importación. Las pruebas de este bloque son de archivo y revisión visual externa. La aceptación artística corresponde a Dirección.
