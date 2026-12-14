# NO SPARK IS YOURS — instrucciones del proyecto

Proyecto exclusivo: `D:/Unity/NO SPARK IS YOURS`. Unity **6000.5.5f1**, C#, URP 2D; acción cenital. Arquitectura vigente: cinco ensamblados Renacimiento. Responder en español y con concisión.

## Autoridad y entrada

1. La orden aprobada por el usuario fija el alcance. Aplicar también las instrucciones superiores.
2. **Chat director.** Consultar la [bitácora del director](<E:/NO_SPARK_SALIDAS/BITACORA_DIRECTOR.md>) y [Dirección actual](<E:/NO_SPARK_SALIDAS/DIRECCION_ACTUAL.md>). Revisar entregas, preparar órdenes y elevar al usuario las decisiones.
3. **Chat ejecutor.** Leer la orden activa indicada por el usuario y el [último estado técnico](Documentation/Development/ESTADO_ACTUAL.md). Ampliar solo los enlaces pertinentes.
4. Consultar la [autoridad de diseño y procedencia](Documentation/Design/README.md) para identificar la referencia creativa aplicable a la línea y al alcance del encargo. Aplicar las decisiones posteriores de Dirección únicamente dentro del alcance que resuelven. Las hipótesis y parámetros provisionales requieren ratificación expresa.
5. Código e informes actuales acreditan implementación; documentos históricos acreditan su fecha, no instrucciones operativas presentes. No rediseñar ni inventar mecánicas aprobadas.

## Trabajo y preservación

- Implementar solo tareas autorizadas. Inspeccionar la configuración y el trabajo existente antes de editar; preservar cambios ajenos.
- Preservar `.meta`, GUID y referencias. No modificar Assets, escenas, prefabs, paquetes, ProjectSettings, URP o configuraciones fuera de autorización explícita. No editar generados ni cachés.
- Partidas reales protegidas: no abrir, migrar, copiar, restaurar ni usar como fixtures sin autorización específica. La composición R04 usa fixtures sintéticos externos con guardas; no retirarlas.
- Instalaciones, actualizaciones, nuevas dependencias/MCP, restauraciones y cambios de configuración requieren autorización. Las recetas no la conceden.
- No reactivar sistemas archivados como solución automática. Consultar el [índice de contratos](Documentation/Development/ARQUITECTURA_Y_CONTRATOS.md) antes de cambios C#; conservar autoridades únicas y presentación como proyección.
- No trabajar sobre otra copia del proyecto. `E:/Unity/Editor/Unity.exe` es una instalación válida del Editor, no otro proyecto autorizado.

## Skills y Unity

- Elegir solo la skill pertinente; leer su entrada breve y después la referencia/sección necesaria. No precargar todas las skills, el GDD completo ni los expedientes históricos.
- Antes de cualquier comando `unity`, leer [.agents/skills/unity-cli/SKILL.md](.agents/skills/unity-cli/SKILL.md). Comprobar acceso mediante `editor status`, siempre con `--project-path 'D:/Unity/NO SPARK IS YOURS'`; consultar el schema vivo por término. El puerto es dinámico: no fijar 7800/7801 como constante.
- No abrir/cerrar Editor, cambiar escena/foco/Play ni instalar para resolver una consulta sin alcance que lo autorice. No batchmode con el proyecto abierto.
- Para validación documental, no compilar ni ejecutar suites o Play. Para código autorizado, compilar y probar de forma dirigida cuando sea posible; ampliar solo con causa y alcance. No repetir suites válidas sin cambio o motivo.

## Evidencia y Git

- Separar pruebas nuevas, antecedentes históricos, automatización, interacción humana y aprobación artística. Reportar contadores, fecha, XML/log, riesgos y límites; silencio o exit code aislado no certifican éxito.
- Consultar [pruebas y recuperación](Documentation/Development/VALIDACION_Y_EVIDENCIAS.md). Conservar visible el resultado vigente y la historia de `RuntimeTests.NewCompositionGate`; no excluirlo silenciosamente de suites generales.
- Git solo dentro del alcance autorizado. Si la orden lo prohíbe, cero comandos Git, wrappers VCS, hooks o selección `--affected` que lo consulte, incluidos status/diff. Los hashes no prueban rama ni índice.
- Nunca usar `git add -A`, `git add .`, `git reset --hard` o `git clean`. Stage solo de rutas expresamente autorizadas. Commit, push, merge y operaciones sobre main requieren permiso explícito.
- Al entregar, actualizar la continuidad solo dentro del alcance documental autorizado y conservar evidencias fechadas fuera del proyecto. No iniciar la fase siguiente automáticamente ni actualizar memorias globales sin petición directa.

### Enrutamiento de producción — Forja F02

La orden actual prevalece sobre el estado histórico F01. Índice de las ocho skills (elegir una entrada principal):
- [art-production](.agents/skills/no-spark-art-production/SKILL.md): sprites, fuentes y atlas.
- [content-design](.agents/skills/no-spark-content-design/SKILL.md): espacios, rutas y consecuencias de estado.
- [audiovisual](.agents/skills/no-spark-audiovisual/SKILL.md): audio, señales y capturas.
- [csharp-quality](.agents/skills/no-spark-csharp-quality/SKILL.md): contratos y cambios C#.
- [unity-test-gate](.agents/skills/no-spark-unity-test-gate/SKILL.md): selección y evidencia de pruebas autorizadas.
- [documentation](.agents/skills/no-spark-documentation/SKILL.md): documentación y continuidad.
- [unity-cli](.agents/skills/unity-cli/SKILL.md): operación concreta del Editor/CLI autorizada.
- [direccion](.agents/skills/no-spark-direccion/SKILL.md): revisión de entregas y redacción de órdenes, solo lectura (chat director, no ejecutor).

Ampliar por disciplina solo cuando la tarea lo requiera. Las nuevas skills no aprueban contenido ni autorizan integración, instalaciones o F03. [Entrega F02](D:/Unity/OperacionForja/F02/INFORME_FINAL_F02.md).
