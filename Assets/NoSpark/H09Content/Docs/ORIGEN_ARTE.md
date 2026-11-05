# Origen y edición del arte H09

Archivo principal: `Assets/NoSpark/H09Content/Resources/NoSpark/H09Foundry/kiln.png`.

Imagen original creada con el generador de imágenes integrado, con transparencia solicitada. Se conserva el PNG producido sin edición, recorte, recoloración ni eliminación posterior de fondo. Dimensiones verificadas: 1254 × 1254; RGBA y alfa de 0 a 255. SHA-256: `59b262bf4be4a43f3cc930374c06356e0ff2bdcb21646971de70cd051aade328`.

Prompt utilizado:

```text
Use case: stylized-concept. Asset type: actual transparent PNG sprite for a top-down 2D Unity game, NOT a concept sheet. Create ONE isolated original cold ceramic kiln machine, no environment, on true transparent background. Orthographic three-quarter top-down view, front faces toward bottom of image, no vanishing point. A squat monumental industrial kiln made of matte ochre terracotta refractory bricks, worn charcoal steel bands and aged copper vent pipes. Main silhouette is an arch-shaped bread oven crossed with an industrial foundry furnace, two short pipe flues in back, broad black arched fire mouth in its lower front, no fire and no glowing areas: this is the dormant/restoration-pending variant. Small soot stains above the opening, thin copper repair staples, a pair of ceramic insulator brackets on the sides. Evoke a service used to repair everyday ceramics, not weapons. Painterly pixel-art hybrid, crisp deliberately stepped edges, restrained texture, readable from a distant top-down game camera, soft diffuse upper-left light, simple broad value groups. Palette: clay brown, desaturated copper orange, charcoal and warm gray; no green, no cyan, no gold decorations. Composition: entire kiln centered occupying 85% of the square canvas, generous transparent gutters, no floor, no drop shadow outside the silhouette, no text, no labels, no people, no logos, no interface. The sprite will be rendered about 3.8 world units wide as a focal prop amid smaller modular pixel-art objects.
```

El ajuste final del plano usa 4,1 unidades para ese sprite; es una escala de presentación explícita, no una modificación del PNG. Las capas cálidas son recursos independientes colocados por el builder exclusivamente cuando recibe el hito restaurado.

Los otros 31 PNG son dibujos geométricos/texturas originales de esta entrega. `ArtSource/` conserva 27 SVG de los módulos; dos pavimentos con agregado y dos gradientes alfa se generaron de forma procedural. Los SVG se rasterizaron con Inkscape. No se necesita Inkscape, Pillow ni un paquete SVG para ejecutar el módulo: Unity consume los PNG ya incluidos.

Las vistas estáticas colocan los recursos originales según el plano JSON y sus dimensiones. El plano técnico usa rectángulos de colisión, polilíneas e IDs exactos. Ninguno de esos documentos es una captura de Unity ni una medición de gameplay.
