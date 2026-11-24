---
name: no-spark-unity-test-gate
description: Seleccionar pruebas dirigidas de Renacimiento, distinguir evidencia nueva e histórica y verificar aislamiento, compilación y liberación sin sustituir revisión humana.
---

# Puerta de pruebas de Renacimiento

Leer `AGENTS.md`, la orden actual y [selección por contrato y evidencias](../../../Documentation/Development/VALIDACION_Y_EVIDENCIAS.md). Para documentación sola: validar archivos/enlaces/escenarios; no Unity, compilación, tests o Play.

1. Elegir filtro mínimo por contrato y declarar cobertura parcial. [unity-cli](../unity-cli/SKILL.md): estado/compilación, schema vivo, D: fijado y puerto dinámico. Editor abierto: Pipeline; cerrado: batchmode solo autorizado. No cerrar Editor ni probar durante Play del usuario.
2. Inspeccionar efectos: tests Editor pueden entrar en Play y escribir fixtures/evidencias. Usar raíz nueva explícita bajo `ReviewRoot.AuthorizedParent` y el harness `ReviewTestScope`; no ampliar directorios, reutilizar perfiles históricos ni acceder a guardados reales. Verificar revisión/checksum/schema y liberación de escritor, locks, telemetría, entrada/audio/recursos según [contrato F03.1](D:/Unity/OperacionForja/F03.1/CONTRATO_RAIZ_REVISION.md).
3. `RuntimeTests.NewCompositionGate` tuvo un fallo histórico de expectativa en zona tranquila. Su resultado vigente y alcance están en la documentación canónica; no desactivar ni excluir silenciosamente. En F04, Dirección autorizó durante esa fase una corrección mínima de pruebas de `RuntimeTests.NewCompositionGate` si se demostraba que su expectativa estaba desactualizada, y los ajustes de aislamiento de los harnesses afectados por `ReviewRoot`, sin cambiar reglas de gameplay para aprobar. Todo mantenimiento o ejecución posterior requiere alcance en la orden vigente. [Orden F04, §5](<D:/Unity/OperacionForja/F04/ORDEN_F04.txt>)
4. Conservar XML/log; comprobar casos, compilación, exit code y finalización. Usar resumidor externo cuando corresponda. Reportar fecha/filtro/contadores/límites; distinguir historia. No repetir suites válidas sin cambio o causa.

Pruebas de software/entrada virtual no son validación humana o artística. No ocultar fallos ni borrar consola para aprobar. Rigen salvaguardas AGENTS: Git/diff/--affected solo con alcance permitido, tampoco wrappers si se prohíbe. Esta skill no concede instalaciones ni stage/commit/push/merge.

Automatización local y resúmenes: [guía vigente](../../../Documentation/Development/GUIA_AUTOMATIZACION.md). Build/revisión: [procedimiento](D:/Unity/OperacionForja/F03.1/GUIA_EJECUCION_WINDOWS.md); los contadores históricos no acreditan una ejecución nueva.
