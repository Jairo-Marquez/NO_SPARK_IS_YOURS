---
name: no-spark-csharp-quality
description: Revisar C# de Renacimiento, contratos de sus cinco ensamblados, autoridades únicas, seguridad y regresiones dentro del alcance autorizado.
---

# Calidad C# de Renacimiento

Leer `AGENTS.md` y la sección pertinente del [índice de contratos](../../../Documentation/Development/ARQUITECTURA_Y_CONTRATOS.md). Si el cambio afecta al diseño, consultar el [índice de autoridad de diseño](../../../Documentation/Design/README.md) para identificar la referencia aplicable al encargo. La ratificación de hipótesis corresponde a Dirección.

1. Inspeccionar código y trabajo existente; no reactivar archivados. Preservar fronteras de Domain, Persistence, Runtime, Editor y Tests descritas en el índice.
2. Una `GameSession` vigente, su `CombatWorld`, un `HeartAuthority`, entrada exclusiva, repositorio/escritor y `WorldGraph`. Sin segunda simulación/reloj; presentación consume estados/eventos y UI solicita acciones a la autoridad.
3. Revisar null/inicialización, suscripciones, generaciones, transiciones, oclusión/barridos, asignaciones y liberación. Persistencia: revisión esperada, acuse, idempotencia, schema/checksum y preservación de desconocidos. Mantener guardas/fixtures; no partidas reales.
4. Código autorizado: compilación y [pruebas dirigidas](../no-spark-unity-test-gate/SKILL.md); ampliar con causa y alcance. Documentación sola no dispara Unity/tests. No silenciar fallos.

SDK .NET externo no fija C# de Unity. Roslyn/format --verify solo con solución compatible existente y alcance permitido; no generar .sln/.csproj, restaurar dependencias ni formatear trabajo ajeno por conveniencia. Rigen salvaguardas AGENTS, incluido Git condicional y protección de paquetes/URP/GUID/configuración. Reportar evidencia y pendientes.
