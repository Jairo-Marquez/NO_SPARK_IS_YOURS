# Preparar un encargo para Codex

Redacta un texto que Codex pueda entender sin el historial de ChatGPT. Abre con el problema, el resultado esperado y el estado de autorización. Cita la orden humana aplicable. Si solo existe una recomendación, marca el borrador pendiente de decisión. Un encargo parcialmente autorizado debe identificar el trabajo que sí cabe y la decisión que queda pendiente.

1. Fija el proyecto oficial, candidata de partida, fuentes mínimas y Skill principal. Indica qué debe inspeccionar antes de editar y qué comportamiento funcional espera conservar Dirección.
2. Acota cambios y exclusiones según la orden. Identifica contratos, contenido o datos protegidos. Para QA especifica copia sintética independiente, procedencia y límites. Evita instrucciones de acceso a partidas humanas para reproducir un síntoma.
3. Define criterios observables y la evidencia que ya sirve. Selecciona únicamente comprobaciones autorizadas y afectadas. Para una consulta documental, bastan las verificaciones documentales pertinentes.
4. Pide que Codex indique archivos realmente afectados, método, resultados, cobertura previa, límites e interpretación independiente. Ante evidencia nueva que exigiría ampliar el alcance, debe exponerla y continuar solo con el trabajo ya cubierto.
5. Termina en el entregable pedido. Identifica si el siguiente acto necesita decisión humana y evita encadenar fases por defecto.

Usa la [plantilla de encargo](../templates/codex-task.md) y elige la disciplina en [colaboración](../references/chatgpt-codex-collaboration.md). El texto preparado se entrega a Dirección.
