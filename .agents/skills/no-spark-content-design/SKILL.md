---
name: no-spark-content-design
description: Diseñar o revisar espacios, rutas, encuentros, máquinas y consecuencias narrativas de Renacimiento, con IDs y restauraciones coherentes. No usar para implementar sistemas paralelos, aprobar hipótesis o producir arte y mezcla.
---

# Diseño de contenido

Partir de [autoridad de diseño](../../../Documentation/Design/README.md) y [WorldGraph/contratos](../../../Documentation/Development/ARQUITECTURA_Y_CONTRATOS.md). GDD v1.2 §14 orienta El patio que vuelve a respirar; la skill no autoriza desarrollarlo.

Separar implementado, candidato, aprobado y validación pendiente. Cada decisión candidata lleva propósito, contrato afectado y pregunta de aceptación. Una mecánica documentada no queda ratificada por aparecer en un encuentro.

- Para espacio, rutas, coberturas o máquina: [ficha y consistencia](references/espacios-y-rutas.md).
- Para restauración, narrativa, objetivos y accesibilidad: [estado y aceptación](references/estado-y-narrativa.md).

Usar IDs estables y comprobar destinos, rutas de entrada/salida y condiciones de acceso. WorldGraph contiene definiciones; GameSession decide progreso, CombatWorld combate y HeartAuthority el latido. No introducir narrador/quest manager/escritor paralelo para resolver una ficha de contenido.

Entregar definición documental con mapa de conexiones, condiciones y cambios observables, procedencia y aceptación pendiente. Validar consistencia y contraejemplos fuera del proyecto cuando ese ejercicio esté autorizado. Python/JSON están verificados; no hay editor narrativo especializado acreditado ni es requisito. [Ejercicio externo F02](D:/Unity/OperacionForja/F02/ejercicios/contenido.md).

No aplicar esta skill como permiso para añadir WorldGraph, escenas, enemigos, parámetros o campaña. Si la orden incluye implementación, consultar quality y pruebas solo para los contratos que cambien; si solo pide diseño, terminar con candidato revisable.
