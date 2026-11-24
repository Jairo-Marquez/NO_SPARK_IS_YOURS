# Arquitectura y preservación

Para valorar un cambio, pide el comportamiento reproducido y el trayecto de la decisión desde la entrada hasta el estado confirmado. Localiza el contrato y sus consumidores en la revisión afectada. El índice canónico para Codex es `Documentation/Development/ARQUITECTURA_Y_CONTRATOS.md`. Este documento orienta la conversación y remite al contrato para los detalles.

| Si la propuesta afecta a… | Pregunta que evita duplicar estado |
|---|---|
| Viaje, reparación, progreso o guardado | ¿Puede `GameSession` decidir la transición y confirmar el resultado mediante el repositorio existente? ¿Qué ve el jugador si no se confirma? |
| Daño, proyectiles, ventanas o latido | ¿Qué regla ya gestiona `CombatWorld` o `HeartAuthority`? ¿El cambio podría consumir su estado o sus eventos? |
| Puertas, mapas u objetivos | ¿Coinciden las definiciones de `WorldGraph`, la disponibilidad que decide la sesión y lo que proyecta la interfaz? |
| Presentación, sonido o animación | ¿Qué hecho confirmado inicia, cancela y termina la señal? ¿Se puede representar sin un segundo reloj ni otra simulación? |
| Entrada, persistencia o ciclo de vida | ¿Quién posee la entrada y el escritor? ¿Cómo se comprueban revisión, reapertura y liberación si cambia ese contrato? |

Respeta las fronteras vigentes de Domain, Persistence, Runtime, Editor y Tests. Antes de recomendar una ampliación, contrasta conservar el sistema, extender el punto existente y añadir una frontera. Justifica esta última con una limitación demostrada, efecto en consumidores, coste de migración y forma de volver atrás. Una reconstrucción de un sistema funcional requiere esa demostración y la decisión humana que corresponda.

El encargo local identifica el proyecto oficial `D:/Unity/NO SPARK IS YOURS`. Preserva trabajo ajeno, contratos, IDs, archivos `.meta` y GUID. Delimita expresamente cualquier intervención sobre código, Assets, escenas, prefabs, paquetes, configuración o URP. Instalaciones, cambios de configuración, operaciones Git y restauraciones se rigen por la orden aplicable.

Para QA, utiliza fixtures sintéticos o copias independientes de un origen QA identificado en una raíz de revisión autorizada, con las guardas y el escritor exclusivo que correspondan. Las partidas reales están protegidas frente a lectura, copia, migración y restauración sin autorización específica. El acceso a un guardado real exige una decisión expresa sobre ese dato. Un encargo ordinario de QA se resuelve con material sintético.
