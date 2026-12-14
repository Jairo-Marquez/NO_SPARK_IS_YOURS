# Fuentes R-08

- `RenacerR08Art.cs` contiene capas, geometría, dibujo y paletas originales. La exportación genera 18 PNG en `Assets/NoSpark/Renacimiento/Resources/NoSpark/Renacimiento/RenacerR08`.
- `Audio.py` contiene las composiciones, síntesis y envolventes originales. Genera nueve masters WAV mono PCM de 16 bits a 32 kHz en `RenacerR08/audio`.
- Miga reutiliza `TramaC03/miga.png` con celdas de 64 × 64, 48 píxeles por unidad y pivote (.5, .22). La huida usa idle, cuatro cuadros de carrera y abatimiento. Conserva el atlas original. El halo reutiliza `Art/Menu/spark_glow`. La narrativa usa la fuente del menú `MenuAtardecer/DejaVuSerif`.
- Los archivos PNG se importan como texturas sin mipmaps ni compresión, con filtro bilineal y alfa. Los WAV usan la plantilla del ambiente Patio de Renacer. Los .meta son parte de la entrega.
- Fuentes propias de la operación, con generación determinista y sin dependencias nuevas. El diseño definitivo de la criatura sigue pendiente.

Para exportar en Windows PowerShell, cargar `RenacerR08Art.cs` con `Add-Type -ReferencedAssemblies System.Drawing -Path .\RenacerR08Art.cs` y llamar a `[RenacerR08Art]::Generate($destino)`. Ejecutar `python .\Audio.py $destinoAudio` para los WAV. Exportar a una carpeta de trabajo al auditar los archivos ya importados.

