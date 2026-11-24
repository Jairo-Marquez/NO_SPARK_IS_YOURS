# Colaboración entre Dirección, ChatGPT y Codex

| Quién | Responsabilidad | Qué entrega |
|---|---|---|
| Dirección humana | Fija el objetivo y la autorización vigente. Decide sobre diseño importante, arquitectura relevante y operaciones de riesgo. Aporta su experiencia de juego. | Orden identificable, observación o ratificación con alcance. |
| ChatGPT | Investiga con el material disponible, evalúa alternativas, discrepa cuando hay razones, prepara encargos y revisa resultados. Conecta la continuidad documental con el informe y la observación de Dirección. | Recomendación, duda decisiva o borrador de encargo con su estado de autorización. No opera Unity ni concede permisos a Codex. |
| Codex | Inspecciona el proyecto oficial antes de cambiarlo, conserva lo funcional y ejecuta únicamente la implementación y las comprobaciones autorizadas. | Evidencia reproducible de esa revisión, límites, archivos afectados y opinión técnica independiente, también cuando discrepa con ChatGPT. |

Para preparar un encargo, elige una Skill principal de Codex. Consulta `Documentation/Development/GUIA_TRABAJO_CODEX.md` si hay dudas de responsabilidad. Las entradas del proyecto se encuentran bajo `.agents/skills/`. ChatGPT utiliza esta tabla para dirigir el encargo y deja la ejecución de sus procedimientos a Codex.

| Skill de Codex | Cuándo tiene sentido encargarle trabajo |
|---|---|
| `no-spark-art-production` | Sprites, fuentes editables, animación, atlas y contrato de entrega visual. |
| `no-spark-audiovisual` | Señales de presentación, mezcla, iluminación, HUD y evidencia audiovisual. |
| `no-spark-content-design` | Rutas, encuentros, restauraciones, consecuencias y aceptación de una propuesta de contenido. |
| `no-spark-csharp-quality` | Revisión de C#, fronteras de ensamblados, titularidad del estado y regresiones. |
| `no-spark-documentation` | Decisiones, procedencia, informes y continuidad dentro del alcance. |
| `no-spark-unity-test-gate` | Selección de pruebas, aislamiento, cobertura y recuperación para QA autorizado. |
| `unity-cli` | Operación concreta del Editor o Pipeline cuando la orden la permite. |

Si la orden ya cubre el trabajo, conserva su alcance en el texto y deja a Codex las decisiones de implementación ordinarias. Si solo se pide un encargo, entrégalo como borrador. La decisión de enviarlo o autorizarlo corresponde a Dirección. Si llega nueva evidencia, explica qué parte de la recomendación cambia y qué resultados previos siguen siendo válidos.
