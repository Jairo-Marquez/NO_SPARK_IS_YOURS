# H29.1 — Diagnóstico de rendimiento y optimización de presentación

Fecha: 10 de noviembre de 2026. Proyecto: `D:/Unity/NO SPARK IS YOURS`.
Rama: `desarrollo/h29-1-estabilizacion-20261109`. HEAD: `4865089c0ef0de51290e2c5f187d747d319286c8`, con trabajo local acumulado.

Estado: corrección del constructor y regresión automatizada verificadas; diagnóstico de rendimiento parcial. No hay aprobación integral de H29.1. La validación manual y la intermitencia de Fundición siguen pendientes.

## Autoridad y protección

El GDD v1.1 continúa siendo la autoridad: lienzo lógico de referencia 640×360 y objetivo de 60 FPS en un equipo de referencia todavía sin definir. Este equipo no queda designado como mínimo oficial.

Se conservan gameplay, economía, guardado, física, dificultad, calidad gráfica, audio, menú cinematográfico y dependencias de A/B1/Core. No se eliminan archivos, no se cambian paquetes, URP ni GUID y no se preparan cambios, commits, merges ni pushes.

La dirección autorizó expresamente la corrección acotada del constructor H19 para manejar sus dos cambios temporales comprobados en ProjectSettings, manteniendo intacta la configuración final y sin modificar Packages.

Evidencia externa: `D:/Unity/H29.1-fase2-evidence/rendimiento-20261110-131933`.
`baseline.json` conserva los SHA-256 de 4454 archivos, el HEAD y el estado Git inicial; el índice estaba vacío.

## Equipo y metodología

- CPU: AMD Ryzen 5 2500U, 4 núcleos y 8 procesadores lógicos.
- GPU: Radeon Vega 8 integrada; controlador 31.0.21924.61. La RAM de vídeo declarada por Windows no representa por sí sola toda la memoria compartida disponible.
- RAM física: 16060174336 bytes, aproximadamente 15 GiB.
- Unity: 6000.5.5f1, Editor Windows con DX11. Condiciones adicionales en `hardware.json`.
- Capturas iniciales: 30 segundos después de 8 segundos de calentamiento; Game View visible a 1366×584, VSync 0 y targetFrameRate -1, según las lecturas runtime. Combate: un segundo de calentamiento, registrando fase, sala y enemigos por frame.
- Perfil temporal mediante el fixture existente `H19DemoFixtures`; no se sustituye la partida del usuario. Se usan APIs reales para preparar escenarios controlados, lo cual no constituye validación manual de gameplay.
- Tiempo de frame: `Time.unscaledDeltaTime`; media y percentiles calculados a partir de los frames registrados. FPS = 1000 / tiempo medio en ms.
- CPU/GPU y asignaciones: contadores existentes de `ProfilerRecorder`. Sus valores en Editor incluyen costes del host; Main Thread no equivale automáticamente a CPU activa exclusivamente del juego. Los draw calls proceden de `UnityEditor.UnityStats`, no de una captura aislada del ejecutable.
- No se usa un contador inválido como cero. Batches totales y overdraw quedan sin medir. Un tiempo de GPU no equivale a porcentaje de utilización GPU.
- Los instrumentos se compilan en memoria desde archivos externos. No se añaden componentes ni herramientas permanentes al proyecto. Los censos de recursos se guardan por separado y pueden provocar perturbaciones puntuales; no fundamentan una mejora de FPS.

## Rendimiento original medido en Editor

| Escenario | Frames | Media ms | FPS | P95 ms | GPU media ms | Asignación mediana bytes/frame | Draw calls medianos | Colecciones GC |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| Menú cinematográfico | 2854 | 10,51 | 95,1 | 18,13 | 3,58 | 14151 | 32 | 1 |
| Refugio | 2537 | 11,83 | 84,6 | 17,84 | 3,07 | 22345 | 135 | 0 |
| Investigación Fundición, preparación | 2403 | 12,48 | 80,1 | 18,99 | 3,20 | 30671 | 158 | 0 |
| Investigación Fundición, combate sala 0 | 2333 | 12,87 | 77,7 | 19,61 | 3,19 | 38063 | 216 | 0 |
| Acercamiento de expedición | 2664 | 11,26 | 88,8 | 14,41 | 2,16 | 17775 | 340 | 0 |
| Investigación Vivero, preparación 1 | 2585 | 11,60 | 86,2 | 15,68 | 3,20 | 30713 | 158 | 0 |
| Investigación Vivero, preparación 2 | 2484 | 12,08 | 82,8 | 17,15 | 2,41 | 30713 | 155 | 0 |

Archivos: `editor-title-04.json`, `editor-refuge-01.json`, `editor-foundry-intro-01.json`, `editor-foundry-combat-01.json`, `editor-expedition-approach-01.json` y `editor-vivero-intro-01/02.json`; agregados en `summary-before.json`.

El combate de Fundición mantuvo fase Combat durante la captura. No es una prueba de estrés ni demuestra el comportamiento de todos los encuentros, guardianes, proyectiles o de la cámara de cuatro pulsos.

La entrada menú→Refugio tardó 4,1289864 segundos hasta observar `InRefuge`: `title-refuge-load.json`. Es una sola ejecución del Editor, no una distribución de cargas frías/calientes ni una medida del ejecutable.

La importación inicial del Editor duró 222,673 segundos, con recompilación de paquetes. Esa cifra y el consumo durante la construcción no se atribuyen a cargas runtime del juego.

## Ejecutable Development: referencia actual separada

Se ejecutó la construcción final aprobada en Windows, DX11, ventana cliente solicitada y verificada de **1280×720**, sin Editor del proyecto abierto. Se usó el diagnóstico H19 existente mediante su argumento explícito; no se añadieron símbolos, paquetes ni componentes permanentes al proyecto. Se solicitó foco para la ventana antes del intervalo analizado. No se modificaron VSync ni el límite de FPS; sus valores efectivos no están expuestos por este diagnóstico del Player.

La primera captura, `native-title-current`, mostró una alerta del Firewall superpuesta y queda excluida como referencia limpia. No se concedió acceso de red ni se modificaron reglas. Se repitió el mismo ejecutable; `native-title-repeat/menu.png` muestra el menú cinematográfico sin esa alerta. La captura de pantalla tiene una franja de barra de tareas en su borde inferior: no certifica una inspección visual completa. Ambas ejecuciones terminaron normalmente con código 0 y hashes de partidas idénticos; las partidas se respaldaron externamente antes de cada ejecución.

Resultados de la repetición, después del calentamiento: 29 intervalos H19, **1755 frames / 29,4383 segundos**. Los intervalos se seleccionan entre 12 y 42 segundos desde la primera muestra; las métricas del proceso usan 11 observaciones entre los segundos 12 y 45 desde su lanzamiento. Los relojes de ambas fuentes tienen distinto origen y no se presentan como muestras sincronizadas por frame.

| Métrica | Valor observado |
|---|---:|
| Frame medio / FPS derivado | 16,774 ms / 59,62 |
| Mayor frame observado en esos intervalos | 49,957 ms |
| CPU del proceso, normalizada sobre 8 procesadores lógicos | 6,24 % |
| Working set mediano del proceso | 321044480 bytes |
| Memoria privada comprometida mediana | 487956480 bytes |
| Memoria asignada por Unity, mediana | 185445949 bytes |
| Memoria administrada ocupada, mediana | 3977216 bytes |
| GPU 3D, utilización mediana WDDM por proceso | 16,11 % |
| GPU memoria compartida / dedicada, medianas WDDM | 21139456 / 41160704 bytes |
| Colecciones de generación 0 registradas | 20 |
| Fase / AudioListener observados | TITLE / 1 |

WDDM suministró 11 observaciones válidas sin errores; se toma el máximo de los motores 3D del proceso en cada observación, sin sumar motores distintos. Su porcentaje no es tiempo GPU en milisegundos. Working set, memoria comprometida, memoria administrada y memoria gráfica son medidas diferentes y no deben sumarse como si fueran independientes. H19 hace un censo que asigna arrays cada segundo; no se deduce asignación por frame a partir del tamaño del heap.

El diagnóstico no registró errores runtime. El log de cierre sí contiene una advertencia sobre liberación tardía de ComputeBuffer y un resumen de asignaciones de PlayerConnection (`MemoryLeaks`, allocatedMemory 25831). No hay stack de creación ni series de sesiones que permitan atribuirlo al juego, inferencia, renderizado o instrumentación, ni demostrar crecimiento persistente. Se conserva como hallazgo pendiente, sin cambiar recursos por conjetura. Las 20 colecciones también requieren atribución y medición de pausas; no prueban por sí solas un defecto específico ni una mejora.

Esta referencia pertenece únicamente al menú actual. Resolución, proceso y límites difieren de las capturas del Editor; **no es una comparación antes/después ni demuestra una mejora de FPS**. No se midieron todavía CPU por sistema, GPU ms, overdraw o batched draw calls del ejecutable. Evidencias: `native-summary.json`, `analyze-native.py`, `native-title-repeat/process.json`, `player.log` y `H19_performance_59dd75e103324087b8f934dbcee5917c.json` dentro de esa carpeta.

## Memoria, recursos y sistemas revisados

`refuge-assets.json` registra 127 transforms activos, 114 SpriteRenderer, 132 materiales cargados incluyendo los del Editor, 10 clips cargados y 9 AudioSource. Solo se observó reproduciendo `amb_refuge`, de 24 segundos y unos 2,12 MB según el censo runtime. Los demás sources estaban detenidos: su existencia por sí sola no prueba un desperdicio ni justifica eliminarlos.

Las mayores texturas de ese censo eran superficies y atlas internos del Editor. El sprite `Cat_Provisional`, todavía funcional y compartido desde A, ocupa unos 4,82 MB en esa lectura. No se cambian importadores ni se reduce calidad sin una comparación visual y de memoria de ejecutable.

El inventario de disco encuentra 813 PNG, 534 SVG, 59 WAV, 2 materiales y ninguna extensión `.anim`/`.controller` en Assets. No significa que no haya animación: existen efectos, interpolaciones y presentación procedurales en C#. Tamaños de disco y mayores recursos quedan en `asset-disk-inventory.json`; no equivalen a RAM ni prueban que un asset esté cargado innecesariamente.

`StageASession.SpawnShot` ya reutiliza proyectiles inactivos y amplía su pool cuando hace falta. No se crea otro pool. Se mantienen la resolución cronológica de impactos y todas las reglas de combate. Se identifican construcciones repetidas de texto, snapshots y estilos IMGUI como candidatos a perfilado posterior, sin refactorizarlos a partir de una búsqueda estática.

El contador GC.CollectionCount(0) no aumentó en varios intervalos con picos P95. Eso no mide la duración de pausas ni las porciones del GC incremental y no permite atribuir o excluir su participación. Falta perfilarlas y ampliar las cargas en ejecutable.

## Optimización conservada y comparación válida

Archivo: `Assets/NoSpark/H21Presentation/Runtime/H21CardView.cs`.

Se reutilizan los dos GUIStyle privados de título y cuerpo. Se reconstruyen si cambia GUISkin o la escala de texto y se invalidan en SubsystemRegistration. Se conservan tamaños, color, wordWrap, richText, contenido, controles y cálculos de disposición. No se almacenan snapshots ni decisiones de gameplay en esta caché.

Una comparación inicial entre sesiones completas no era equivalente: el Editor restauró Game View a 748×146 y cambió su carga global después de construir. `editor-title-after-01.json` y `editor-vivero-intro-after-01.json` se conservan, pero no se usan para declarar una mejora de FPS o una reducción global de memoria.

Se comparó entonces el método original, cargado desde la DLL del primer desarrollo compilado antes del cambio, con el método optimizado en el mismo proceso y con iguales entradas. El instrumento verifica que sean tipos de ensamblados distintos. Ejecuta 50 dibujos fuera del área visible por evento Layout/Repaint: se comparan únicamente frames con 100 llamadas. Alterna original/caché/original/caché en cuatro bloques; excluye calentamiento y bordes de bloque.

| Bloque | Implementación | Frames con 100 llamadas | Asignación mediana del frame |
|---|---|---:|---:|
| 0 | Original | 239 | 197494 bytes |
| 1 | Caché | 232 | 157546 bytes |
| 2 | Original | 229 | 197546 bytes |
| 3 | Caché | 191 | 157550 bytes |

Reducción observada: 39948 y 39996 bytes por 100 llamadas, aproximadamente **400 bytes por dibujo**. El contador cubre el frame completo; la alternancia y repetición limitan su variabilidad. Es un microbenchmark amplificado de asignaciones, no un escenario de 100 tarjetas del juego ni prueba de más FPS, menor uso GPU o menos pausas GC en una partida.

Evidencia y fuente del instrumento: `card-original-vs-cache.json`, `CardComparison.cs` y DLL original en `development-before/NO_SPARK_IS_YOURS_Data/Managed/NoSpark.H21Presentation.dll`.

## Constructor H19: causa y corrección autorizada

El primer BuildPipeline produjo el ejecutable en 493,12 segundos, pero la guarda original lo rechazó porque cambió ProjectSettings.asset. El recibo `development-before/H19_BUILD_RESULT.json` conserva `result: Failed` y `configurationUnchanged: false`; no se reescribe para simular una construcción aprobada.

Cambios comprobados: añadido de `SENTIS_ANALYTICS_ENABLED` por AnalyticsDefineManager del paquete de inferencia; añadido del asset ya configurado de Input System a `preloadedAssets`. No se modifica ninguno de esos paquetes.

El constructor ahora guarda los bytes originales y el archivo alterado fuera del proyecto. Reconoce exclusivamente esas dos transformaciones, vinculando el preload al GUID y fileID obtenidos de EditorBuildSettings. Restaura la memoria nativa de esos dos campos y los bytes originales en finally, también ante una excepción de construcción o de exportación de evidencia. Cualquier diferencia inesperada queda conservada y continúa provocando rechazo mediante la comparación completa de Packages y ProjectSettings.

Un fallo de preservación o exportación marca el recibo como Failed y se propaga; no basta con que exista un EXE. Se elimina el commit histórico fijo del recibo: el llamador puede proporcionar `NOSPARK_BUILD_SOURCE_COMMIT`, y si no lo hace se registra que el dato no está disponible.

La primera corrección se probó en una construcción real de 201,21 segundos y fue rechazada: la búsqueda inicial de `Standalone` capturaba applicationIdentifier, porque esa clave se repite en diferentes secciones del YAML. Los fixtures iniciales no representaban esa repetición. Se conserva el recibo Failed de `development-verified` y el archivo alterado; no se presenta ese ejecutable como una construcción validada.

El reconocimiento y la restauración nativa ahora buscan Standalone exclusivamente dentro de scriptingDefineSymbols. Los fixtures incorporan applicationIdentifier y buildNumber con sus propias claves Standalone, y un caso adicional rechaza cambios en esas secciones. La función corregida, compilada directamente desde la fuente de producción, reconoce el delta real guardado: `real-delta-probe-fixed.json`.

La construcción final real terminó con **Succeeded**, Unity **0**, `configurationUnchanged: true` y `temporaryProjectSettingsRestored: true`, en 169,9954818 segundos de BuildPipeline. El recibo registra el HEAD real y la referencia de Input System esperada. Evidencias: `development-final/H19_BUILD_RESULT.json`, `build-final.log` y `build-final-process-result.json`. Después de terminar el proceso, los hashes anterior y posterior de ProjectSettings.asset son exactamente `5728b45c49c6450861c0cc8ddae6fdc539cf0d7ad6a7b78cc5f0f2f34d3de032`. SENTIS_ANALYTICS_ENABLED no se reintroduce en el archivo conservado. Los tiempos de construcción no se usan como mejora de rendimiento: cambian las cachés de compilación.

La protección no promete recuperarse de un corte de energía o de un sistema de archivos que impida restaurar los bytes; en esos casos debe fallar y conservar las copias externas disponibles. El paquete de inferencia continúa intacto: futuras operaciones del Editor ajenas al constructor pueden volver a ensuciar el define y requieren comprobar el estado antes de guardar.

## Verificación y archivos de esta intervención

Comprobado: **784/784 EditMode**, sin fallos, omitidas ni inconclusas; Unity y runner terminaron con código 0. Incluye las **769 pruebas originales**, sin ninguna identidad perdida, y **15 casos nuevos** del constructor. Duración: 490,3497542 segundos. Se ejecutó el runner del proyecto sin filtro, con Unity 6000.5.5f1. XML y log completos: `C:/Users/jairi/AppData/Local/NoSparkCodex/TestResults/EditMode/20261110-162023-d9272cf3d2d944189501e981e5113e30.xml` y `.log`; comparación de identidades en `editmode-comparison.json`.

Los casos nuevos cubren cambios temporales permitidos, claves Standalone repetidas, diferencias inesperadas, conservación byte a byte, fallo simulado de construcción, fallo al exportar evidencia y fallo del callback nativo. No se provocó deliberadamente un fallo nativo de BuildPipeline después de la corrección final; la ruta excepcional se valida mediante esos fixtures y no se presenta como una tercera construcción fallida real.

Compilación sin errores C#, `git diff --check` de los cuatro archivos correcto, y 1/1 prueba PlayMode `LoanPresentationUsesOneActiveAudioHostAndRealCastFacts`. H21 pasó **40/40** y H20 pasó **19/19** en Game View: `h21-full-gui.xml` y `h20-full-gui.xml`. El ajuste posterior solo afecta al constructor y sus pruebas; H21CardView no ha cambiado desde esas ejecuciones.

Una comprobación adicional en OnGUI real pasó 6/6 combinaciones de dos skins y tres escalas de texto, verificando tamaño de fuente, padding, estilo y opciones de texto tras cambiar de skin: `card-scale-skin.json`. No sustituye una revisión visual manual.

Antes del cierre se verificaron escenas sin cambios, ningún prefab abierto y ningún asset de Assets pendiente de guardar. EditorBuildSettings estaba marcado dirty pero sus valores serializados coincidían con el disco. Al cerrar se recuperó exclusivamente ProjectSettings.asset desde la copia autorizada y se verificó el SHA-256 `5728b45c49c6450861c0cc8ddae6fdc539cf0d7ad6a7b78cc5f0f2f34d3de032`. La comparación de los 4454 archivos iniciales solo encontró los cuatro archivos fuente de esta intervención: `post-gui-integrity.json`.

Archivos modificados:

- `Assets/NoSpark/H19Gameplay/Editor/H19WindowsBuild.cs`: preservación estricta y recibo de construcción.
- `Assets/NoSpark/H19Gameplay/Tests/Editor/H19PersistenceTests.cs`: 15 casos adicionales de preservación.
- `Assets/NoSpark/H19Gameplay/Tests/Editor/NoSpark.H19Gameplay.EditorTests.asmdef`: referencia al ensamblado del constructor para probarlo directamente.
- `Assets/NoSpark/H21Presentation/Runtime/H21CardView.cs`: reutilización de estilos de presentación.
- `Documentation/Technical/H29_1_RENDIMIENTO.md`: este informe nuevo.

Los 15 casos nuevos no sustituyen ninguno de los 769 EditMode existentes. No hubo cambios de fuente posteriores a la ejecución completa de 784 pruebas y a la construcción final.

La comprobación final `final-integrity.json` revisó los **4454 archivos iniciales**: solo difieren los cuatro archivos fuente enumerados, sin archivos ausentes. Los **146 archivos** del inventario externo de trabajo ajeno conservan sus hashes. No hay diferencias nuevas en Packages, ProjectSettings ni archivos .meta; las modificaciones locales que ya existían respecto a Git siguen presentes. No desapareció ninguna línea del estado Git inicial: solo se añadieron los cuatro archivos modificados y este documento nuevo. HEAD y rama se conservan, e índice vacío. Las configuraciones locales se comparan contra la línea base y el respaldo autorizado, no contra main. No hubo limpieza, commit, push ni merge.

## Prioridades y pendientes

1. Ampliar las mediciones de desarrollo a escenarios jugables comparables. La construcción y la preservación posterior al cierre ya están verificadas; no extrapolar el rendimiento del Editor.
2. Capturar atribución de CPU y asignaciones en actividad real, distinguiendo IMGUI, snapshots, simulación, esperas y host del Editor. Optimizar solo los siguientes costes demostrados.
3. Ampliar escenarios a estrés de proyectiles/enemigos, guardianes, expediciones completas, suspensión/reanudación y recuperación; repetir cargas frías y calientes. Los setups controlados no sustituyen juego manual.
4. Medir batches totales, overdraw y pausas GC con instrumentos que expongan esos datos de forma válida. No modificar URP, atlas, compresión de audio o paquetes por intuición.
5. Mantener abierta la validación manual del director, incluida la intermitencia de Fundición. Las pruebas y microbenchmarks de esta orden no la cierran.
6. Atribuir la frecuencia de GC observada en Development y la liberación tardía de ComputeBuffer al cierre, con stacks y sesiones repetidas. No existe evidencia suficiente para corregir un sistema concreto ni para afirmar una fuga creciente.
