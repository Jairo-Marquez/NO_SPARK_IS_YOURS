# H17 Fase B · QA de audio

**TESTED estático / escucha NOT_RUN / Unity NOT_RUN.** No se abrió editor, no se ejecutó PlayMode, EditMode ni build. No se escucharon los WAV ni los empalmes por falta de un entorno de escucha evaluable. No se declara calidad perceptual aprobada ni ausencia audible de chasquidos. La validación numérica es preparación para esa prueba.

Los 25 WAV se decodificaron mediante wave como PCM signed 16-bit, 44100 Hz, mono. Ninguno es silencio digital completo ni supera 6 MiB. Pico objetivo menor que -1 dBFS y DC absoluto menor que 0,0001. Los ocho loops se concatenaron en memoria tres veces: se midieron ambos empalmes y se comparó su salto con el percentil 99,9 de derivadas internas. El salto de unión queda por debajo de 1,5 veces ese percentil más un paso PCM. Esto detecta discontinuidad anómala pero no sustituye escucha de click, continuidad de textura o repetición perceptible.

| ID | Segundos | Pico dBFS | RMS dBFS | DC | Salto de unión | QA |
|---|---|---|---|---|---|---|
| amb_menu | 20.00 | -13.89 | -28.00 | -0.00000001 | 0.000366 | PCM TESTED; loop triple TESTED; escucha/Unity NOT_RUN |
| amb_refuge | 24.00 | -12.84 | -28.00 | 0.00000000 | 0.000549 | PCM TESTED; loop triple TESTED; escucha/Unity NOT_RUN |
| amb_foundry | 20.00 | -13.15 | -28.00 | 0.00000000 | 0.002167 | PCM TESTED; loop triple TESTED; escucha/Unity NOT_RUN |
| amb_reservoir | 24.00 | -11.81 | -28.00 | -0.00000000 | 0.004761 | PCM TESTED; loop triple TESTED; escucha/Unity NOT_RUN |
| amb_archive | 24.00 | -13.64 | -28.00 | 0.00000000 | 0.000244 | PCM TESTED; loop triple TESTED; escucha/Unity NOT_RUN |
| layer_refuge_foundry | 16.00 | -15.65 | -31.00 | -0.00000000 | 0.000427 | PCM TESTED; loop triple TESTED; escucha/Unity NOT_RUN |
| layer_refuge_reservoir | 20.00 | -15.61 | -31.00 | -0.00000001 | 0.000183 | PCM TESTED; loop triple TESTED; escucha/Unity NOT_RUN |
| layer_refuge_archive | 16.00 | -15.75 | -31.00 | -0.00000001 | 0.004059 | PCM TESTED; loop triple TESTED; escucha/Unity NOT_RUN |
| ui_focus | 0.18 | -9.62 | -25.00 | -0.00000005 | 0.000000 | PCM TESTED; límites TESTED; escucha/Unity NOT_RUN |
| ui_confirm | 0.48 | -8.91 | -22.00 | 0.00000003 | 0.000000 | PCM TESTED; límites TESTED; escucha/Unity NOT_RUN |
| ui_back | 0.42 | -9.09 | -22.00 | 0.00000001 | 0.000000 | PCM TESTED; límites TESTED; escucha/Unity NOT_RUN |
| ui_disabled | 0.38 | -10.07 | -22.00 | 0.00000011 | 0.000000 | PCM TESTED; límites TESTED; escucha/Unity NOT_RUN |
| ui_warning | 0.90 | -8.71 | -22.00 | -0.00000005 | 0.000000 | PCM TESTED; límites TESTED; escucha/Unity NOT_RUN |
| ui_error | 0.75 | -7.85 | -22.00 | 0.00000003 | 0.000000 | PCM TESTED; límites TESTED; escucha/Unity NOT_RUN |
| ui_save_success | 0.90 | -7.26 | -22.00 | 0.00000003 | 0.000000 | PCM TESTED; límites TESTED; escucha/Unity NOT_RUN |
| ui_save_failure | 1.10 | -6.90 | -22.00 | -0.00000004 | 0.000000 | PCM TESTED; límites TESTED; escucha/Unity NOT_RUN |
| ui_load_success | 0.95 | -7.30 | -22.00 | 0.00000004 | 0.000000 | PCM TESTED; límites TESTED; escucha/Unity NOT_RUN |
| mission_launch | 1.65 | -8.38 | -22.00 | -0.00000002 | 0.000000 | PCM TESTED; límites TESTED; escucha/Unity NOT_RUN |
| mission_cancel | 1.10 | -8.22 | -22.00 | -0.00000001 | 0.000000 | PCM TESTED; límites TESTED; escucha/Unity NOT_RUN |
| checkpoint_reached | 1.20 | -7.78 | -22.00 | 0.00000001 | 0.000000 | PCM TESTED; límites TESTED; escucha/Unity NOT_RUN |
| return_safe | 1.45 | -8.49 | -22.00 | 0.00000001 | 0.000000 | PCM TESTED; límites TESTED; escucha/Unity NOT_RUN |
| return_restored | 2.25 | -6.88 | -22.00 | 0.00000003 | 0.000000 | PCM TESTED; límites TESTED; escucha/Unity NOT_RUN |
| return_no_restore | 1.25 | -9.08 | -22.00 | 0.00000003 | 0.000000 | PCM TESTED; límites TESTED; escucha/Unity NOT_RUN |
| journal_new | 0.90 | -6.60 | -22.00 | 0.00000002 | 0.000000 | PCM TESTED; límites TESTED; escucha/Unity NOT_RUN |
| alpha_limit | 1.90 | -8.25 | -22.00 | 0.00000002 | 0.000000 | PCM TESTED; límites TESTED; escucha/Unity NOT_RUN |

## Procedencia y límites

Todos los clips tienen la misma procedencia verificable: síntesis desde ruido PCG64 filtrado por FFT, senos y envolventes originales, con semillas/patrones por ID en la receta entregada y catálogo. No se reutilizó ningún archivo de audio de terceros. Los 25 hashes son diferentes. Se comprobaron condiciones y duraciones; diferencias de timbre/ritmo se diseñaron en receta. La distinción al escuchar sin mirar sigue NOT_RUN.

No hay pruebas de loudness perceptual, LUFS, compatibilidad de hardware, headroom final con combate, DSP de Unity ni carga de Resources. En integración probar señales individualmente y con navegación rápida; repetir cada loop tres veces en altavoces y auriculares; revisar crossfades, suma de las tres capas, mute, reducción de estímulos y ausencia de doble feedback. No tocar el formato de guardado.

La Fase A se compara contra todos los bytes recibidos del nuevo ZIP, incluyendo PNG, SVG, catálogos, mockups, documentos y metas. Solo el reporte raíz cambia de forma autorizada. Los 2.112 originales son verificados por el script original. Metadatos nuevos AudioImporter para WAV, DefaultImporter para receta, TextScriptImporter para documentación, GUID estables UUID5 sin colisión global. No existe flag loop en AudioImporter; se documenta en catálogo/userData para la integración futura.
