# H18 · Vivero y Corazón · Biblia de presentación

Fuente: extracto aprobado §§2,9,12–16, contrato y base congelada. No se modifican GDD ni recursos heredados. Inventario_H08_H17.json enumera rutas, tamaños y SHA-256 inspeccionados. Se mantiene protagonista felino oscuro y bastidor cobrizo; usar la representación existente del jugador, no crear otro. Carbón #211b23, cobre #ab7859, papel #f0d8b2, verdes #667c50/#9daa67; Corazón combina verde, cerámica cálida, azul hidráulico y violeta documental. Cian intenso reservado a energía activa.

## Uso real

48 IDs exactos contractuales más recursos funcionales complementarios; Catalogo_Visual_H18.json documenta dimensiones exportadas y lógicas. PNG RGBA Sprite Single Full Rect, Point Clamp, sRGB, sin mipmaps, sin compresión ni física de respaldo, pivote central, 128 PPU. Escalar el renderer para que el ancho lógico catalogado sea el ancho en píxeles de cámara 640×360. No asumir que 96 px de textura equivalen a 96 px de pantalla: enemigos se dibujan a 32 px lógicos, textura de 96×96. Al usar SpriteRenderer, tamaño deseado de mundo / sprite.bounds.size.x da escala uniforme. UI respeta aspecto; usar nearest y múltiplos enteros. No estirar tarjetas ni avisos.

Cada SVG se construye sobre grilla lógica y se rasteriza a esa grilla antes de ampliar nearest. Son fuentes editables sin fuentes tipográficas ni imágenes vinculadas. Arte original de prototipo para integración, sujeto a revisión estética; no se declara arte final de producción ni probado dentro de Unity. Las láminas son maquetas, nunca capturas del juego.

## Materiales y colisión

vivero_floor_tiles y heart_chamber_floor son módulos repetibles con bordes de junta coincidentes. Las jardineras y coberturas son objetos separados con transparencia. Decoración no crea colisión. Gate abierto/cerrado, servicio y depósito mantienen lienzo y pivote. Respetar el radio y colliders existentes. Para escala inicial, cobertura a 64×32 lógicos, soporte 32×32, semilla 24×24, Jardinero 64×64 y enemigo 32×32; comprobar contra soporte y jugador en cámara real. Arena y cuatro heart_room_reference son referencias artísticas, no escenas transitables ni planos autorizados.

Suelo seguro sin retículas de peligro. Avisos amarillo papel con geometría abierta: cuña de corte, corredor con chevrones, diamante de semilla y sectores radiales. No cubrir el interior seguro con relleno opaco. Dibujar suelo → decoración → avisos → actores → HUD; la autoridad física y temporal sigue gameplay. Un aviso no define alcance ni daño. Limitar a los volúmenes autorizados del GDD; no superponer todos los iconos de la lámina en una arena real.

## Actores y estados

Podador = pinzas diagonales, Sembrador = contenedor doble, Corredor = punta y patas extendidas, Nido = raíz cuadrada con cuatro brotes representables. No se inventan estadísticas. Podador anticipa 0,6 s; Corredor 0,8 s con dirección fijada. Nido muestra hasta cuatro brotes por control gameplay. Jardinero tiene reposo, ataque y exposición, sin nueva fase obligatoria. Avisos reducidos son geometría estática idéntica, compatibles con silencio y reducción de destellos. No usar strobes. Postura/exposición solo cuando el sistema real lo indique.

Las seis reaction_* son las seis reacciones terminales nombradas en §9 del extracto. No equivalen a seis EffectKind nuevos: la base Core declara cinco valores incluyendo Neutro. No se añade un sexto efecto por iniciativa propia. Sus formas son velo rectangular, combustión en flecha, puente con pilares, fractura en zigzag, relevo en dos cajas y cristal romboidal.

## Progreso y estados

El perfil validado es la única fuente. Jardín restaurado y vivero_return_success requieren nueva restauración persistida de Vivero desde CELULAR. Abrir depósito no basta por sí solo. Retorno incompleto conserva vivero_return_pending. Revisita usa ui_revisit_marker y texto dinámico, sin nueva ceremonia de primera restauración. mission_progress_four_services es fondo con cuatro slots vacíos, no cuatro servicios ya concedidos. Usar marcadores H16 y etiquetas de estado conforme al perfil. heart_ready_card solo si cuatro servicios están confirmados; el asset no desbloquea la operación.

Cercanía se representa con proximidad diamante-centro, Satélites con tres puntos y núcleo, Impulso con flecha ancha. No representan Semilla o Retorno ni cambian condiciones de oferta. Cruce y Borde son intersección frente a recorrido perimetral. UI de taller, rutas, foco y error entrega soportes; CELULAR dibuja controles, saldo y textos. No contiene texto narrativo rasterizado.

## Corazón y finales: BLOQUEO_GDD

B-GDD-01: parejas exactas, orden y fases de Quietud pendientes. B-GDD-02: planos y colisiones de cuatro salas pendientes. Se entregan cuatro composiciones distintas como PROPUESTA: corredor de jardineras, puente hidráulico transversal, cruce documental longitudinal y cámara de cuatro materiales. No se instalan como escenas ni se presentan como mapas aprobados. heart_pair_warning_one/two son avisos abstractos; no asignan parejas definitivas. Silueta de Quietud es propuesta visual sin biografía ni origen nuevo.

Los dos epílogos son artes de dirección: circulación abierta por conductos frente a energía contenida en bastidor. Ambas dependen de victoria real y elección confirmada. No fijan texto final, desbloqueos nuevos ni bonus de poder. No se emiten señales al mostrar arte. La transición visual es discreta, no prolonga por sí misma el límite de 1,2 s del GDD.

## Lectura y UI

Texto dinámico sobre carbón sólido, papel #f0d8b2. Dejar 8 px de margen y 6 px entre icono de 32 px y texto; fila mínima 40 px que crece si hay multilinea. UI_100/125/150 compara tamaño tipográfico dentro de lienzo 640×360. Las referencias 01–12 se exportan además 1280×720 y 1920×1080 por nearest; cuatro tienen versión gris. Las láminas muestran casos de silencio/sin destellos y antes/después. Inventario_1..3 muestra originales por ID. Los textos de maquetas son propuestas de UI y están fuera de Resources.

El foco debe ser contorno persistente más etiqueta. Error conserva mensaje y acción, nunca exclusivamente sonido/color. Si faltan sprites, mantener textos y figuras de fallback heredadas. Ningún recurso de presentación consulta o modifica save. Escalas, textos largos y contraste real siguen pendientes de revisar en Unity.

## Procedencia

Trazados SVG originales construidos para H18 por código de composición y exportados con Inkscape; Pillow para raster nearest y guías. DejaVu Sans solo en guías raster, licencia DejaVu/Bitstream Vera; no se distribuyen fuentes. No stock ni plugins gráficos externos. Ningún arte H08–H17 se ha sustituido. No se declara aprobado el contenido por generar archivos.
