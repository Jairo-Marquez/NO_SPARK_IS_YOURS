# Audio, fuentes y análisis

Separar fuentes editables/sesión, stems y master de exportación. Fijar frecuencia, canales, profundidad, nombres/IDs, inicio/fin de loop y política de colas; conservar originales y evitar normalización oculta entre comparaciones. Registrar autor, herramienta/versión, licencia de cada grabación/sample y permiso de uso. Licencia de DAW no licencia librerías ajenas.

Efectos: editar ataque/cola sin cambiar ventana de daño. Ambientes: evaluar unión por canal, DC y cambio de pendiente; un salto menor no garantiza ausencia de clic audible. Música/capas: tempo y puntos de transición explícitos; no derivar progreso persistente de un marcador sonoro. Entregar WAV PCM como intercambio cuando baste; fuente maestra puede requerir más profundidad que PCM16 de evidencia.

R04Audio usa AudioSource para ambientes/música/trabajo y seis voces circulares, pausa y Dispose; R04AudioCapture captura PCM16 y calcula pico/RMS/saturación. Este componente no mide LUFS ni dBTP. FFmpeg localizado en C:/Program Files/BlueStacks_nxt/ffmpeg.exe admite PCM16 y filtros ebur128 en el ensayo F02; su compilación limita decodificadores y no incluye ffprobe. Revalidar opciones con consulta de ayuda antes de nuevos formatos.

Métricas: pico de muestra lineal y dBFS, RMS por canal, DC, cuenta saturada, duración y salto máximo/unión. Para LUFS-I/dBTP usar medidor real, guardar versión/filtro/log y rango analizado; no inventar conversión RMS→LUFS. No certificar continuidad de reproducción/carga con un WAV sintético periódico.

Comparar a duración, ganancia y contexto iguales. Probar pausa, reanudación, cancelación, límite de voces y transición solo con orden de interacción. R04/H29.1 conservan mezcla y alternativas sin ratificación. REAPER se evalúa por sesiones/stems/automatización; Audacity por cortes/limpieza/exportación; elegir una necesidad, no instalar ambos rutinariamente.
