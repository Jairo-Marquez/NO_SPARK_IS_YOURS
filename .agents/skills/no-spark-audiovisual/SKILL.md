---
name: no-spark-audiovisual
description: Preparar o revisar audio, música, ambientes, señales, iluminación, interfaz y evidencia audiovisual de Renacimiento. No usar para diseñar sprites fuente, alterar gameplay o aprobar una mezcla por métricas.
---

# Producción y revisión audiovisual

Consultar [contratos reales](../../../Documentation/Development/ARQUITECTURA_Y_CONTRATOS.md) y [autoridad de diseño](../../../Documentation/Design/README.md). Seleccionar solo la disciplina:
- Sonido, loops, música, exportación y medidas: [audio](references/audio.md).
- Latido, amenazas, interfaz, luz y captura: [señales y evidencia](references/senales-y-evidencia.md).

R04Presentation/Audio proyectan estado y Facts; GUI y atlas por código existen. Animator, AudioMixer, uGUI, Timeline y middleware no se presumen usados por estar disponibles como capacidades. No duplicar tiempo, daño, progreso o latido para sincronizar efectos. Iluminación/restauración se deriva de estado confirmado.

Definir señal/evento, prioridad, condiciones de pausa/cancelación, fuente y salida autorizada. Conservar masters y procedencia. Una petición de revisión no autoriza modificar mezcla, recursos o gameplay; preparar propuesta y evidencia externa cuando ese sea el alcance.

Python PCM y FFmpeg de BlueStacks están verificados con alcance limitado en F02; no suponer decodificadores generales. REAPER/Audacity son candidatos no instalados acreditados; no depender de ellos. [Flujo y medición F02](D:/Unity/OperacionForja/F02/FLUJO_AUDIO.md).

Aceptación técnica: formato y duración correctos, picos/RMS/clipping documentados, continuidad con límites explícitos, eventos sin autoridad paralela y capturas con procedencia. Aceptación auditiva/visual y accesibilidad siguen humanas; amplitud, LUFS o una imagen no las sustituyen. Para comandos Unity autorizados, cargar unity-cli solo entonces.
