# H14 · La trama se une

Los 36 sprites pactados y tres complementos usan materiales de Trama. La madera, las uniones de cobre y el papel de la mesa sostienen un refugio doméstico. El horno y la taza aportan calor local, la canaleta introduce ondas claras y el archivo responde con una lente abierta y un registro legible. Las macetas conservan el mismo tallo en los cinco estados de refugio. Corazón conserva un símbolo inerte.

## Alcance visual

El GDD v1.1 aporta la estructura de cuatro distritos y Corazón, los materiales, el protagonista y el lienzo lógico. La revisión de la Dirección Creativa, páginas 6–8, y del extracto de decisiones sobre el refugio que referencia TRAMAVIVA 2.0 aportó las cinco estaciones, el retorno y la combinación independiente de servicios. El documento maestro completo de TRAMAVIVA 2.0 no estuvo disponible para lectura directa. Se revisaron el taller modular de H09, el horno y taza de H10, el agua de H11, el detalle de refugio de H12 y el proyector de H13 en la copia base. Los nuevos originales son vectores propios editables con formas y patrones.

Las ocho guías de 640×360 muestran las seis composiciones pedidas y dos hojas comparativas. El texto vive solo en las guías. Los PNG en Resources reservan espacio para que el juego dibuje etiquetas, progreso, descripción y confirmaciones. Las composiciones son maquetas de arte a resolución lógica.

## Posición y dibujo en Unity

Usar el sprite por su clave del catálogo, sin extensión. Por ejemplo, `Resources.Load<Sprite>("NoSpark/H14Presentation/service_furnace_on")`. Los SVG de ArtSource tienen patrones internos y formas editables. Rasterizados en Inkscape a su tamaño lógico y ampliados cuatro veces con vecino próximo. Unity consume los PNG y sus importadores Single, Full Rect, Point, Clamp, 128 PPU, alpha y sin mipmaps ni física de respaldo. Las guías SVG llevan imágenes incrustadas como muestras. Para cambiar una pieza de runtime, editar su SVG en ArtSource y volver a exportar el PNG preservando su .meta.

| Familia | Lienzo PNG | Pivote y uso |
|---|---|---|
| Iconos y aparatos cuadrados | 384×384 | Centro, salvo horno y proyector en (0.5, 0.19) |
| Mesa | 592×360 | Base en (0.5, 0.2), compartida entre estados |
| Luz | 512×384 | Centro, alpha suave |
| Canaleta | 640×288 | Centro, compartido entre seca y con agua |
| Plano | 1600×960 | Centro, seis posiciones normalizadas en el catálogo |
| Trazos | 512×120 | Centro, eje horizontal. Orientar y dimensionar según los extremos reales |
| Tarjetas y vista previa | 928×320 | Centro. En tarjeta, campo de texto lógico x=79–219, y=12–64 |
| Bandeja de servicios | 896×296 | Centro. Anclajes de las tres ranuras en el catálogo |
| Composición de piso opcional | 2560×1440 | Centro, referencia artística ajustable al espacio |
| Foco | 384×384 | Centro, bordes de 36 px para imagen Sliced |

La anchura nominal en unidades es el ancho PNG dividido por 128. Para encajar la parte visible en un ancho de mundo W, usar escala uniforme W × 128 / ancho visible en píxeles. El catálogo registra bounds alpha para ese cálculo. En Canvas, partir de 640×360 y revisar el texto real a 12–16 px lógicos. Usar foco Sliced y conservar la forma de las esquinas. Para un estado pequeño, empezar por una placa de 28–36 px lógicos y conservar el contorno interno del símbolo.

El orden sugerido figura por ID. En mundo, colocar piso bajo mobiliario, luz suave bajo actores e indicaciones, aparato antes de detalle de retorno. Colocar foco y estados al frente de la UI. La luz es estable y su opacidad admite reducción. Las capas de símbolos de estado se leen por candado, flecha, reloj de arena y marca de confirmación. Los trazos se distinguen por discontinuidad, extremos huecos y doble línea con sello.

Las láminas proponen una planta compacta. Para integrar en el refugio físico de la base, usar los anclajes de interacción y colisiones reales, no las posiciones de la lámina. En `TramaRefuge` la mesa se coloca en `Points[3]`, el archivo en `Points[5]`, el horno en (7.4, 2.2) y la canaleta en (0, 3.53). El suelo de referencia es opcional. Ajustar los elementos de arte al ancho del área jugable. Conservar los actores, controles y puntos de interacción existentes.

## Contrato de estados con CELULAR

- La mesa activa indica consulta o preparación y puede verse desde el inicio. No se liga a la restauración. El rótulo de salida se dibuja en runtime.
- El mapa coloca símbolos y anillos sobre papel. Sus seis coordenadas UV son esquemáticas. Componer trazos por separado y únicamente a partir de conexiones definidas por el juego. Para Vivero regulador, usar `map_status_pending`. Para Corazón en H14, usar la placa inerte y el estado bloqueado.
- Cada tarjeta de destino acepta una placa de estado aparte. En una expedición con punto guardado, usar `ui_resume_checkpoint` junto a datos reales. Usar `ui_confirm_replace` en la confirmación existente, con opciones y advertencia dinámicas. El marco de vista previa representa planificación.
- Los tres pares de servicios comparten chasis, lienzo y pivote. Horno encendido y taza requieren `foundryRestored`, canaleta con corriente y cuenco requieren `reservoirRestored`, proyector activo y registro requieren `archiveRestored`. Resolver desde el perfil persistente también al volver y al recargar. La cesión temporal y el tiempo transcurrido no activan capas.
- `return_services_current` es una bandeja de tres ranuras vacías. Poner símbolos y marcas sobre Fundición, Embalse y Archivo únicamente si cada confirmación es verdadera. Las ocho combinaciones de esas tres confirmaciones pueden construirse con las mismas capas. Vivero y Corazón quedan fuera de la bandeja.

El inventario CSV y el catálogo JSON sirven de tabla completa de ID a ruta. Los extras son el símbolo de Refugio, la placa pendiente y el piso de referencia. Los 36 nombres restantes son contractuales.

## Instalación

Extraer el ZIP exterior fuera del proyecto y cerrar Unity. Ejecutar desde esa carpeta.

```bash
python Instalar_H14.py --project "/ruta/proyecto" --package H14Presentation_incremental.zip --manifest Manifest_H14.json --verify-only
```

Si devuelve `VERIFIED_READ_ONLY`, repetir con `--install` en lugar de `--verify-only`. Requiere Python 3.10 o posterior. Con Git comprueba HEAD exacto. En copia sin Git comprueba la huella de los 1745 archivos heredados y admite equivalencia CRLF/LF en texto UTF-8. Instalar primero LAPTOP en una copia sin Git si CELULAR va a modificar archivos heredados.

El verificador comprueba rutas, contenido y conflictos de GUID. La instalación crea un respaldo fuera del proyecto antes de añadir archivos. Si el módulo estaba ausente, el respaldo registra lo añadido. Si ya existían archivos idénticos o propios del usuario, se respaldan y conservan. Un conflicto por diferencia de contenido detiene la instalación. El instalador no ofrece sobrescritura forzada.

Para retirada, ejecutar el instalador con `--project "/ruta/proyecto" --restore-backup "/ruta/Backups_H14/H14_antes_ID.zip" --verify-only`. Si la comprobación pasa, usar `--install` para retirar únicamente los archivos registrados y conservar otra copia. Si se editaron después de instalar, la retirada se detiene.

En Unity, comprobar importación, el resultado de Resources.Load, foco a 640×360 y con escalado de UI, y superposición sobre el refugio real. Probar llegada y recarga con cada servicio por separado y los tres juntos. Comprobar que una cesión temporal deja intactos los servicios de hogar. Quedan pendientes estas pruebas de motor.
