# H18 · Audio original y consumidor opcional

24 WAV nuevos, cuatro loops de 16–24 segundos y veinte señales. Tabla contractual exacta y catálogo con medidas, prioridad, cooldown y condición. La receta entrega ambiente orgánico de Vivero, resonancia de cuatro materiales del Corazón y dos capas rítmicas mecánicas para combate. Señales de corte (dos contactos rápidos), semillas (dos resonancias separadas) y carga (tres pasos crecientes) separan patrones por ritmo/timbre, sujeto a escucha real. Los finales tienen frases sonoras diferentes sin voz, música prestada ni final canónico escrito. Procedencia original reproducible: AudioSource/sintetizar_h18.py con PCG64, osciladores, ruido filtrado y envolventes; dsp_original.py reutiliza nuestra implementación original H17 sin copiar sus WAV. Ejecutar --out a temporal con Python3/numpy. No dependencias Python en runtime.

Los 25 sonidos H17 permanecen en sus rutas heredadas; catálogo los referencia in situ. No se vuelven a empaquetar. H18AudioPresenter solo reconoce los 24 IDs nuevos y no consume los de H17. Por defecto no existe en ninguna escena: requiere incorporación explícita por integrador tras aprobar ambos ZIP. No instalar otro AudioListener, controlador de operación o escritor de guardado.

## Consumidor implementado, integración NOT_RUN

Runtime/NoSpark.H18Audio.asmdef depende únicamente de Unity y NoSpark.H18Signals del starter de CELULAR. No incluir otra copia de Signals en este retorno. OnEnable/OnDisable se suscriben/desuscriben OnCue. Singleton activo evita dos presentadores simultáneos. Carga de clip ausente se convierte en silencio; catálogo de mezcla también es opcional. Ningún acceso a Operation, World o perfil. Ninguna emisión de señales ni modificación de campaña. Los cues desconocidos se ignoran.

Se implementan dos fuentes con crossfade de base (2 s sugeridos), una capa de combate, cuatro voces con enfriamiento por ID y prioridad: aviso 3 → activación/impacto 2 → feedback 1. Una voz de prioridad superior no se roba por otra inferior. Avisos atenúan ambientes a 35 %. No hay encolado infinito. master/ambience/signals y SetMuted permiten silencio total; no persisten preferencias nuevas. Integrador debe enlazar las preferencias existentes, no crear otro guardado. StopCombatLayer al terminar combate y StopAmbience al salir del contexto son métodos de presentación locales; no se inventan señales de progreso para detener audio.

Si CELULAR no emite amb_* o combat_* aún, esos loops permanecen disponibles y silenciosos hasta integración. Emitir una vez al cambiar contexto, nunca Update/OnGUI. Cargar perfil no debe emitir ceremonias de restauración antiguas. Corazón/finales siguen bloqueados por GDD hasta aprobación de gameplay.

## Contrato de eventos

vivero_restored, heart_ready, quietud_defeated y final_choice_select solo tras evento real verificado y persistencia cuando corresponda. Derivar estados mediante sistemas de CELULAR, no inspeccionar etiquetas. Reutilizar audio H17 para foco, confirmar, error y guardado. No superponer ui_save_success y vivero_restored por cada callback de escritura. Al recibir varias señales semánticas por la misma transición, la integración escoge una ceremonia. El consumidor limita voces pero no decide si un hito ocurrió.

Mute debe preservar HUD/avisos. Reducir estímulos puede omitir capas y bajar ambientes, conservando indicadores visuales. Arranque recomendado master .7, ambience .5, signals .65 y ganancias por cue .4 loops/.65 señales; afinar tras escucha. No clipping en archivos no garantiza headroom de toda la mezcla con combate H17. Escuchar con altavoces y auriculares, probar tres repeticiones de loops, mute/unmute, cambio de escena, duplicación de componentes, clip/catálogo ausente y spam de avisos. No hay música comercial ni samples ni licencia de terceros de audio.

AudioImporter PCM, mono, preserve sample rate 44100, sin normalización, precarga y sin compresión. loop se controla en AudioSource, no por un flag ficticio del importador. Sonidos y bibliotecas son opcionales; sin ellos se mantiene progreso y guardado.
