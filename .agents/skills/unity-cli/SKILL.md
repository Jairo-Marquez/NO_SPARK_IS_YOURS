---
name: unity-cli
description: "Consultar y controlar Unity mediante CLI/Pipeline: Editor, escenas, assets, pruebas, builds e infraestructura. Usar al ejecutar comandos unity; cargar solo la referencia necesaria."
allowed-tools:
  - Bash
---

# Unity CLI

Proyecto oficial: `D:\Unity\NO SPARK IS YOURS`. Leer la orden vigente y `AGENTS.md`; contexto de Renacimiento solo cuando corresponda en [ruta del proyecto](references/project-renacimiento.md). Las recetas de instalación, edición y VCS describen capacidades; no autorizan ejecutarlas. Conservar la versión instalada salvo autorización expresa para actualizar. No cambiar Packages, ProjectSettings, GUIDs ni trabajo ajeno fuera del alcance aprobado.

## Consulta mínima del Editor

Fijar `--project-path 'D:\Unity\NO SPARK IS YOURS'` en cada consulta al Editor; no tomar otra copia si esta no responde. Consultar estado antes de automatizar. El puerto es dinámico: descubrirlo en la respuesta, no fijar los históricos 7800/7801:

```powershell
unity command editor status --project-path 'D:\Unity\NO SPARK IS YOURS' --format json
unity command --query 'termino concreto' --project-path 'D:\Unity\NO SPARK IS YOURS' --format json
```

La respuesta de `editor status` acredita acceso real a Pipeline; `unity status` puede detectar el Editor sin demostrarlo. Buscar por término y consultar el esquema vivo; no cargar el catálogo completo ni filtrar help para adivinar comandos. Poner parámetros Pipeline tras `--` para evitar colisiones con flags CLI.

Ante fallo, comprobar `unity status`, Safe Mode, importación pendiente y restricciones del entorno según [recuperación](references/editor-workflow.md). No instalar, abrir/cerrar otro Editor, modificar escenas o repetir llamadas a ciegas como sustituto del diagnóstico. Un timeout puede haber aplicado cambios: comprobar estado antes de reintentar. No enviar logs mediante `unity bug` sin autorización.

Usar JSON y comprobar `success`, código de salida, `errors`, `warnings` y `notifications`; conservar la evidencia original y reportar avisos. `data` vacío o silencio no demuestran éxito. Mantener resúmenes compactos con rutas/hashes; ampliar evidencia solo cuando resuelva una incertidumbre. El [contrato CLI](references/cli-runtime-reference.md) y [diagnóstico](references/runtime-diagnostics.md) detallan excepciones y códigos.

## Límites que acompañan cualquier receta

- Si hay una sesión Play del usuario, limitarse a lectura salvo autorización aplicable. No cambiar foco, pausa, fondo o ticks por una mera consulta.
- Para gameplay, Play y una captura no bastan: comprobar avance de frames y consola; distinguir automatización de interacción humana. Leer [verificación Play](references/playmode-verification-loop.md).
- Pruebas filtradas pertinentes primero. No batchmode con el proyecto abierto, no cerrar su Editor para poder probar y no repetir suites aprobadas sin cambio o causa nueva. Suites generales solo dentro de la autorización, con motivo documentado. Leer [pruebas/build](references/ci-recipes.md).
- **Git:** si dirección prohíbe operaciones Git, cero comandos Git o envoltorios VCS, incluidos status/diff, `--affected`, worktrees, hooks y operaciones que consulten Git indirectamente. Los hashes verifican archivos; no certifican rama ni índice. En otras tareas, lectura solo dentro del alcance autorizado; stage de rutas explícitamente autorizadas. Nunca usar `git add -A`, `git add .`, `git reset --hard` ni `git clean`. Commit, push, merge y operaciones sobre main requieren autorización explícita. Ninguna referencia la concede.

## Referencias bajo demanda

Leer solo la fila pertinente y, si hace falta, la sección enlazada. Comprobar disponibilidad de skills/plugins citados; no instalarlos por defecto. Conservar estas capacidades sin cargar sus manuales al inicio:

| Necesidad | Referencia |
|---|---|
| Buscar/dirigir Editor, Safe Mode, importación, sandbox, edición | [editor-workflow](references/editor-workflow.md); [Pipeline, MCP, jobs y schemas](references/integration-advanced.md) |
| Flags, entorno, códigos, mapa completo de grupos | [contrato CLI](references/cli-runtime-reference.md) |
| Configuración, contextos, proxy y Hub | [config-hub](references/config-hub.md) |
| Instalación, proyecto nuevo, abrir/cerrar, plantillas, módulos | [setup-recipes](references/setup-recipes.md); [editors-install](references/editors-install.md); [projects-templates](references/projects-templates.md) |
| Auth, licencias, organizaciones y proyectos cloud | [auth-license-cloud](references/auth-license-cloud.md) |
| Cloud Build y Pipeline Automation | [cloud-edit-recipes](references/cloud-edit-recipes.md); [cloud-automation](references/cloud-automation.md) |
| Generar assets, AI y plugin catalog | [asset-generation-recipes](references/asset-generation-recipes.md) |
| Build, CI y pruebas filtradas/reportes | [ci-recipes](references/ci-recipes.md); [build-run-test](references/build-run-test.md) |
| Logs, fallos, avisos, telemetría y mantenimiento | [runtime-diagnostics](references/runtime-diagnostics.md); [diagnostics-maintenance](references/diagnostics-maintenance.md) |
| Documentación Unity ajustada a versión | [docs-workflow](references/docs-workflow.md) |
| VCS/Git/UVCS dentro de autorización | [version-control](references/version-control.md) |
| Anotaciones, adjuntos y Jira | [collaboration](references/collaboration.md) |
