# H29.1 — Rendimiento del Player Development, segunda etapa

Fecha: 10 de noviembre de 2026. Proyecto: `D:/Unity/NO SPARK IS YOURS`.
Rama: `desarrollo/h29-1-estabilizacion-20261109`; HEAD `4865089c0ef0de51290e2c5f187d747d319286c8`, con cambios locales conservados.

Estado: reducción de asignaciones de presentación demostrada en Player Development; sin mejora demostrada de FPS, pausas GC o memoria residente. Este documento no aprueba H29.1 ni la intermitencia de Fundición.

## Continuidad y alcance

Se parte de la construcción H19 ya validada y de las mediciones anteriores en `H29_1_RENDIMIENTO.md`. No se repiten las baterías del constructor. Se mantiene el GDD v1.1: 640×360 lógico, objetivo de 60 FPS con hardware de referencia todavía sin definir; no se modifica ninguna regla para alcanzar ese objetivo.

Equipo: Ryzen 5 2500U, 4 núcleos/8 procesadores lógicos, Vega 8, controlador 31.0.21924.61, 16060174336 bytes de RAM física, Windows 10 Pro 19045, Unity 6000.5.5f1/DX11. El equipo y las configuraciones se conservan respecto a la primera etapa; no constituyen un mínimo oficial.

Evidencia externa de esta etapa: `D:/Unity/H29.1-fase2-evidence/rendimiento-etapa2-20261110-170253`.

## Instrumentación y protección de partidas

Se amplía la entrada optativa existente `H19DevelopmentCapture`, compilada exclusivamente en Development y excluida del Editor y de Release. Sin argumentos diagnósticos el juego conserva su arranque normal. Se reutiliza `H19DemoFixtures` para redirigir los escritores existentes a un perfil QA temporal, antes de cargar la primera escena. La partida real se copia externamente y se comprueban sus hashes antes y después de cada Player. No se reemplaza su contenido.

Los escenarios se seleccionan explícitamente mediante `--h19-performance-scenario=title|refuge|foundry|vivero|expedition`, junto con `--h19-diagnostics-dir=`. La preparación invoca las APIs existentes para entrar al Refugio e iniciar actividades o una expedición. En combate se envían estados de dispositivos temporales del Input System: movimiento, apuntado al enemigo más próximo, ataque y esquiva. No se aplica daño directo, invulnerabilidad, teletransporte, resolución artificial ni cambio de estadísticas.

Este jugador automatizado aporta trabajo y cambia el patrón de interacción respecto a una persona. Sus resultados no prueban validación manual ni resolución completa de una actividad. Los frames se etiquetan con fase real, enemigos vivos, sala e integridad; solo los frames Combat se agregan como combate. Se excluye un segundo al iniciar combate y cinco segundos en los demás segmentos. No se atribuyen a combate frames Cleared o Defeated.

Se capturan tiempos por frame y contadores ProfilerRecorder. Los contadores inválidos conservan -1 y se declaran no disponibles. Main Thread incluye esperas; no representa tiempo de CPU activa por sistema. Windows registra CPU del proceso, memoria residente/privada y utilización GPU 3D mediante WDDM. Los relojes del proceso y del juego tienen distinto origen; no se presentan como sincronizados por frame.

La captura de pilas de GC.Alloc es una ejecución diagnóstica separada, de tres segundos, mediante el Profiler binario de Unity. Su sobrecarga impide utilizarla como referencia de FPS. Referencias oficiales: [Profiler y pilas de asignación](https://docs.unity3d.com/es/current/ScriptReference/Profiling.Profiler-enableAllocationCallstacks.html), [datos de frames del Profiler](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Profiling.RawFrameDataView.html).

## Resultados

La construcción instrumentada terminó con Succeeded y código 0; `configurationUnchanged` y `temporaryProjectSettingsRestored` son true. Tiempo de BuildPipeline: 222,5970574 segundos. El hash de ProjectSettings.asset anterior y posterior al cierre es exactamente `5728b45c49c6450861c0cc8ddae6fdc539cf0d7ad6a7b78cc5f0f2f34d3de032`. Este tiempo de construcción no se usa como indicador de rendimiento del juego.

Las siguientes referencias se midieron sin Editor abierto, en procesos nuevos, cliente 1280×720, VSync **1** y targetFrameRate **-1**. No se forzó el vaciado de cachés del sistema operativo ni se fijaron frecuencias/temperaturas. Son encuentros iniciales de tres enemigos, no una prueba de estrés.

| Escenario / repetición, sin cambio de rendimiento entre ellas | Frames Combat | FPS medios | P95 ms | Máximo ms | Mediana bytes asignados/frame |
|---|---:|---:|---:|---:|---:|
| Investigación Fundición 01, primera sala, inicial | 591 | 59,96 | 16,65 | 32,94 | 14322 |
| Investigación Fundición 01, primera sala, repetición | 587 | 59,55 | 16,65 | 49,97 | 14322 |
| Investigación Vivero 01, primera sala, inicial | 576 | 59,64 | 16,65 | 49,98 | 14338 |
| Investigación Vivero 01, primera sala, repetición | 594 | 59,96 | 16,65 | 32,98 | 14298 |

Los intervalos de combate contienen de 1 a 3 enemigos vivos. Los descensos de ese número se produjeron mediante los controles y el daño normales. La integridad fue 100 en esas cuatro muestras; eso no equivale a invulnerabilidad: en la ejecución diagnóstica con pilas de asignación bajó a 90. No se midieron las cámaras posteriores ni el comportamiento intermitente de Fundición.

El inicio/acercamiento de una expedición Foundry registró **1501 frames / 24,99 segundos**, **60,06 FPS**, P95 16,65 ms, máximo 16,78 ms y mediana de **8176 bytes/frame**. El estado era Entry sin enemigos: se presenta como preparación/acercamiento, no como combate ni como expedición completada. Los segmentos Refugio registraron aproximadamente 59,7–59,9 FPS y 14248 bytes/frame.

La CPU/GPU del proceso no se mezcla con el contador Main Thread. En Vivero repetido se obtuvo una ventana aproximadamente alineada al combate usando UTC y un margen de 0,5 segundos en ambos extremos: **3 observaciones**, CPU **6,37 %** normalizada sobre ocho procesadores lógicos, GPU 3D mediana **11,14 %**, working set mediano **335220736 bytes**, memoria privada **509206528 bytes**. Es una muestra pequeña. La alineación Update/LateUpdate es aproximada; no ofrece atribución por frame. Las ventanas fijas de segundos 40–60 de las primeras capturas incluyen frames después de resolver combate y no se presentan como CPU de combate. En el acercamiento de expedición, esa ventana registró CPU 6,55 %, GPU 11,17 % y working set 347381760 bytes.

Hasta observar Refugio inicializado, las cinco ejecuciones sin captura de pilas tardaron **0,316–0,378 segundos** desde EnterCampaign. La disponibilidad de la actividad tardó **0,204–0,264 segundos** desde TryBegin. No son tiempos hasta estabilidad visual total, cargas frías demostradas ni mejoras respecto a los 4,13 segundos observados anteriormente en Editor con otras condiciones.

La mediana de asignaciones se repite, mientras los máximos alternan entre dos y tres intervalos de refresco. Hay una captura GDI de pantalla dentro de cada ejecución y muestreo WDDM externo; son perturbaciones posibles que deben distinguirse de un pico del juego. No se atribuye automáticamente un frame de 50 ms al GC. Las trazas separadas investigan los productores de asignaciones; sus tiempos perturbados no reemplazan estas referencias.

Estas primeras repeticiones son controles sin cambio de implementación, no un supuesto «después optimizado». La variación observada no demuestra mejora ni regresión. La reducción de aproximadamente 400 bytes por dibujo de tarjeta pertenece exclusivamente al microbenchmark ya documentado de la primera etapa y no se vuelve a contabilizar como resultado nuevo.

Resultados completos, fases y condiciones: `scenario-summary.json`, generado por `analyze-scenarios.py`, y las carpetas `foundry-before-01`, `foundry-repeat-01`, `vivero-before-01`, `vivero-repeat-01` y `expedition-before-01`.

## Atribución de asignaciones y GC

Se leyeron los archivos binarios con ProfilerDriver/RawFrameDataView del Editor y se resolvieron las pilas de GC.Alloc. Son datos del WindowsPlayer; el Editor solo los lee después de terminadas las capturas. El lector y sus resultados están fuera del repositorio: `ReadProfiler.cs`, `allocation-summary.json` y `allocation-stacks.tsv`/`cpu-markers.tsv` en cada carpeta de traza. La salida JSON de Unity no conservó los arrays del tipo dinámico del lector; los totales se contrastaron con la exportación TSV completa, que sí conserva las pilas y sus tamaños. No se interpreta un array ausente como ausencia de asignaciones.

| Contexto de asignación, traza de combate Fundición | Bytes | Porcentaje del total |
|---|---:|---:|
| H21Experience.OnGUI y sus llamadas | 1476200 | 53,44 % |
| ReadableHUD.OnGUI y sus llamadas | 892264 | 32,30 % |
| Inicialización IMGUI | 199824 | 7,23 % |
| H21Experience.LateUpdate | 59040 | 2,14 % |
| Simulación StageASession | 31230 | 1,13 % |
| Instrumento QA/entrada automatizada | 14488 | 0,52 % |
| Otros | 89440 | 3,24 % |

Total del hilo principal: **2762486 bytes / 39182 asignaciones / 182 frames** en la captura diagnóstica. No es la suma de todos los hilos. Dentro de ella, las pilas que pasan por H21ReadableCard.Draw suman **1050162 bytes**; las que además contienen GUIStyle suman **315664 bytes** y las que contienen GUIContent, **342452 bytes**. Son selecciones de pilas, no categorías adicionales para sumar a la tabla. Se observan constructores de estilos, contenidos de texto, listas y cadenas. Los snapshots de LateUpdate no son el productor dominante en este encuentro.

La traza de título contiene **1076824 bytes / 15735 asignaciones / 181 frames**: AlphaApplication.OnGUI y sus llamadas aportan 82,74 %; la inicialización IMGUI, 12,30 %. Se identifican CinematicTitleView.Main, GUIContent.Temp y concatenación de texto. El menú no se modifica en esta etapa.

Las colecciones responden a ese tráfico de asignaciones administradas, mayoritariamente de UI en los intervalos estudiados. La traza de Fundición registra **3 GC.Collect que suman 9,72 ms**, más 4,82 ms agregados de trabajo incremental; la de título registra **1 GC.Collect de 2,35 ms**, más 0,52 ms incremental. Son capturas con sobrecarga de pilas; no establecen la duración típica de pausas sin instrumentación ni prueban que cada pico de 50 ms de otra ejecución sea causado por GC. Hay esperas explícitas de presentación/VSync en ambas trazas.

## Cambio localizado y verificación

La optimización nueva afecta exclusivamente a `H21ReadableCard.cs`, el consumidor real observado en las pilas: reutiliza sus dos GUIStyle privados y los reconstruye al cambiar GUISkin o la escala de texto; los invalida en SubsystemRegistration. Se mantienen padding cero, color, tamaños de fuente 16/20 por escala, negrita del encabezado, wrap y richText. El contenido, las filas, sus alturas y los estados siguen calculándose con datos actuales. No se modifica gameplay ni el menú cinematográfico.

La comprobación de apariencia en OnGUI real pasó **6/6** combinaciones de dos skins y escalas 100/125/150 %. La primera tentativa detectó un ensamblado antiguo cargado en Editor, sin los campos nuevos: falló el instrumento por NullReference y no cuenta como prueba aprobada. Se forzó la recompilación, se verificaron los campos del tipo actualizado y se repitieron las comprobaciones correctamente. Pipeline perdió temporalmente su conexión durante esa recarga y volvió en el mismo Editor; no se abrió otra instancia.

Con el ensamblado actualizado pasaron **1/1** prueba PlayMode enfocada, **H21 40/40**, **H20 19/19** en Editor y **19/19 EditMode dirigidas** —18 de presentación y 1 de aislamiento del fixture—. XML y JSON: `focused-loan-updated`, `h21-after-gui`, `h20-after-gui`, `presentation-editmode` y `fixture-isolation`. El inventario actual conserva **784 EditMode**, sin añadir ni retirar pruebas; no se repite la batería completa ya aprobada. `final-build-test-proof.json` contrasta todas sus identidades con el XML anterior: cero ausentes y cero nuevas.

## Comparación posterior en el ejecutable

La construcción posterior finalizó con Succeeded, preservación correcta y **142,8143596 segundos** de BuildPipeline. No se usa la duración del build como mejora. Se construyó desde el Editor propio ya abierto, sin batchmode paralelo. Sus DLL solo difieren de la referencia en **NoSpark.H19Gameplay.dll** y **NoSpark.H21Presentation.dll**; todas las DLL restantes, incluidas las de paquetes, conservan sus hashes. No hubo cambios de fuente después de esta construcción: `after-source-hashes.json` y `final-build-test-proof.json`.

El Editor había escrito automáticamente SENTIS antes del segundo build; el constructor preservó ese estado de entrada. Después se comprobaron escenas/Assets sin trabajo pendiente y EditorBuildSettings con las mismas escenas, GUID y referencias que el disco; se cerró ese Editor y se restauró exclusivamente ProjectSettings.asset desde el respaldo autorizado. El SHA-256 final vuelve a **5728b45c49c6450861c0cc8ddae6fdc539cf0d7ad6a7b78cc5f0f2f34d3de032**, sin SENTIS en el archivo conservado. `configuration-restored.json` registra ambos hashes. Los fileID largos se exportaron como cadenas para evitar redondeos en el transporte JSON del CLI: `build-settings-memory-exact.json`.

Las primeras capturas posteriores mostraron un aviso del Firewall superpuesto. Se conservan `foundry-after-01/02`, `vivero-after-01/02` y `expedition-after-01`, pero se excluyen de la comparación limpia. No se concedió acceso de red ni se pulsó ningún botón: cuando se intentó cancelar, el aviso ya no estaba presente. Se repitieron los escenarios; las muestras externas posteriores no detectaron el aviso y se inspeccionaron las capturas correspondientes. Una captura y el muestreo periódico no equivalen a vídeo continuo ni a aprobación visual manual.

| Escenario | Mediana bytes/frame antes | Mediana bytes/frame después, dos repeticiones limpias | Alcance demostrado |
|---|---:|---:|---|
| Refugio de esos recorridos | 14248 | 13480 / 13480 | **768 bytes/frame menos; 5,39 %** |
| Combate Fundición, primera sala | 14322 / 14322 | 13554 / 13554 | **768 bytes/frame menos; 5,36 %** |
| Combate Vivero, primera sala | 14338 / 14298 | 13556 / 13570 | Aproximadamente **0,75 KB/frame menos; 5,3 %** considerando las medianas por ejecución |
| Acercamiento de expedición | 8176 | 8176, una repetición limpia | **Sin reducción demostrada** |

Fundición posterior contiene 592 frames Combat por repetición, con 1–3 enemigos vivos, y dio 60,06 FPS; Vivero contiene 594/581 frames y dio 59,96/60,06 FPS. Todos mantienen P95 16,65 ms. Los máximos posteriores fueron 16,72/16,80 ms en Fundición y 32,80/16,78 ms en Vivero. **No se atribuye la variación de FPS o máximos al cambio de estilos**: VSync, pocas repeticiones y perturbaciones externas limitan esa conclusión. La mejora que sí se sostiene es el menor tráfico de asignaciones con el mismo contenido, controles y calidad.

Como control adicional se volvió a ejecutar el binario original con las marcas UTC del recolector externo actual, sin revertir ningún archivo del proyecto. Fundición volvió a **14322 bytes/frame**, 588 frames Combat y 59,96 FPS: `foundry-before-02-utc`. Este retorno al valor original refuerza la atribución del ahorro a los estilos. La instrumentación de escenarios tiene dos guardas adicionales de arranque en el binario posterior; no cambia el bucle de entrada/medición de los intervalos normales.

| Ventana aproximadamente alineada al combate | CPU normalizada | GPU 3D mediana | Working set mediano | Memoria privada mediana | Observaciones externas |
|---|---:|---:|---:|---:|---:|
| Fundición, binario original, control UTC | 5,89 % | 11,08 % | 336834560 B | 510197760 B | 3 |
| Fundición posterior, repetición 3 | 6,44 % | 11,16 % | 334417920 B | 509001728 B | 3 |
| Fundición posterior, repetición 4 | 6,00 % | 11,28 % | 334745600 B | 508850176 B | 3 |
| Vivero original, repetición | 6,37 % | 11,14 % | 335220736 B | 509206528 B | 3 |
| Vivero posterior, repetición 3 | 6,23 % | 11,05 % | 335493120 B | 509853696 B | 2 |
| Vivero posterior, repetición 4 | 6,25 % | 11,21 % | 334868480 B | 509366272 B | 3 |

El acercamiento posterior limpio dio 60,06 FPS, P95 16,65 ms, máximo 16,86 ms, CPU 6,99 %, GPU 11,22 %, working set 338661376 B y privada 510484480 B, con ocho observaciones externas. En la tabla, CPU/GPU proceden del proceso, no del host Editor. El tamaño reducido de las ventanas y la variabilidad impiden declarar una mejora de CPU, GPU o RAM. Tampoco se demuestra una reducción de colecciones: Fundición registró 72 por ejecución original frente a 73 en ambas posteriores limpias; Vivero 72/71 frente a 72/73. Esos totales incluyen todo el recorrido y arranque, no solo los frames Combat; no son medidas de duración de pausas.

Las entradas posteriores al Refugio de los recorridos limpios tardaron aproximadamente 0,317–0,364 s; el control original UTC tardó 0,541 s. Las actividades posteriores estuvieron listas en 0,225–0,241 s. No se demuestra aceleración de cargas con este cambio ni se mezclan esos tiempos con el Editor.

Evidencias seleccionadas: `foundry-after-03/04`, `vivero-after-03/04`, `expedition-after-02`, `foundry-before-02-utc`, `final-native-comparison.json` y `final-comparison.py`. Todos los recorridos positivos terminaron con código 0 y hashes de partida real intactos. La prueba negativa `invalid-scenario` terminó con **código 2 esperado**, sin ejecutar comandos de escenario ni cambiar la partida; valida que una solicitud diagnóstica inválida no use el guardado real como sustituto de un fixture fallido.

## ComputeBuffer

La búsqueda no encuentra construcciones de ComputeBuffer ni GraphicsBuffer en los scripts de Assets. El paquete existente **2D Animation 15.1.0** tiene un origen concreto: `Runtime/BatchedDeformation/GpuDeformationSystem.cs` crea `s_FallbackBuffer` en un RuntimeInitializeOnLoadMethod AfterSceneLoad al arrancar, incluso sin un SpriteSkin activo; reutiliza el buffer si ya existe. La liberación aparece en Cleanup, a través de DeformationManager.OnDisable.

Una captura separada habilitó las pilas antes de cargar la primera escena: `startup-buffer/allocations.raw`. Se registraron asignaciones en **GpuDeformationSystem.CreateFallbackBuffer**; `compute-buffer-stacks.tsv` conserva las pilas. El diagnóstico de salida lee ese campo sin modificarlo y lo encuentra válido, con count 64 y stride 64: **4096 bytes de datos**, sin contar otros costes del recurso. La advertencia de liberación por GC se reproduce al cerrar los Players. Esto localiza la creación del recurso y señala el ciclo de limpieza del paquete como causa principal a investigar; el texto genérico del aviso no incluye identidad del objeto y no permite descartar otro buffer sin liberar.

No se ha corregido ni ocultado la advertencia. No se modifica el paquete, no se añade una liberación por reflexión y no se fuerza un GC para silenciarla. No hay evidencia de crecimiento de ese buffer por frame ni de que explique los picos de combate. El resumen `MemoryLeaks` de PlayerConnection al salir tampoco se equipara automáticamente a una fuga creciente durante una partida. La corrección de ciclo de vida del paquete queda pendiente de una intervención específica autorizada.

## Archivos de esta etapa

- `Assets/NoSpark/H19Gameplay/Runtime/H19DevelopmentCapture.cs`: escenarios QA y telemetría optativos de Development.
- `Assets/NoSpark/H19Gameplay/Runtime/NoSpark.H19Gameplay.asmdef`: referencias a H21 e Input System necesarias para los escenarios diagnósticos.
- `Assets/NoSpark/H21Presentation/Runtime/H21ReadableCard.cs`: caché de estilos del consumidor real medido.
- Este informe nuevo. Los cuatro archivos de la primera etapa se conservan.

## Validación y pendientes

La batería completa anterior de **784/784 EditMode** no se repitió. En esta etapa sí se ejecutaron las **19 EditMode dirigidas**, la prueba enfocada, H20/H21 completas y las comprobaciones de skins indicadas. Las construcciones Development terminaron correctamente y no hay errores C# del proyecto; los fallos iniciales de los instrumentos de lectura/sondeo quedaron corregidos y no se presentan como pruebas verdes del juego.

La comprobación final de **4454 archivos** frente a la línea base anterior a la primera etapa encuentra únicamente los **siete archivos fuente/ensamblado** de ambas etapas; no hay archivos ausentes. Los **146 archivos ajenos** del inventario conservan sus hashes, y no hay diferencias nuevas en Packages, ProjectSettings, URP ni .meta. No desapareció ninguna entrada del estado Git inicial. Se mantienen también los cambios locales anteriores ajenos a esta optimización; no se restauraron contra Git. `final-integrity.json` conserva la comparación.

Índice vacío, rama y HEAD sin cambios. `git diff --check` de los siete archivos intervenidos pasa; no se corrigen espacios ni cambios ajenos. El Editor propio y los Players se cerraron normalmente; Unity Hub permanece abierto. No hubo limpieza, instalaciones, commit, push ni merge. El informe anterior y sus cuatro modificaciones se conservaron; esta etapa añade tres archivos modificados ya existentes y este documento.

Pendientes: pruebas de estrés y sesiones prolongadas, habitaciones/guardianes posteriores, cámaras específicas de Fundición, expediciones completas, GPU en milisegundos/overdraw y trazas de los picos normales sin pilas de asignación. Investigar después GUIContent/listas/cadenas y HUD con el mismo criterio medido, sin migraciones de UI o cambios de arquitectura implícitos. Los resultados actuales justifican conservar únicamente la caché pequeña implementada. La validación manual del director sigue abierta.
