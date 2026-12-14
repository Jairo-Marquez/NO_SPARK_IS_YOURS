# Ajuste final de Trama sobre C3.2 R4

El fondo de partida es el `TramaAtardecer.png` de R4. `CieloMaestro.png` es una edición de ImageGen del recorte de chimeneas de 615 × 384 px que comienza en (670, 0) del fondo. Se conservan la composición y las siluetas originales. Solo se integra el cielo nuevo dentro de las máscaras de los tres penachos.

`SelloMaestro.png` es un original de ImageGen sobre alfa. Se usó la lámina aprobada de menú al atardecer como referencia de lenguaje visual. La salida de 880 × 439 px conserva el encuadre del sello, con letras de marfil, bisel de cobre, engranaje, amatista, órbita violeta y pendón.

- `TallerTrama.cs` integra las máscaras de cielo y regenera dos planos de profundidad. También exporta la cara y el canto del rotor, el eje con cojinete fijo, la máscara de entrada de piedra y los cuatro estados del reflejo generados a partir del agua pintada.
- `LatonTrama.cs` parte de `Marcos.png` de R4 y dibuja los refuerzos, las molduras de esquina y los pictogramas del atlas.
- `Fluidos.py` genera humo, saltos de agua, espuma y partículas en el atlas. Deriva del generador de ambiente de R4. El movimiento, la trayectoria y la oclusión final se componen en Unity.
- `ComposicionAcabado.json` define la colocación en el lienzo de 1920 × 1080. Convive con la composición R4.

Las dos clases se pueden ejecutar con PowerShell de Windows y System.Drawing. `TallerTrama.Exportar` recibe la carpeta de texturas del menú, esta carpeta de fuentes y la carpeta de exportación. `LatonTrama.Exportar` recibe la ruta del atlas R4 y el destino de `LatonAcabado.png`. Para el atlas de ambiente, ejecutar `python -B Fluidos.py <directorio-de-exportacion>`. Las salidas se importan sin mipmaps y se filtran linealmente.

El PNG de cielo y el sello de ImageGen son maestros raster. Las máscaras de composición, la geometría de anclaje, los estados atmosféricos y el tratamiento de marcos se editan en las recetas adjuntas.
