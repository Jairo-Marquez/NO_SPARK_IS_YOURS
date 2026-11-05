# Archivo de Ecos · Macrohito 13 · LAPTOP

Entrega de arte y presentación: **36 IDs contractuales y 12 complementarios**, todos como PNG importables con fuentes SVG editables. Las ocho salas se acompañan de referencias a 640×360, una vista general, estados, módulos y consecuencias visibles en el refugio. No hay escenas funcionales ni scripts de gameplay.

## Base examinada

Commit completo: `225fd24193668b9d3a22681a7f5ea0f9d091c8ed` (`225fd24`). La copia adjunta `NO_SPARK_IS_YOURS-main (3)(3).zip` contiene 1431 archivos, no contiene H13 y declara ese identificador Git en su comentario. SHA-256 del original: `70236b2308edd6d5250ab37368e4e13f88e37a69ae538d757af1df26964efe0b`. ProjectVersion confirma Unity 6000.5.5f1. Se leyeron AGENTS.md y metadatos reales de H12/H11; no se autenticó el remoto actual de GitHub.

Referencias de diseño: GDD v1.1, §§12–13 y 16; Dirección Creativa, páginas 20–21, y recursos reales de la base. El GDD describe registro y repetición de tiros, barrido y cobertura para Archivista. Los sprites representan esa familia visual; no implementan ni amplían patrones, valores o reglas. El guardián mecánico no representa al habitante archivista del refugio.

## Identidad y composición

Paleta principal: fondo/tejidos `#282539`, placas `#554D68`, piedra cálida `#87786D`, lectura/bordes `#C1B4A0`. Cobre `#9b795a`, sombra `#171724`, papel `#ddcfb7`. Cian `#65d9d1` solo en centros de energía y pequeños testigos confirmados. Aviso ámbar `#f0cb7d` con discontinuidad o triángulo, distinto de las luces de lectura tenues.

El Archivo guarda memoria en soportes físicos: fichas, placas, cajones, tela, lentes y lectores articulados. La profundidad procede de zócalos oscuros, caras frontales y tapas iluminadas; no depende de iluminación URP nueva. El detalle se concentra en perímetro, anaqueles y máquinas. Los corredores y áreas centrales son menos contrastados que los actores.

| Sala | Composición y uso visual |
|---|---|
| `room_entry_gallery` | Nave de tela, nichos pareados, atril al fondo y eje central |
| `room_label_hall` | Bahías desplazadas, corredor quebrado y etiquetas colgantes |
| `room_moving_stacks` | Bancos sobre raíles, apoyos alternos y crucero despejado |
| `room_index_crossing` | Planta en cruz y pedestal cuadrado de fichas |
| `room_copy_loom` | Telar elevado, banco lateral y gran espacio frontal |
| `room_seal_vault` | Recinto achaflanado, doble umbral y depósitos grabados |
| `room_echo_records` | Anaqueles en media corona, nicho de proyección y mesas bajas |
| `room_archivist_chamber` | Estrado de placas, cortinajes altos y coberturas alternas |

Estas plantas son assets del kit. Su mobiliario y bordes deben corresponder a la geometría que CELULAR decida integrar. No incluyen colisiones ni certifican transitabilidad. Las superposiciones de actores e interacciones de las láminas son ejemplos artísticos, no instrucciones para imponer nuevas misiones.

## Qué significa cada capa

| Elementos | Significado |
|---|---|
| Suelo, tejidos, juntas, placas abstractas, muebles periféricos | Decorativos; no conceden progreso ni representan peligros |
| Columnas, anaqueles y paneles | Pueden representar cobertura **cuando** se emparejen con geometría y estado reales |
| Aviso discontinuo, flechas de movimiento, borde tenue | Preparación, actividad y recuperación, sincronizadas con la lógica |
| Visores con guion/marca y palancas izquierda/derecha | Estados de interacción distinguibles por forma y posición |
| Fragmento roto / placa completa | Progreso visual de un registro; no establece cantidad ni duplicación |
| Gate abierto/cerrado | Estado real de salida; el sprite no desbloquea nada |
| Proyector encendido y balda de registros | Servicio y registros confirmados por persistencia real |

Los pares comparten bastidor, dimensiones y pivote. La abertura de anaquel y puerta se distingue por un hueco central, no solo por color. El panel en recuperación no lleva flechas activas ni contorno de aviso. `cover_warning_zone` es una plantilla visual para ajustar a la zona física real; no usar sus límites como fuente de daño.

Las placas llevan trazos abstractos, sin texto narrativo, nombres ni cifras pequeñas. Las etiquetas no canonizan un alfabeto. `enemy_echo_proxy` es una propuesta gráfica de réplica mecánica; su identificador no crea un nuevo enemigo canónico. El Centinela utiliza un visor ancho para expresar barrido, conforme al GDD.

## Archivista y secuencias

El guardián se reconoce por corona de fichas, visor horizontal, cuatro brazos lectores y cuerpo de archivo alto. Su silueta es distinta de la Bomba madre circular. Reposo conserva brazos recogidos; actividad los extiende; exposición separa las placas del centro. La exposición solo debe mostrarse si existe el estado correspondiente: no exige inventar una fase de vulnerabilidad y no equivale a victoria.

Eco conserva el doble contorno del GDD. El rastro de proyectil es direccional y no fija trayectoria, velocidad o alcance. La recuperación propone aproximación de placas, confirmación visual y placa completa. La victoria propone liberar placas, confirmar el evento real y mostrar salida abierta cuando corresponda. No añade recompensas ni altera condiciones de victoria.

`Data/Secuencias_H13.json` describe estas propuestas sin duraciones obligatorias, controladores ni Animator. Sincronizar con los eventos reales, mantener visible el aviso durante la ventana real y evitar destellos de pantalla completa. Ninguna imagen escribe guardados.

## Dimensiones e importación

| Familia | Lienzo PNG | Rejilla original | Pivote | PPU |
|---|---|---|---|---|
| Ocho salas | 1280×896 | 320×224 | Centro (0.5, 0.5) | 128 |
| Guardián, tres estados | 768×768 | 192×192 | Base (0.5, 0.10) | 128 |
| HUD de progreso | 1024×512 | 256×128 | Centro | 128 |
| Otros objetos y efectos | 512×512 | 128×128 | Centro | 128 |
| Dos enemigos | 512×512 | 128×128 | Base (0.5, 0.14) | 128 |

PNG RGBA, rasterizados en su rejilla original y ampliados ×4 con vecino próximo. Sprite (2D and UI), Single, Full Rect, Point, Clamp, sin mipmaps ni compresión y sin generar física automáticamente. El panel HUD admite 9-slice con bordes de 56 píxeles. Las guías son texturas de documentación fuera de Resources.

A escala 1 una sala mide 10×7 unidades; un objeto de lienzo 512 mide 4×4 y el guardián 6×6. **No dejar todos los objetos a escala 1 por defecto.** Para un ancho visible deseado W: `escala = W * 128 / ancho_alpha_png`. Usar el rectángulo alpha del catálogo y mantener escalado uniforme. Comparar con protagonista y cámara reales. Las referencias muestran tamaños sugeridos de 32–40 píxeles para personajes y mayor para el guardián; no prueban su escala final en Unity.

`effect_archive_light` es una máscara de luz decorativa: usar alpha sugerido 0.10–0.22 y colocarla bajo actores y señales; no usar el cono opaco del PNG como peligro. No requiere shaders o plugins adicionales. No se ha probado la apariencia con las luces URP del proyecto.

Los SVG de ArtSource tienen grupos `base` y `state`, patrones de material y formas vectoriales editables. No se requiere un importador SVG en Unity: el consumidor carga los PNG. Tras editar un SVG, rasterizar de nuevo respetando dimensiones/pivote y conservar su `.meta` existente.

## Contrato con CELULAR

Ruta exacta de los 48 sprites:

`Assets/NoSpark/H13Presentation/Resources/NoSpark/H13Presentation/`

```csharp
Sprite sprite = Resources.Load<Sprite>("NoSpark/H13Presentation/cover_stack_open");
```

Los 36 nombres obligatorios aparecen en `Inventario_36_contractuales.csv`. El catálogo JSON contiene las 48 rutas, estado real, clasificación, dimensiones, pivotes y bounds alpha. Los IDs y Resources keys son el contrato; los demás JSON son referencias opcionales sin dependencia de clases de CELULAR.

No contiene Canvas, menús, controladores, cámara, jugador, scripts de combate, recompensas o guardado. La única imagen del protagonista aparece en las guías, a partir del recurso provisional ya existente; no se fija un nombre ni se entrega otro personaje.

## Instalación segura

1. Extraer el ZIP exterior fuera del proyecto y cerrar Unity.
2. Desde esa carpeta, comprobar sin escrituras:

```bash
python Instalar_H13.py --project "/ruta/NO_SPARK_IS_YOURS" --package H13Presentation_incremental.zip --manifest Manifest_H13.json --verify-only
```

3. Solo si responde `VERIFIED_READ_ONLY`, instalar:

```bash
python Instalar_H13.py --project "/ruta/NO_SPARK_IS_YOURS" --package H13Presentation_incremental.zip --manifest Manifest_H13.json --install
```

Con Git, exige HEAD exacto `225fd24193668b9d3a22681a7f5ea0f9d091c8ed`, permitiendo trabajo local de CELULAR fuera del módulo. Sin Git, exige la huella de los 1431 archivos de la copia base; admite exclusivamente la conversión CRLF/LF en textos UTF-8, sin reescribirlos. En una copia sin Git, instalar LAPTOP antes de parches que modifiquen archivos heredados. Los archivos adicionales son compatibles.

Valida CRC, nombres y rutas, hashes, GUID internos y colisiones con el proyecto. Ante archivos distintos ya existentes se detiene: no hay opción de forzar sobrescritura. Una instalación idéntica no se duplica. No toca archivos ajenos ni cambia Git, Packages o ProjectSettings.

Antes de crear recursos, guarda el estado previo del módulo en `Backups_H13`, fuera del proyecto y junto al incremental por defecto. Puede indicarse `--backup-dir`. Si el módulo aún no existía, el respaldo contiene el registro para retirar los archivos nuevos; no es una copia de todo el proyecto. Conservarlo.

Retirada segura con Unity cerrado, usando la ruta de respaldo indicada por la instalación:

```bash
python Instalar_H13.py --project "/ruta/NO_SPARK_IS_YOURS" --restore-backup "/ruta/Backups_H13/H13_antes_ID.zip" --verify-only
python Instalar_H13.py --project "/ruta/NO_SPARK_IS_YOURS" --restore-backup "/ruta/Backups_H13/H13_antes_ID.zip" --install
```

La retirada comprueba los hashes y conserva una copia de los recursos retirados. Si cambió algún archivo después de instalar, se detiene para preservar el trabajo. No extraer el respaldo a ciegas sobre un módulo editado.

## Procedencia, alcance y referencias

Los 48 sprites fueron dibujados con fuentes SVG propias asistidas por Codex y rasterizados con Inkscape/Pillow. Continúan la técnica editable del proyecto, con geometría y composición nuevas para Archivo. No se recolorearon sprites de Embalse.

`00_Atmosfera_REFERENCIA.png` es una ilustración raster generada con la herramienta integrada de imágenes, sin imágenes externas de entrada. Su prompt se conserva. Es una orientación de ambiente más detallada, **no** una escena integrada ni un sprite contractual. No se presenta como SVG vectorizado. Las guías SVG son composiciones editables con PNG embebidos.

Las comparaciones incluyen únicamente dos referencias heredadas: gato provisional de StageA y Bomba madre de H11, embebidas en documentación; sus archivos originales no se modifican ni se duplican en Resources. No hay música, fuentes de runtime ni recursos de bancos externos añadidos.

Los 48 sprites son assets terminados de este kit piloto para integración; no se declaran arte final comercial. Las láminas, anclajes y secuencias son referencias de producción. Los resultados de QA estática y del instalador se entregan con evidencia; la importación y la experiencia real necesitan validación del motor.

## Checklist en Unity

- Abrir Unity 6000.5.5f1, revisar consola e importadores y cargar los 36 IDs obligatorios más los 12 complementarios.
- Verificar escala, sorting y pivotes contra jugador/cámara existentes. Las ocho plantas deben ajustarse a geometría real; no generan colisiones.
- Comprobar anaquel y puerta abiertos/cerrados sin salto del bastidor; panel en aviso/actividad/recuperación sin confundir decoración con daño.
- Revisar lectura a 640×360, en gris y con efectos superpuestos. Mantener avisos y actores por encima de tejido, lámparas y mobiliario.
- Mostrar textos y progreso reales sobre el HUD; no dejar el marco vacío en producción ni usar placas decorativas como texto pequeño.
- Comprobar las tres poses del guardián y el doble contorno de Eco, con sincronización real y sin confundir exposición con victoria.
- Volver al refugio sin restauración, tras restauración y tras recargar; proyector encendido únicamente para hito confirmado.
- Ejecutar tests de integración y regresión existentes. No se ejecutaron Unity, EditMode, gameplay ni animaciones en esta entrega.
