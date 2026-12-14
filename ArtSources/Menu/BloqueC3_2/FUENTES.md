# Trama al atardecer · fuentes de C3.2

El original raster de la ciudad se produjo mediante el ImageGen integrado, con
la lámina adjunta como referencia estética. La imagen se generó como fondo
nuevo sin interfaz, tipografía, rueda ni NPC. El adaptador de arte trabaja
sobre ese PNG y los recursos anteriores se conservan en sus rutas.

- `Trama_Original.png` conserva los bytes exportados por ImageGen.
- `CapasTrama.cs` guarda el muestreo del fondo, las máscaras de profundidad,
  el tratamiento de color de la rueda de C3.1 y el atlas de marcos, molduras e icono.
- `Ambiente.py` genera las máscaras de agua, los cuatro estados de las caídas,
  las tres texturas de humo, los brillos, las luciérnagas, el pétalo y el halo.
- `SelloAtardecer.xaml` guarda la geometría editable del logotipo, derivada de
  los contornos de C2. El cromatismo, el indicador y el remate pertenecen a C3.2.
- `Composicion.json`, bajo Resources/MenuAtardecer, fija la alineación en
  píxeles lógicos de 1920 × 1080.
- DejaVu Serif se redistribuye desde la instalación local con su licencia.

Los planos de arquitectura se recompusieron desde la pintura original con
bordes suavizados para un desplazamiento sutil. El maestro generado es un PNG
plano. La edición de los planos se realiza mediante las recetas y máscaras
documentadas. El agua, rueda, luces, humo y partículas son recursos separados
de la interfaz y del mundo jugable.

## Prompt de la pintura

Create an original production environment painting for the video game NO SPARK IS YOURS, using the attached picture only as a composition, atmosphere and palette reference. Use ONLY the environment idea of the top-left panel. Produce one full-bleed 16:9 landscape painting (target 1920x1080), NO lettering of any kind, NO menus, NO screenshot framing, NO logo, NO buttons, no character, no UI. Highly detailed painterly pixel-art/gothic industrial artisanal fantasy. A narrow canal descends from an arch in the middle distance toward the viewer and covers the bottom center and lower right, deep plum water with horizontal reflections in amber and pink. In far center roughly x=61%, the warm low evening sun under tall worn brick aqueduct, pink and lavender clouds, layered chimneys silhouetted. Tall dark near stone and blackened timber buildings on left form a large, dark silhouette, holding enough low-detail shadow for the title and navigation from x=3% to 34%, y=5% to 83%. A little amber window light further down the left canal. On the near RIGHT a tall beautifully detailed stone and wood workshop has a warm lantern, a glowing amber window in the upper right and a big open dark circular stone waterwheel housing underneath. IMPORTANT: leave its inside completely EMPTY and dark (no wheel, no spokes), because a separate moving wheel will be installed. Put its mounting center near x=83%, y=56%, diameter about 23% of entire picture height, nestled in the wall at the end of the embankment with space to overlay waterfalls to the canal below. No falling water yet, depict the horizontal canal and reflections. Dark moss, scattered vegetation on banks, foreground plants and simple rail at lower left only, leave water mostly exposed. Melancholic theatrical lighting. Violets, rich deep plum and dark aubergine with rose sky, warm ancient copper and amber. Avoid dominant blue and purple neon. Believable depth, crisp attractive pixel art clusters with handcrafted detail, commercial game background with immaculate composition. Do not copy or paste any raster region of reference.
