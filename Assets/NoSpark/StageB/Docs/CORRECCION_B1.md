# Corrección B1 — leer antes de incorporar

Base: ZIP B1 entregado anteriormente, sobre A y Unity 6000.5.5f1. Se mantienen las mecánicas de esa entrega. No se recibió una copia de las ediciones posteriores del proyecto local del usuario.

## Incorporación segura

**No copies este ZIP encima sin hacer los movimientos: dejaría scripts y GUID duplicados.** Cierra Unity y extrae el ZIP en una carpeta separada. La herramienta incluida requiere Python 3 ya disponible y solo usa su biblioteca estándar; no instala nada.

Desde una terminal, ejecuta (sustituye ambas rutas):

```text
python "CARPETA_EXTRAIDA/Assets/NoSpark/StageB/Docs/aplicar_correccion_b1.py" --project "RUTA_DE_TU_PROYECTO"
```

El proyecto indicado debe contener Assets y ProjectSettings. La herramienta lee la versión y hashes, verifica todos los archivos antes de escribir, conserva un ZIP de respaldo dentro de `Assets/NoSpark/MigrationBackups/`, incorpora los archivos y retira únicamente las rutas antiguas movidas. Si detecta ediciones locales distintas, se detiene antes de cambiar archivos. No modifica Packages, ProjectSettings ni otros archivos externos a Assets. No ejecutes el script desde su copia ya incorporada en el proyecto.

Alternativa sin Python: con Unity cerrado, haz una copia de `Assets/NoSpark`; mueve cada ruta `from` a su ruta `to` indicada en `MIGRACION_B1.json`, incluidos los .meta; después fusiona la carpeta Assets del ZIP reemplazando los archivos indicados en `ARCHIVOS_CORRECCION.txt`. No deben quedar los .cs ni el asmdef antiguos en StageA/Runtime. Su carpeta vacía y su .meta se conservan para evitar borrar metadatos innecesarios.

Para revertir la aplicación automática: cierra Unity; elimina solo las rutas nuevas enumeradas en el manifiesto (payload que no estaba en expected_before, más MIGRACION_B1.json); extrae el respaldo sobre la raíz del proyecto. Los archivos previos modificados y las rutas movidas se restauran desde el respaldo. No borres otros recursos tuyos ni el proyecto completo.

## Organización y alcance de migración

- `Core/Runtime`: una única implementación de movimiento, entrada, combate, estados, aparatos, canales, sesión, HUD y contrato `ComparisonScenario`. Ensamblado `NoSpark.Core`.
- `StageA`: escena, perfil, prefabs, arte, documentación y pruebas de referencia A. Solo se ajustan las referencias de sus ensamblados de editor/pruebas para consumir Core. No se reserializan sus assets ni se cambian valores, controles o flujo.
- `StageB/Runtime`: perfil concreto `TrialScenario`, con los datos, validación y trazados propios de B1. Ensamblado `NoSpark.StageB`, que depende de Core.
- `StageB/Editor` y `StageB/Tests`: herramientas y pruebas B1, con referencias explícitas a Core, B y los paquetes usados directamente.

La extracción es necesaria porque los componentes compartidos están referenciados por todos los prefabs y por ambas escenas. Mover solo los archivos añadidos habría dejado A dependiendo de B. No se duplicaron los controladores ni se creó una segunda implementación de A.

Se conservan literalmente los .meta de los 21 recursos movidos (20 scripts y un asmdef; 42 movimientos contando metadatos). El asmdef anterior se mueve y pasa de `NoSpark.StageA` a `NoSpark.Core`. Los namespaces históricos `NoSpark.StageA` se conservan para evitar renombrar tipos serializados. No se usan SerializeReference ni nombres de ensamblado cualificados en los assets inspeccionados; sus referencias a scripts son por GUID, que no cambian. Código externo propio que referencie el ensamblado `NoSpark.StageA` deberá cambiar esa referencia por `NoSpark.Core`; no se encontró tal dependencia adicional en la base disponible.

`StageAConfig.comparison` conserva su nombre y referencia serializada, pero su tipo declarado pasa de `TrialScenario` al contrato base `ComparisonScenario`; el perfil B existente hereda ese contrato y conserva clase, campos y GUID. Core no conoce el tipo concreto ni referencia StageB. Las pruebas que crean una copia editable del perfil hacen un cast explícito a TrialScenario.

## Correcciones y comprobaciones

El ensamblado `NoSpark.StageB.Editor` ahora referencia directamente `Unity.InputSystem`, necesario al inspeccionar el campo InputActionAsset de la sesión. También se revisan las referencias tras extraer Core. Es la corrección de código propuesta para CS0012; **no se declara compilación superada sin ejecutar Unity**.

Las dos búsquedas en pruebas usan `FindAnyObjectByType<StageASession>()`. Cada fixture carga una sola escena con una sesión; las pruebas verifican esa unicidad. No necesitaban orden por instance ID.

Resultados estáticos detallados en `VERIFICACION_CORRECCION.json`: grafo de ensamblados sin ciclos, sin dependencias de Core/A hacia B, GUID y fileIDs conservados, escenas y assets A/B sin cambios, comprobación léxica de C#, migración aplicada sobre una copia de ensayo y contenido del ZIP contrastado. No es compilación C# ni importación Unity.

`unity status` devolvió `unity: command not found`. No se ejecutaron editor, compilación, Test Runner ni Play. Tampoco se instalaron herramientas. La discrepancia URP preexistente entre manifest y lock permanece sin cambios.

## Verificación en tu editor

Abre Unity 6000.5.5f1 después de migrar, deja terminar la importación y revisa Console. Ejecuta `NO SPARK IS YOURS > Etapa B1 > Validar A y B1 (solo lectura)`, después Test Runner/EditMode para A y B. Las pruebas de integración entran y salen de Play. Comprueba A con su flujo de tres salas y revisión; luego B1 con conservar y ambas leyes/trazados. Abre las mismas escenas de StageA/Scenes y StageB/Scenes; controles e instrucciones jugables siguen en LEEME_B1.md.

Los informes de la primera B1 describen aquella entrega; esta corrección y su informe sustituyen sus afirmaciones de ubicación y dependencias. La propuesta de guardado sigue siendo documentación, sin persistencia implementada.
