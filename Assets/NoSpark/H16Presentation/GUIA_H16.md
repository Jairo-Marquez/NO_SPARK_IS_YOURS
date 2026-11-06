# H16 · Huellas de regreso

Siete indicadores opcionales para el refugio y la preparación. Base declarada `ee42cf1`, Unity 6000.5.5f1 URP 2D. Los 2.047 archivos recibidos coinciden con el manifiesto base. No se incluye `.git`, por tanto no se ha verificado HEAD ni origin/main de manera independiente. El encargo no aporta GDD completo y el arte se limita a la semántica contratada.

## Uso

`Resources.Load<Sprite>("NoSpark/H16Presentation/<id>")`. Catálogo JSON con rutas exactas, GUID, condiciones y dimensiones. Todos los iconos son PNG RGBA de 32×32, pivote central, 128 PPU, Sprite Single Full Rect, Point, Clamp, sRGB, sin mipmaps, compresión ni física de respaldo. Su tamaño natural en mundo es 0,25×0,25 unidades. Su uso previsto es UI, dibujados a 32×32 píxeles lógicos sin deformación. No requieren plugin SVG. Los originales son editables, los PNG son el recurso runtime.

| ID | Señal por forma | Emplazamiento recomendado |
|---|---|---|
| service_locked | Candado cerrado | Estado de servicio no habilitado |
| service_pending | Puerta abierta y puntos | Estado habilitado sin restauración |
| service_restored | Sello y verificación | Servicio confirmado por CampaignGuide.Restored |
| attempt_suspended | Ficha, pausa y continuidad | Junto al checkpoint válido y acción existente de reanudar |
| attempt_empty | Bandeja y raya | Resumen sin intento suspendido |
| next_objective | Señal con poste | Junto al texto de CampaignGuide.Next |
| return_safe | Techo y flecha de entrada | Resumen de regreso, con o sin servicio restaurado |

Vivero permanece PendingRestoration y Corazón Blocked. El sello no se utiliza por leer un registro, volver al refugio, completar una interacción o ceder energía. Restaurar y leer son estados distintos. El retorno no presupone guardado exitoso. Usar las fuentes existentes, sin añadir flags.

## Disposición y accesibilidad

Reservar un slot de 32×32, 8 px entre icono y texto y al menos 4 px respecto del marco. Altura de fila mínima 40 px; crecer si el texto ocupa más de una línea. Centrar el icono con la primera línea. Texto siempre prioritario y legible si falta el recurso. Mantener icono a 32 px en escalas de texto 100/125/150 %, con fuentes 14/17,5/21 px en la lámina. Usar las preferencias y la fuente reales del proyecto al integrar. No reducir el texto para hacerlo caber.

Orden visual de atrás hacia delante: fondo, foco de selección existente, icono, etiqueta. Conservar hitboxes y navegación existentes. Tintado blanco y alpha normal; evitar volver gris todo el icono por duplicar un estado disabled. El doble contraste de carbón y papel mantiene el contorno sobre superficies claras y oscuras. La marca restaurada usa un acento cian pequeño; su significado descansa en la verificación, no en el color. No animar, parpadear ni pulsar. Compatible por diseño estático con reducción de destellos, pendiente de comprobación runtime.

Si un sprite falta o no carga, omitir el icono, conservar el texto H14/H15 y el comportamiento existente. El paquete no implementa ese fallback ni modifica la UI. CELULAR controla las condiciones y la carga opcional.

## Integración segura

Auditar primero `MANIFEST_H16_LAPTOP.json` contra el ZIP y la base. Si se usa Git, comprobar localmente `git rev-parse --short=7 HEAD` y la base esperada `ee42cf1`. Si se usa el snapshot suministrado, comprobar sus 2.047 hashes y huella canónica. Conservar copia del proyecto antes de integrar. Extraer a carpeta temporal y revisar que todas las entradas sean H16Presentation o su `.meta` raíz. Copiar exclusivamente archivos nuevos. Si existe H16Presentation o alguno de sus GUID en otro lugar, detenerse y comparar; no sobrescribir. El incremental no incluye los directorios Assets/NoSpark ya existentes ni sus metadatos.

Combinar con CELULAR solo después de auditar ambos ámbitos. Abrir Unity, esperar la importación y confirmar los siete Resources.Load<Sprite>, ajustes del importador y ausencia de errores. Revisar estado inicial, tres servicios confirmados, intento vacío/suspendido y retorno sin restaurar. Repetir con recurso ausente, preferencia de reducción de destellos y escalas 100/125/150 %. No incluye scripts, escenas, integración de gameplay ni pruebas C#.

## Láminas

`Guias/01_Estados_32px.png` compara siete iconos a tamaño real sobre oscuro, claro y gris. `Guias/02_Escalas_texto.png` compara tres escalas tipográficas. Ambas son referencias de 640×360 y no capturas de Unity. Inspeccionar a 100 % de zoom. El texto de estas láminas no está rasterizado en los iconos runtime.
