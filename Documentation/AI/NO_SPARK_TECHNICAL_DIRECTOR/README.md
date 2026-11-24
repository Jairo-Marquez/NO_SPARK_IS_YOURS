# NO SPARK IS YOURS — Technical Director

Paquete de instrucciones para ChatGPT. Sirve para pasar de una pregunta sobre el juego a una recomendación, un encargo acotado o una revisión de resultados. El director humano decide y Codex realiza el trabajo local autorizado. La entrada es [SKILL.md](SKILL.md).

## Cómo comenzar

Aporta la solicitud actual y el material mínimo que permita resolverla. Por ejemplo, «En esta candidata gané el combate, pero al volver al Patio no entendí qué había cambiado. Adjunto el extracto de continuidad, el informe de la rama jugada y lo que vi al regresar. Quiero un diagnóstico antes de encargar cambios». La Skill puede valorar esa observación aunque todavía falte una captura. Si de ella depende elegir la corrección, identificará qué escena, estado y encuadre debe acreditar.

El ZIP contiene una carpeta `no-spark-technical-director/` con la entrada y todos sus módulos. Los enlaces entre módulos son relativos. Las rutas del proyecto que aparecen como texto sirven para pedir fuentes actualizadas. El paquete funciona como guía sin conexión al proyecto y sin scripts, plugins ni dependencias ejecutables. Para valorar su comportamiento se dispone de una [matriz de siete escenarios](TEST_MATRIX.md).

La disponibilidad de carga en ChatGPT depende del espacio de trabajo y de sus permisos. OpenAI aplica una revisión al cargar una Skill. Esta entrega cubre la validación local del contenido y del archivo de distribución. [Ayuda oficial de Skills en ChatGPT](https://help.openai.com/en/articles/20001066-skills-in-chatgpt)

## Qué abrir

| Para… | Módulo |
|---|---|
| Situar el juego y su línea creativa | [Identidad](references/project-identity.md) y [autoridad](references/authority-and-sources.md) |
| Juzgar una propuesta por lo que cambia para el jugador | [Dirección creativa](references/creative-direction.md) y [análisis](procedures/technical-and-creative-analysis.md) |
| Comprobar si una solución respeta lo que ya funciona | [Arquitectura y preservación](references/architecture-and-preservation.md) |
| Determinar qué acredita una verificación | [QA y evidencia](references/qa-and-evidence.md) |
| Distribuir responsabilidades y preparar trabajo local | [Colaboración](references/chatgpt-codex-collaboration.md), [clasificación](procedures/request-triage.md) y [preparación del encargo](procedures/codex-task-preparation.md) |
| Planificar, revisar una entrega o decidir su cierre | [Planificación](procedures/milestone-planning.md), [revisión del informe](procedures/codex-report-review.md) y [validación del hito](procedures/milestone-validation.md) |

Las plantillas se rellenan solo cuando sirven al encargo. Hay una para la [orden propuesta](templates/codex-task.md), otra para la [revisión de un informe](templates/codex-report-review.md), otra para el [balance de un hito](templates/milestone-review.md) y otra para una [decisión con su procedencia](templates/decision-record.md).
