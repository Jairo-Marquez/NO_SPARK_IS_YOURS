# QA H16 LAPTOP · Huellas de regreso

## Resultado local

Entrega de arte de interfaz lista para auditoría e importación. **Unity NOT_RUN**. No se ejecutaron importación, EditMode, PlayMode, compilación C#, carga Resources ni validación del runtime de CELULAR. No se declara el hito integrado ni funcional en Unity.

Base `ee42cf1` declarada por el paquete. Se verificaron los SHA-256 de los **2.047/2.047 archivos** y la huella canónica `3e0b5833bf9ceb24486d2a5f0c2b5a100cf44d7524fd63ac3c88cec84a8889d0`. El ZIP no contiene `.git`; no se comprobó el commit contra Git ni origin/main. No se modificó la base.

| Comprobación ejecutada | Resultado |
|---|---|
| CRC del ZIP recibido | Sin errores |
| IDs contractuales | 7/7 exactos, sin extras ni duplicados |
| PNG runtime | 7/7 decodificados, RGBA 32×32 |
| Transparencia | 7/7 con alpha 0 y 255 y borde exterior transparente |
| Recorte | 7/7 con silueta contenida sin píxeles sobre el límite del lienzo |
| SVG | 7/7 XML válidos, trazados editables, sin texto ni referencias externas |
| Correspondencia SVG → PNG | 7/7 rasterizados de nuevo con Inkscape y comparados píxel a píxel, idénticos |
| Importadores | 7/7 inspeccionados con YAML, derivados de H15 y conformes al contrato |
| Metadatos | 26 GUID únicos, sin colisión con GUID detectados en la base; todos los archivos y seis carpetas con .meta |
| Catálogo | 7/7 rutas, GUID, dimensiones, PPU, pivotes y claves Resources coinciden |
| Diferencia en gris | 21/21 parejas difieren en al menos 100 píxeles por 24 niveles de luminancia o más sobre fondo oscuro |
| Láminas | 2/2 PNG 640×360 decodificados e inspeccionados visualmente |
| Escalas tipográficas | Referencia estática 100/125/150 %, icono 32 px, texto 14/17,5/21 px sin solapamientos observados |
| Ámbito | 46 archivos añadidos exclusivamente en H16Presentation y su .meta raíz |
| Código y configuración | Ningún cambio de gameplay, escenas, tests, Packages, ProjectSettings o guardados |

## Evidencia visual y medidas

`Guias/01_Estados_32px.png` muestra los siete recursos a tamaño real en oscuro, claro y gris. `Guias/02_Escalas_texto.png` muestra las tres escalas de texto. La revisión visual local distingue candado, puerta abierta, sello, ficha de continuidad, bandeja vacía, señal direccional y techo de refugio. Esta inspección no sustituye una prueba de reconocimiento con jugadores.

Contraste de colores sólidos de referencia: papel sobre carbón 9.84:1; tinta sobre fondo claro 12.39:1. Los contornos combinan ambos valores. Son medidas de paleta, no contraste mínimo de cada píxel antialias ni certificación de accesibilidad. La pareja con menor diferencia de gris es `service_locked` / `return_safe` con 269 píxeles distintos según el umbral anterior. Esta medida prueba diferencias gráficas, no significado perceptual por sí sola.

| ID | Caja alpha [x0,y0,x1,y1) | Píxeles con alpha mayor que cero |
|---|---|---|
| service_locked | [4, 1, 28, 29] | 570 |
| service_pending | [4, 3, 28, 30] | 498 |
| service_restored | [2, 2, 30, 30] | 646 |
| attempt_suspended | [6, 2, 27, 30] | 580 |
| attempt_empty | [2, 10, 30, 29] | 398 |
| next_objective | [4, 2, 30, 31] | 459 |
| return_safe | [1, 1, 31, 29] | 540 |

## Pendiente en equipo integrador

1. Auditar ambos incrementales y el commit base. Confirmar hashes antes de copiar, con respaldo y sin sobrescrituras.
2. Importar en Unity 6000.5.5f1 y revisar los siete Sprite Single, Full Rect, 128 PPU, pivote 0,5/0,5, Point, Clamp, sin mipmaps ni física. Comprobar carga de todas las claves y tamaño en la UI real.
3. Comprobar fondo claro/oscuro, foco, idioma español, textos largos y escalas de texto 100/125/150 %, incluyendo el ajuste de línea del checkpoint.
4. Verificar con fuentes existentes los estados bloqueado, pendiente, restaurado, sin intento e intento válido. Revisar retorno sin restaurar, servicios confirmados y recarga de perfil. Vivero nunca restaurado; Corazón bloqueado.
5. Comprobar fallback textual por recurso ausente y reducción de destellos. El módulo de arte es estático, no introduce animación ni controladores.
6. Ejecutar regresión y pruebas de CELULAR. No se ejecutaron tests heredados ni se modificaron sus archivos.

El GDD completo no está en el paquete. No se añadió canon. La semántica se deriva del encargo H16 y de CampaignGuide, WorldFacts y RefugeConsequences. No se escribieron partidas ni se hicieron commit, push o merge.
