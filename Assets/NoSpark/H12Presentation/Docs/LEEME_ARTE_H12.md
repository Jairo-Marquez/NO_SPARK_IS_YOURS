# H12 · La expedición viva · LAPTOP

Kit de presentación hidráulica: **47 sprites individuales, 47 fuentes SVG editables y seis guías comparativas PNG/SVG**. Incluye los 33 nombres obligatorios y 14 complementos. Todos son nuevos; no sustituye ningún recurso heredado. No contiene escenas funcionales, scripts de gameplay, prefabs, animadores ni sistemas de guardado.

## Base y autoridad

Base completa identificada: `6a83cb38f96ea3dcff6401139ec285ee3a7c0d6f`, abreviada `6a83cb3`. Se examinó la copia real `NO_SPARK_IS_YOURS-main (2)(4).zip`, cuyo comentario Git identifica ese commit. SHA-256: `86ecc5c5ec039391d2b3336a5ba37a432e315ee920ebf23dac75dd74d92bbea9`. Se inventariaron sus 1176 archivos y sus GUID, y se utilizó el TextureImporter de H11 como plantilla. Esta comprobación acredita la copia recibida; no autentica por sí sola el estado actual de GitHub ni de `main`.

Referencias consultadas: GDD v1.1, apartados 6.1 y 16.1; documento Dirección Creativa, apartados visuales y de legibilidad; sprites, fuentes y documentación H11 de la base. No se obtuvo un documento independiente completo de TRAMAVIVA 2.0. El contenido nuevo evita fijar historia, nombres de protagonista o explicaciones de Quietud.

## Dirección del distrito

Agua profunda `#172D3A`, servicio hidráulico `#356579`, cerámica `#ADC2B7` y reflejos/material `#D5C596`. Cobre envejecido `#917655`, contorno `#102532`. El cian `#64D9CF` queda localizado en energía o testigos activos, no cubre toda la arquitectura. La circulación de agua usa azul grisáceo y ondas, con direcciones visibles.

El suelo mantiene contraste bajo y juntas discretas. Bordes, herrajes, cajones, grietas reparadas y apoyos aportan identidad al perímetro. Los huecos tienen alpha: la transparencia no crea por sí sola límites de movimiento. Maquinaria, peligros, enemigos y efectos siguen siendo capas independientes.

| Sala | Arquitectura y circulación | Lectura dominante |
|---|---|---|
| `room_pressure_lock` | Esclusas opuestas, tres depósitos, banda de servicio inferior | Presión contenida y boquillas |
| `room_turbine_walk` | Anillo claro y rotor central oscuro | Recorrido perimetral y riesgo mecánico |
| `room_canal_switch` | Pasarelas en Y, distribuidor y cabeceras separadas | Elección de canal |
| `room_broken_span` | Dos estribos y tablero interrumpido | Vacío, restos y reparación visible |
| `room_silt_archive` | Bancos de filtro, cajones y pasillo alternado | Sedimento, servicio y desvío |
| `room_return_current` | Dos tramos opuestos unidos por un codo | Ida, retorno y dirección del agua |
| `room_overflow_chamber` | Cuenco octagonal y puentes en cruz | Centro de distribución y rebose |

Son **propuestas de composición**, no siete misiones nuevas. `Salas_H12.json` contiene anclajes normalizados de referencia artística, no coordenadas físicas ni un contrato que CELULAR deba implementar. La planta en Y no decide ni bloquea rutas. El parche de puente es una capa visual opcional, no autoriza a inventar una mecánica de reparación.

## Recursos, escala y pivotes

El inventario CSV exterior y `Data/Recursos_H12.json` relacionan cada nombre, función, dimensiones, estado y ruta exacta. Los 47 PNG de Resources tienen clasificación `asset_integrable_piloto`: recursos terminados para este paquete piloto, utilizables y editables; no se presentan como arte final comercial. Las seis láminas y sus SVG son `guia_referencia`, no assets de nivel jugable certificado.

| Familia | PNG | Rejilla de dibujo | Pivote | PPU |
|---|---|---|---|---|
| Siete salas y parche de puente | 1024 × 768 | 256 × 192 | Centro (0.5, 0.5) | 128 |
| Objetos, enemigos, efectos, señales y módulos | 512 × 512 | 128 × 128 | Centro; enemigos: pies (0.5, 0.18) | 128 |
| Marco `hud_route_panel` | 1024 × 512 | 256 × 128 | Centro | 128 |

Rasterización SVG en rejilla lógica y ampliación entera ×4 mediante vecino próximo. Importación: Sprite (2D and UI), Single, Point, Full Rect, sin mipmaps, sin compresión, alpha, Clamp y generación automática de física desactivada. No se depende de un importador SVG: Unity consume los PNG. Las fuentes son editables con Inkscape u otro editor SVG.

A escala 1, una sala mide 8 × 6 unidades y un lienzo de objeto 4 × 4. No utilizar todos los objetos a escala 1 por defecto. Para ajustar un sprite a un ancho deseado: `escala = ancho_unidades * 128 / ancho_png_visible`; usar el rectángulo alpha visible del inventario QA, no el margen transparente del lienzo. Mantener X/Y uniformes. El GDD propone protagonista de unos 32 × 40 píxeles y enemigos de 24–48 píxeles: contrastar sus siluetas con el jugador existente y la cámara real antes de fijar escala. No hay estadísticas nuevas asociadas al tamaño.

El marco HUD tiene borde de 64 píxeles para 9-slice y un área vacía para datos reales. Ninguna imagen incorpora números, opciones de recompensa, botones o textos simulados. El consumidor elige fuente y contenido dinámicos: punto de partida 18 píxeles a 1280 × 720, comprobar escalas 100/125/150 %, resoluciones 640 × 360 a 1920 × 1080 y contraste de texto mínimo 4.5:1. La comprobación estática de contraste se incluye en QA; legibilidad real con HUD y combate queda pendiente.

## Gramática de estados

| Fase | Forma y respuesta | Uso |
|---|---|---|
| Aviso | Contorno discontinuo ámbar, sin chorro ni arco activo | Preparación del peligro real |
| Activo | Líneas continuas, chorro/ondas/zigzag/escombro diferenciados | Solo mientras la lógica confirme actividad |
| Recuperación | Trazos tenues localizados | Al terminar la actividad real |
| Mecanismo inactivo | Marca horizontal o palanca inclinada | No significa interacción completada |
| Mecanismo activado | Marca de confirmación, posición cambiada y testigo localizado | Tras confirmación real de CELULAR |

Válvula, palanca y checkpoint conservan la misma base y pivote entre estados. El checkpoint no representa un guardado si el sistema existente no lo ha confirmado. `route_safe_marker` señala menor riesgo relativo, no inmunidad; la ruta arriesgada usa triángulo y exclamación. Las categorías pieza/reliquia son señales gráficas, no nuevas ofertas ni pagos.

Las tres propuestas de enemigo distinguen alto/visor ancho, ancho/doble cámara y bajo/patas laterales. Los nombres de archivo son identificadores de integración. No fijan un nuevo enemigo canónico, biografía, ataque, vida o recompensa.

**Semilla** representa proyectil, área persistente y tres pulsos, conforme al GDD; **Retorno**, ida y vuelta. Los iconos no agregan explosión, teletransporte, daño ni rebotes. El zigzag de `effect_spark` conserva el signo de Chispa.

`Animacion_sugerida.json` propone corriente de tres fotogramas a 6 fps como punto de partida visual. Presión y activación se sincronizan con eventos reales, sin imponer duraciones de aviso, daño o invulnerabilidad. La respuesta al impacto es localizada; evitar destellos de pantalla completa. No se incluyen Animator ni clips verificados.

La canaleta seca/húmeda comparte geometría. **Una instalación temporalmente activada no equivale a restauración permanente.** La variante con agua en refugio debe mostrarse únicamente tras el hito persistente real correspondiente. La lámina antes/después ilustra un estado confirmado hipotético, no certifica que la operación haya ocurrido.

## Integración

1. Cerrar Unity y extraer el ZIP exterior fuera del proyecto. Conservarlo como fuente de recuperación.
2. Ejecutar desde la carpeta extraída, sustituyendo la ruta del proyecto:

```bash
python Instalar_H12.py --project "/ruta/NO_SPARK_IS_YOURS" --package H12Presentation_incremental.zip --manifest Manifest_H12.json --verify-only
```

3. Si informa `VERIFIED_READ_ONLY`, instalar:

```bash
python Instalar_H12.py --project "/ruta/NO_SPARK_IS_YOURS" --package H12Presentation_incremental.zip --manifest Manifest_H12.json --install
```

El verificador no escribe ni crea respaldos. Exige el commit completo cuando existe `.git` y contrasta además los hashes de los 1176 archivos heredados de la copia base, también cuando se trabaja sin `.git`. Archivos adicionales ajenos se conservan. Si la base ha cambiado, se detiene: no sustituir el manifiesto para forzarlo. El instalador comprueba rutas, SHA-256, versiones, GUID y conflictos antes de crear archivos. Nunca sobrescribe un contenido distinto. Una instalación idéntica se reconoce sin duplicarla.

El respaldo queda fuera del proyecto, por defecto en `Backups_H12` junto al incremental. Contiene los archivos preexistentes del módulo, si los hubiera, y un registro de las incorporaciones nuevas. Al ser un módulo totalmente nuevo, el respaldo inicial puede contener solamente ese registro. No es una copia completa del proyecto.

Para retirar exclusivamente lo añadido, usar la ruta de respaldo que informa la instalación:

```bash
python Instalar_H12.py --project "/ruta/NO_SPARK_IS_YOURS" --restore-backup "/ruta/Backups_H12/H12_antes_ID.zip" --verify-only
python Instalar_H12.py --project "/ruta/NO_SPARK_IS_YOURS" --restore-backup "/ruta/Backups_H12/H12_antes_ID.zip" --install
```

La retirada verifica los hashes y conserva una copia de los recursos retirados. Si un archivo cambió después de instalar, se detiene y preserva el trabajo. Mantener Unity cerrado también durante la retirada. El respaldo puede contener trabajo local: conservarlo en un lugar privado.

4. Abrir Unity 6000.5.5f1 y dejar importar. No copiar `ArtSource` encima de H11 ni regenerar GUID.
5. Cargar cada sprite por su nombre exacto, sin extensión:

```csharp
Sprite icon = Resources.Load<Sprite>("NoSpark/H12Presentation/interact_valve_idle");
```

El ejemplo no es un script añadido. Solo `H12Presentation/**` y su `.meta` raíz forman el payload Unity. No incluye `.meta` de `Assets` ni `NoSpark`, que ya existen. No importar las carpetas exteriores de informes como Assets.

## Guías y procedencia

Seis láminas: salas/composiciones; peligros/mecanismos; rutas/actores/efectos; HUD/módulos/refugio; restauración/regreso; paleta/legibilidad. Las vistas están compuestas a partir de los PNG reales del paquete y etiquetadas como referencias. No son capturas de Unity.

Arte nuevo asistido por Codex mediante dibujo vectorial SVG, rasterizado con Inkscape y Pillow. No se incorporaron bancos de imágenes, tipografías al runtime ni imágenes de un generador raster. La única referencia ajena al kit es el gato provisional de StageA ya presente en la base, incrustado únicamente en la guía de refugio para contexto visual. No se crea otro protagonista ni se copia ese personaje a Resources. Las fuentes de las láminas incluyen sus imágenes embebidas y son autocontenidas.

No se agregan sonidos. Intención opcional: flujo localizado mientras circula agua, respuesta breve de mecanismo al confirmarse, caída de presión al finalizar actividad. Los eventos y archivos de audio quedan a cargo del sistema existente; no hay audio nuevo de procedencia incierta.

## Validación pendiente en Unity

- Confirmar los 47 Resources.Load<Sprite> y sus importadores; comparar con el catálogo.
- Comprobar las siete plantas con cámara y jugador reales, jerarquía de dibujo, alpha, bordes y escala. Las ilustraciones no definen colisiones ni garantizan transitabilidad.
- Encajar zonas de aviso/actividad con el área física real; no estirar siluetas sin ajustar su pivote.
- Confirmar que presión, corriente, electricidad y escombros se distinguen a tamaño de juego y en escala de grises.
- Alternar los tres pares de mecanismos y la canaleta sin salto de base; probar animación de agua y respuesta localizada.
- Revisar HUD a distintas resoluciones sin cubrir rutas, protagonista o peligros; comprobar Semilla y Retorno con sus habilidades reales.
- Mostrar agua del refugio solo tras restauración real persistente, también al recargar y regresar sin completar.
- Ejecutar los tests existentes y la integración de CELULAR. Esta entrega no modifica ni ejecuta sus pruebas.

La QA adjunta diferencia las verificaciones Python/PNG/SVG/metadatos y ensayos de instalación realmente ejecutados de las pendientes. **No se ejecutó Unity, no se certifica una expedición jugable ni se declaran tests EditMode aprobados.**
