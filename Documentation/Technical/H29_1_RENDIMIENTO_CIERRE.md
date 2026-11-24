# H29.1 — Verificación final acotada de rendimiento

Fecha: 10 de noviembre de 2026. Proyecto `D:/Unity/NO SPARK IS YOURS`.
Rama `desarrollo/h29-1-estabilizacion-20261109`, HEAD `4865089c0ef0de51290e2c5f187d747d319286c8`.

## Alcance y método

Continuación de `H29_1_RENDIMIENTO.md` y `H29_1_RENDIMIENTO_ETAPA2.md`. Se conserva su trabajo. El GDD v1.1 fija 60 FPS y 640×360 lógico, con equipo de referencia todavía sin definir; no se inventa un presupuesto de carga ni se cambia gameplay para alcanzarlo.

Equipo comprobado: Ryzen 5 2500U, 4 núcleos/8 procesadores lógicos, Vega 8 integrada, controlador 31.0.21924.61, unos 15 GiB de RAM, Windows 10 Pro 19045. Player Development Unity 6000.5.5f1, DX11, ventana 1280×720, VSync 1 y targetFrameRate -1; Editor cerrado durante todas las capturas nativas. No es una certificación sobre un PC mínimo oficial. No se fijaron frecuencias ni temperatura: existe variabilidad del sistema.

Evidencia externa: `D:/Unity/H29.1-fase2-evidence/rendimiento-cierre-20261110-183418`. Cada ejecución conserva `frames.json`, `player.log`, `process.json`, imagen y hashes/copias de la partida real. El censo de objetos una vez por segundo y los contadores externos tienen coste; no se presentan estas mediciones como libres de instrumentación.

Se amplió únicamente `Assets/NoSpark/H19Gameplay/Runtime/H19DevelopmentCapture.cs`, bajo `DEVELOPMENT_BUILD && !UNITY_EDITOR`, optativo por argumentos: checkpoints H19 existentes para Campana, Quietud y expedición, seis ciclos alternos Fundición/Vivero, contador de proyectiles reales, colecciones GC, finalización/capacidad y traza CPU corta. La reflexión solo lee la lista existente de proyectiles. El buffer pasó de 16000 a 60000 frames para evitar truncar la sesión; es memoria diagnóstica reservada al iniciar, no una mejora del juego.

No se añadieron enemigos, daño directo, invulnerabilidad, teletransporte ni recompensas. La entrada sintética usa Input System para mover, apuntar, disparar y esquivar. Los guardianes se alcanzan reanudando un checkpoint válido y caminando a la salida. La sesión larga retira las actividades sin recompensa y carga menú/Refugio por sus comandos reales. Esto comprueba ejecución automatizada, no habilidad humana, una campaña completa ni todas las fases de cada guardián.

## Capturas y límites de validez

Cinco escenarios terminaron con `completed=true`, sin saturar el buffer, código 0, sin errores registrados por H19 y con las partidas reales intactas; uno de ellos corresponde a la traza separada. La primera ejecución `campana-normal` quedó incompleta y se excluye: su imagen mostraba VS Code, y se cerró normalmente. Se mejoró el recolector externo para verificar y solicitar foco sin cambiar preferencias ni reglas de firewall.

Las capturas `campana-clean-01`, `quietud-clean-01`, `expedition-clean-01` y `campana-cpu` tienen foco verificado en todas las muestras externas posteriores al arranque, sin alerta de firewall. **La sesión `endurance-clean-01` perdió foco durante parte de los ciclos 2–5**: el nombre de carpeta no certifica limpieza. El combate de los ciclos 0–2 conservó el foco muestreado; los ciclos 3–5 quedan excluidos del comparativo de fluidez/CPU/GPU. Toda esa sesión sigue siendo evidencia de ejecución, guardados, memoria y recuentos, con esta limitación explícita. No se atribuye la pérdida de foco al juego sin prueba.

Las ventanas estables excluyen 2 s iniciales y 0,5 s finales de cada segmento y exigen fase Combat con enemigos vivos. Los tiempos de carga y los frames fuera de combate se informan separadamente; la partida despejada no cuenta como combate sostenido.

| Escenario | Frames Combat estables | FPS medios | P99 ms | Máximo ms | Frames >25 ms |
|---|---:|---:|---:|---:|---:|
| Campana | 5834 | 59,84 | 16,67 | 49,94 | 17 |
| Quietud | 5847 | 59,98 | 16,65 | 66,08 | 5 |
| Fundición, ciclo 0 | 513 | 60,06 | 16,65 | 16,65 | 0 |
| Vivero, ciclo 1 | 520 | 60,06 | 16,65 | 16,68 | 0 |
| Fundición, ciclo 2 | 531 | 60,06 | 16,65 | 16,79 | 0 |

Campana y Quietud aportan unos 100 s reales de combate cada uno, con máximos de cuatro y tres proyectiles activos simultáneos respectivamente (suma de aliados y hostiles). Quietud recibe y causa daño; no se certifican todas sus fases. La expedición de sala 8 se resolvió por disparos en **3,81 s**: dos enemigos vivos observados como máximo y cinco proyectiles; solo quedan 93 frames estables tras el calentamiento. Su media de 58,81 FPS y P99 de 32,74 ms tienen cobertura demasiado breve para juzgar combate sostenido.

La sesión larga duró **459,7 s (7 min 40 s)**: seis actividades de 60 s, seis retiradas, seis regresos al título y seis entradas al Refugio. Acumuló **65,42 s reales de combate**, con hasta tres enemigos y siete proyectiles simultáneos; el resto fue interfaz, sala despejada y transiciones. No equivale a siete minutos de combate continuo ni a una prueba de varias horas. Los tres últimos combates dieron 60,06/59,83/59,50 FPS, pero se excluyen del comparativo limpio por el foco. No se ha ejercitado una carga extrema de decenas de enemigos: falta un presupuesto oficial de máximos.

CPU del proceso normalizada sobre ocho procesadores lógicos, muestras posteriores a 30 s: Campana mediana 6,52 %, Quietud 7,02 %. GPU 3D WDDM: 11,29 % y 13,74 %. Hay 33 observaciones por escenario; no son medidas de tiempo GPU por frame ni análisis de overdraw. En esos dos escenarios el working set mediano fue aproximadamente 325,34/327,80 MiB. Las muestras de expedición posteriores a 30 s corresponden principalmente al panel de recompensa, y no se etiquetan como CPU/GPU de combate.

## Memoria, continuidad y cargas

En los seis retornos estables al Refugio, las muestras repiten **127 Transform, nueve AudioSource y un AudioListener**. El censo cuenta componentes de objetos activos, no garantiza que cada AudioSource esté reproduciendo ni mide voces simultáneas. No hay acumulación de estos objetos entre ciclos.

| Retorno | Memoria Unity mediana, bytes | Administrada mediana, bytes | Working set mediano, bytes | Privada mediana, bytes |
|---|---:|---:|---:|---:|
| 0 | 189842753 | 9408512 | 344727552 | 515383296 |
| 1 | 189951122 | 9437184 | 345550848 | 516042752 |
| 2 | 189892282 | 9433088 | 346390528 | 516251648 |
| 3 | 190040226 | 9609216 | 346894336 | 516399104 |
| 4 | 189940713 | 9580544 | 347000832 | 516374528 |
| 5 | 189999965 | 9469952 | 347160576 | 516444160 |

Se alinearon los censos UTC usando el número de frames de la primera muestra H19 y el frame correspondiente del capturador; se descartaron bordes de cada retorno. Las muestras externas por retorno son solo 2–3. La memoria privada aumenta unos 1,01 MiB y el working set 2,32 MiB entre retornos 0 y 5; la memoria Unity y la administrada oscilan. **No se demuestra una fuga creciente** ni se demuestra ausencia de fugas en sesiones de horas. No se forzaron GC para obtener buenos resultados.

Entrada inicial al Refugio: 0,322–0,354 s en estas capturas. En los ciclos: actividad lista 0,104–0,256 s, título listo 0,120–0,184 s y Refugio listo 0,110–0,115 s. Son disponibilidad de estados, no primer frame visual completo ni cargas en frío. Los frames de entrada inicial al mundo llegan a **400–433 ms**, separados del combate. El primer delta de arranque de unos 3,1 s incluye inicialización previa al origen del diagnóstico y no se mezcla con la fluidez estable. La continuidad audiovisual y la percepción de esos cambios de escena requieren la validación manual del director.

## Picos y HUD

En las ventanas estables hay 17 picos >25 ms de Campana y cinco de Quietud. El contador de colecciones cambia junto a uno de los de Campana y ninguno de Quietud; considerando ±1 frame y todo el combate, también predominan picos sin colección cercana. Esto impide atribuirlos todos al GC. El contador Main Thread incluye esperas de presentación/VSync; no representa CPU activa.

La traza separada `campana-cpu/allocations.raw`, sin pilas de asignación, contiene 601 frames, incluidos bordes parciales. `ReadableHUD.OnGUI` consume **0,505 ms/frame de media**, P99 **1,011 ms** y máximo **4,050 ms**, contando sus llamadas de GUI de ese frame. Sus asignaciones suman 2668800 bytes, unos **4441 bytes/frame**, aproximadamente el 24,46 % de los bytes de la traza. Entre las otras fuentes aparecen `OperationDirector.OnGUI`, inicialización IMGUI y H21 LateUpdate. La traza sin pilas identifica esos consumidores, pero no atribuye cada byte a un constructor concreto; las pilas de la etapa anterior y el código muestran los estilos, contenido y cadenas restantes.

Hay once llamadas `GC.Collect`, con 32,879 ms acumulados en la traza y máximo acumulado por frame de **7,113 ms**; el marcador incremental llega a **9,833 ms** por frame. **Son tiempos inclusivos y pueden solaparse: no se suman para afirmar una pausa neta.** La suma auxiliar `gcMs` de `cpu-summary.json` tampoco es una pausa neta. No se extrapolan estos tiempos perfilados a la captura limpia.

El único PlayerLoop de la traza superior a 25 ms dura **36,809 ms**, con **25,076 ms en WaitForTargetFPS**, HUD 1,105 ms y marcador incremental de unos 0,0025 ms. La espera domina ese caso; esto acota una muestra, **no identifica la causa de cada pico limpio de 50–66 ms**. La espera media es 10,89 ms. No se ha demostrado una saturación sostenida del HUD ni una ganancia reproducible que compense ampliar esta etapa.

Las asignaciones medianas de Fundición se repiten en 13514 bytes/frame y las de Vivero en 13530 entre ciclos; el Refugio conserva exactamente 13480. Las capturas posteriores de la etapa anterior daban aproximadamente 13554 y 13556–13570 en esos combates. Las pequeñas diferencias de ventana/estado no acreditan otra mejora. Se conserva la caché anterior, pero **no se ha aplicado una optimización nueva de HUD ni se declara una mejora nueva de FPS, memoria o pausas**. Siguen existiendo creación de GUIStyle compacto, GUIContent y cadenas en `ReadableHUD`/IMGUI; no se cambian por una mejora insignificante o inferida del código.

## Advertencia ComputeBuffer

No se toca 2D Animation, Packages ni URP, no se suprime el aviso y no se libera por reflexión un recurso interno. La etapa anterior capturó la pila `GpuDeformationSystem.CreateFallbackBuffer` del paquete 2D Animation 15.1.0. El campo fallback leído al final sigue válido con count 64 y stride 64: 4096 bytes de datos. El aviso de liberación por GarbageCollector vuelve a aparecer al cerrar los Players.

Riesgo: el ciclo de vida del recurso del paquete no está cerrado de forma explícita en estos recorridos; el aviso genérico no identifica por sí solo todos los buffers existentes. Las seis vueltas de escena no muestran crecimiento correspondiente de memoria Unity ni duplicación de objetos, y no hay evidencia que vincule ese fallback con los picos de combate. No se certifica ausencia de otra fuga ni se considera corregido el aviso. Se conserva la investigación previa y este caso para una intervención específica autorizada si la evidencia futura lo exige.

## Regresión y protección

Build Development: `Succeeded`, código Unity 0, BuildPipeline 99,447 s; el arranque/importación fue más largo. El recibo registra `configurationUnchanged=true` y `temporaryProjectSettingsRestored=true`. No hay errores C# del proyecto en el build; sí advertencias de APIs obsoletas preexistentes.

Comparación de las 196 DLL administradas con el build anterior: **solo cambia NoSpark.H19Gameplay.dll**. Core, HUD, gameplay H01–H29.1 y paquetes compilados son idénticos. Las regresiones nuevas son cinco capturas completas (una perfilada), seis ciclos internos y **8/8 EditMode dirigidas**: siete `LateFixturesRoundTripThroughCanonicalWriter` (0,831 s) y una `IsolatedScopeRestoresBothStoreOverrides` (0,344 s), con XML nativos `canonical-fixtures.xml` y `fixture-isolation.xml`. Se ejecutaron en el Editor abierto para leer el Profiler; no se lanzó batch con el Editor abierto. El inventario actual descubre exactamente **784 pruebas, sin casos añadidos ni ausentes** frente al XML completo anterior. La ejecución incompleta se conserva y se excluye.

La comparación SHA-256 de los **4448 archivos** de la línea base de esta fase encuentra un único cambio existente: `H19DevelopmentCapture.cs`. La comparación con los **4454 archivos** originales de la optimización conserva únicamente los siete archivos fuente/asmdef ya documentados entre etapas, sin ausencias. Los **146 archivos ajenos protegidos** coinciden; Packages, ProjectSettings, URP y .meta no tienen diferencias nuevas. Las partidas reales siguen intactas también después de las pruebas de fixtures. `final-integrity.json` conserva el detalle.

Al cerrar el Editor propio, Unity había añadido automáticamente SENTIS al campo de defines de Standalone. Se comprobó que era la única diferencia respecto al respaldo canónico y, con la autorización anterior, se restituyó **solo** `ProjectSettings/ProjectSettings.asset` después de verificar el hash del respaldo. El resultado exacto es `5728b45c49c6450861c0cc8ddae6fdc539cf0d7ad6a7b78cc5f0f2f34d3de032`; no se conserva SENTIS. `EditorBuildSettings.asset` conserva `c44185aa1ac8afa301667632fd9ba8e695925cb1e6a98850e52069be09462fd7` y sus escenas/configuraciones de memoria coincidían con disco, incluidos los fileID como cadenas exactas. La variante automática, el diff y la verificación permanecen externos.

No había escenas, prefab stage ni assets persistentes pendientes al cerrar; no se guardó ni descartó trabajo. Editor y Players cerrados normalmente; Unity Hub permanece abierto. Rama/HEAD sin cambios, índice vacío y sin desapariciones del estado Git previo. `git diff --check` del capturador pasa; no se corrigen las incidencias de espacios ajenas ya documentadas. La generación MkDocs de este informe se verifica fuera del repositorio.

No se repitieron las baterías completas: la referencia anterior conserva 784/784 EditMode (769 originales más 15 del constructor), H20 19/19 y H21 40/40. No se presentan como ejecutadas otra vez. El cambio nuevo es diagnóstico Development; no cambia el ejecutable de distribución ni el código compilado en el Editor. La validación manual H29.1 y la intermitencia de la cámara de Fundición siguen pendientes.

## Recomendación

**Rendimiento aceptable para continuar H30 en el equipo y las cargas medidas; no se ha demostrado un bloqueo de rendimiento que exija otra optimización ahora.** Se recomienda cerrar esta fase acotada conservando la caché anterior y sin introducir más cambios de HUD por ahorros pequeños.

Persisten picos aislados de hasta 66 ms sin atribución completa, el aviso ComputeBuffer del paquete y frames largos de carga. Sus riesgos quedan registrados; no se presentan como resueltos. Antes de una aceptación de rendimiento global deben definirse el equipo de referencia y los presupuestos de amenazas, revisar las transiciones en interacción humana y cubrir cargas mayores/fases posteriores si ese presupuesto las exige. La pérdida de foco limita el comparativo de la sesión larga, y siete minutos no certifican estabilidad durante horas. No se declara H29.1 integralmente aprobado: las comprobaciones manuales, audiovisuales y la intermitencia de Fundición siguen a cargo del director.

Archivos de esta fase: el capturador Development existente y este informe. Scripts de captura/análisis, perfiles, logs, trazas y copias de seguridad permanecen fuera del repositorio. Sin limpieza, instalaciones, commit, push ni merge.
