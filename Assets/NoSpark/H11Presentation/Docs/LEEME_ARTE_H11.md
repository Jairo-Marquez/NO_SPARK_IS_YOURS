# H11 · Embalse suspendido · Dirección visual y contenido

Base inspeccionada: `22dc92ff85a54ecb00499e047d0ba7fe32b6d169`, identificada en el comentario del ZIP fuente adjunto. SHA-256 fuente: `1e27835792be3bffb955218b0e9494dd398c8cf5b017b1e85a3912fd8ae44632`. No se afirma verificación autenticada del remoto GitHub.

Este módulo añade únicamente `Assets/NoSpark/H11Presentation/**` y `H11Presentation.meta`. No crea jugabilidad, hidráulica, combate, jefe funcional, misiones, UI global, recompensas o guardado. CELULAR conserva esa responsabilidad. No cambia H11Gameplay, Core, Operation, World, escenas anteriores, Packages, ProjectSettings o URP. No hay C#, ensamblados nuevos, commits ni pushes.

## Dirección artística

El Embalse ocupa la cota alta: agua oscura, plataformas de cerámica clara, contrafuertes y maquinaria expuesta. Las islas se leen como lugares seguros por su superficie limpia y borde continuo. El agua y los huecos se separan de ese suelo por valor y silueta. Las franjas de borde son señales, no colliders ni daño implementado.

La paleta central es #172D3A, #356579, #ADC2B7 y #D5C596. El cobre envejecido #8b7155 aparece en anclajes y conductos; el cian intenso #64d9cf se limita a testigos activos y señales importantes. La circulación usa reflejos azul grisáceo, trazos abiertos y dirección; el agua quieta usa anillos cerrados. Las diferencias no dependen solo del color.

La Bomba madre tiene dos cámaras laterales, cuerpo cerámico abombado, rotor central, manómetro y ramales amplios. El estado activo cambia rotor/testigo/aguja, conservando la máquina en su sitio. La capa `mother_pump_danger_overlay` añade un anillo visual de aviso y tres triángulos; puede superponerse con el mismo rectángulo, escala y pivote. Activación no significa restauración ni ataque automático.

Las guías de agua y los apoyos de las pasarelas refuerzan altura y servicio. Los detalles se concentran en el borde; no hay texto diminuto dentro de los sprites ni ruido de suelo que parezca una amenaza. No se copiaron ni recolorearon PNG de Vivero, Fundición u otros hitos. Los dibujos SVG son originales de esta entrega, coherentes con el lenguaje vectorial nativo del proyecto, rasterizados a PNG con Inkscape. Se incluyen las 26 fuentes editables. Autoría asistida por Codex mediante trazado SVG nuevo y rasterización con Inkscape. No se usó un modelo generador de imágenes, recursos de stock, música o audio externo.

## Recursos exactos y función

Ruta: `Assets/NoSpark/H11Presentation/Resources/NoSpark/H11Presentation/`.

| PNG obligatorio | Función visual |
|---|---|
| reservoir_dark_water.png | Agua profunda detenida, reflejos cerrados y quietos. |
| reservoir_flowing_water.png | Circulación con bandas abiertas y direcciones de corriente. |
| service_bridge_broken.png | Pasarela con interrupción central transparente y extremos rotos. |
| service_bridge_active.png | Mismos apoyos; tablero continuo y marcas de paso encendidas. |
| mother_pump_idle.png | Bomba madre detenida, testigo sin actividad. |
| mother_pump_active.png | Misma máquina en marcha; rotor/testigo y manómetro diferenciados. |
| channel_dry.png | Canal cerámico con sedimento y grietas. |
| channel_flowing.png | Mismo canal con agua y dirección legible. |
| gate_closed.png | Bastidor fijo con hoja que atraviesa el paso. |
| gate_open.png | Mismo bastidor y hoja recogida; abertura visible. |
| return_marker.png | Regreso: flecha curva reconocible, sin extracción automática. |
| refuge_gutter_dry.png | Canaleta y cuenco del refugio sin suministro. |
| refuge_gutter_flowing.png | Misma canaleta con vertido, agua en el cuenco y ondas. |

Complementos: `reservoir_edge`, `ceramic_buttress`, `island_floor`, `ceramic_tile`, `pressure_pipe`, `pipe_elbow`, `route_sign`, `edge_warning`, `mother_pump_danger_overlay`, `flow_arrow_overlay` y `water_current_01/02/03`. El catálogo completo con claves y función está en `Data/Sprites_H11.json` y en la tabla CSV exterior.

## Tamaño, pivotes e importación

Los 26 recursos son PNG RGBA de 512×512. Agua y baldosa son opacos intencionalmente; los demás tienen alfa y margen transparente. Las seis parejas comparten literalmente su grupo SVG `object`, tamaño y encuadre. La capa `state` cambia el estado; una hoja de compuerta se recoge o un tablero se completa sin mover los apoyos.

Metadatos: Sprite (2D and UI), modo Single, Full Rect, pivote (0,5; 0,5), PPU 128, filtro bilinear, sRGB, sin mipmaps ni compresión destructiva y sin generación de forma física de respaldo. A escala uno el rectángulo completo ocupa 4×4 unidades; el objeto visible puede ocupar menos por el margen. CELULAR puede aplicar otra escala coherente para el distrito, pero debe conservarla en ambas variantes. La Bomba admite más presencia visual que las piezas de servicio; comprobarla junto al protagonista antes de fijar tamaño.

```csharp
Sprite sprite = Resources.Load<Sprite>("NoSpark/H11Presentation/mother_pump_idle");
```

No incluyas extensión al cargar. Las claves exactas son los nombres de la tabla sin `.png`. No recortes cada imagen por su alfa ni cambies el pivote al pasar de un estado a otro. El overlay de peligro comparte el lienzo de la Bomba. Los sprites no generan colisiones; las crea y verifica CELULAR sobre su geometría real. Los SVG son fuentes de autoría: no hace falta instalar un paquete SVG para jugar.

## Circulación, peligros y confirmación

`water_current_01/02/03` son capas transparentes desplazadas por fases. `Data/Animacion_sugerida.json` propone un bucle visual de 6 fps sobre `reservoir_flowing_water`; es una propuesta de presentación revisable, no un tiempo de jugabilidad. CELULAR decide cuándo animar, repetir o detener, y debe revisar uniones y ritmo en Unity. No se añade un controlador de animación o shader.

Agua en movimiento, puente iluminado o Bomba activa **no certifican por sí solos un hito de restauración**. La maquinaria puede funcionar durante la operación. La canaleta del refugio debe pasar a `refuge_gutter_flowing` cuando exista la confirmación permanente real del servicio, nunca solo por entrar al distrito, elegir un canal o activar un aparato.

`Data/Microtextos_es.json` contiene doce sugerencias breves: entrada, agua detenida, compuerta cerrada/abierta, puente interrumpido/activo, Bomba detenida/activa/peligrosa, canal elegido y dos regresos. Muestra cada mensaje solo cuando el estado real corresponda. El regreso incompleto se usa si el hito permanente aún está pendiente; no basta con que el intento actual no lo haya completado si un perfil anterior ya lo tenía restaurado. No se fijan nombres, biografías o nuevos diálogos canónicos.

Intención sonora opcional: resonancia corta en apoyos cerámicos, roce de agua al circular, impulso grave de la Bomba y aviso seco anticipado ante peligro. El aviso debe ser distinguible del ambiente. Es solo dirección de eventos para CELULAR; no se incluyen archivos de audio, música ni procedencias sin verificar.

## Guías visuales

- `Guia_estados_H11`: seis parejas, lectura a 48 px sobre fondos claro/oscuro, Bomba con peligro y marca de regreso.
- `Vista_general_H11`: islas, pasarelas y Bomba en una composición orientativa, antes/después y cambio de la canaleta. No es una escena Unity, no impone posiciones a H11Gameplay y no prueba que el recorrido sea transitable.
- `Kit_ambiental_H11`: colección complementaria y capas de corriente.

Las tres guías están en PNG y SVG. Son renders estáticos de los recursos; no son capturas de Unity. La restauración se propone como una combinación de movimiento del servicio, guías de paso y agua en el refugio, no como un recolor global.

## Instalación segura

Con Unity cerrado y una copia del proyecto conservada, extrae el ZIP exterior en una carpeta auxiliar y comprueba el SHA-256 del incremental. El paquete incluye dos copias idénticas del contenido: el ZIP incremental y el payload visible; instala una sola mediante el instalador.

```text
python Instalar_H11.py --project "RUTA/PROYECTO" --package "H11Presentation_incremental.zip" --manifest "Manifest_H11.json" --verify-only
```

Ese modo no crea carpetas, respaldo ni archivos. Tras `VERIFIED_READ_ONLY`, sustituye `--verify-only` por `--install`. Se crea un respaldo antes de escribir, por defecto en `Backups_H11` junto al ZIP auxiliar, fuera del proyecto. Puedes indicar `--backup-dir`. El instalador rechaza respaldos dentro del proyecto para no importarlos como contenido.

Se validan rutas, hashes del ZIP y de cada archivo, metadatos, GUID y, cuando existe `.git`, HEAD. Un archivo distinto se conserva y bloquea la instalación completa. No existe un modo forzado. Una instalación idéntica devuelve `ALREADY_INSTALLED`. Los archivos de otros módulos no se escriben ni se incluyen en el respaldo.

El respaldo conserva los archivos anteriores de H11Presentation, su metadato raíz y la lista con hashes de archivos nuevos. Para comprobar una retirada:

```text
python Instalar_H11.py --project "RUTA/PROYECTO" --restore-backup "RUTA/H11_antes_ID.zip" --verify-only
```

Si es compatible, usa `--install` en vez de `--verify-only` para volver al estado anterior. La retirada comprueba hashes, conserva los archivos retirados en otro ZIP y elimina solo los archivos que creó esa instalación. Si alguien los editó, se detiene. Los originales no se sobrescriben. No retires recursos que CELULAR ya haya referenciado sin coordinarlo.

## QA real y pendiente

El reporte exterior distingue comprobación estática y pruebas del instalador realmente ejecutadas de la importación pendiente. Se verifican PNG, alfa, tamaño, fuentes, parejas, metadatos de todas las carpetas, GUID, rutas y hashes. No hay Unity disponible en este entorno y no se han ejecutado importación, EditMode, carga Resources, animación ni gameplay. No se certifican colisiones, jefe, hidráulica o guardado.

En Unity: importar sin errores, comprobar Sprite/PPU/pivote/Full Rect, cargar las 26 claves, revisar lectura a escala de cámara, uniones y fases del agua, superposición del peligro, continuidad visual de puentes y compuertas, y contraste con HUD/protagonista. Con CELULAR: verificar que el estado de la canaleta sigue el hito confirmado y no una activación temporal. Conservar sus tests de regresión sin cambios.
