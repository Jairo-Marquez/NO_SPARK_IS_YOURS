# H29.1 — Limpieza técnica y estabilización

Fecha: 10 de noviembre de 2026. Rama: `desarrollo/h29-1-estabilizacion-20261109`. HEAD conservado: `4865089c0ef0de51290e2c5f187d747d319286c8`. Sin commit, push, merge ni cambios preparados.

Estado: correcciones y limpieza implementadas; última regresión automatizada aprobada. La intermitencia de Fundición permanece documentada y sin causa completa aislada. Esta auditoría no concede aprobación integral ni sustituye la validación manual del director.

## Autoridad y alcance

El GDD v1.1 sigue siendo la autoridad. Se conservan H01–H29.1, el menú cinematográfico, las dependencias de A/B1, los GUID existentes y el trabajo local ajeno. No se modifican paquetes, URP ni escenas funcionales para conseguir pruebas verdes. No se retiran ni deshabilitan pruebas.

Un asset sin referencias GUID no se considera automáticamente innecesario. Se revisan también rutas, carga dinámica, tipos C#, registros automáticos, herramientas Editor y ensamblados.

La evidencia completa queda fuera del repositorio:

`D:/Unity/H29.1-fase2-evidence/limpieza-estabilizacion-20261109`

## Causas raíz y correcciones

| Área | Causa comprobada | Corrección |
|---|---|---|
| Carga de escenas EditMode | Los enumeradores anidados podían continuar antes de terminar AsyncOperation; aparecían sesiones/referencias nulas | Diez helpers esperan explícitamente operation.isDone y comprueban la operación real |
| Entrada de teclado | El scheduler Editor consumía eventos antes del update del jugador; foco/dispositivos ajenos interferían | KeyboardInputScope alimenta el teclado virtual en updates reales y limita únicamente las acciones runtime del fixture; restaura settings/dispositivos y desuscribe listeners |
| Tiempo y física | WaitForFixedUpdate/WaitForSecondsRealtime no garantizaban el avance esperado en corutinas EditMode | EditModeSteps espera Time.fixedTime o tiempo real; se conservan duraciones y aserciones del gameplay |
| Fixture legado H10 | Serializar el modelo moderno como schema 1 introducía h21Attempt y contradecía el contrato de migración | DTO legado explícito sin ese miembro; se mantienen las comprobaciones de identidad, economía y préstamos |
| Reacciones B1 | Un segundo contacto de la misma ejecución reintroducía el estado detonante después de reaccionar | Se conserva daño base y se suprime el estado detonante; una nueva ejecución vuelve a poder reaccionar |
| Derrota y guardado H08 | Tras fallar una escritura, Resume podía reactivar el intento derrotado retenido para rollback | Resume rechaza ese estado hasta guardar la derrota; el test verifica identidad y contenido del intento y archivo sin alteración |
| Runner | Invocar Unity GUI directamente no esperaba de manera fiable su salida | Start-Process conserva el handle, espera al proceso y recoge ExitCode antes de interpretar XML |
| Repintado PlayMode | Seis pruebas batch agotaban la espera de OnGUI Repaint real | Verificación en Editor con Game View real; sin aumentar timeouts, simular repintados ni cambiar producción |
| Cuarto pulso de Brasa | Los contadores float de fase y pulso divergían: con pasos de 1/195 s, entre otras subdivisiones, terminaba la fase activa con solo tres pulsos | Contadores internos double, manteniendo Remaining como float público y los tiempos del GDD, página 10; regresión con pasos de 1/30 a 1/600 s |

El soporte compartido es exclusivo de Editor: `Assets/NoSpark/Tests/Editor/NoSpark.TestSupport.asmdef`, con seis consumidores explícitos H08/H09/H10/H12/H13/H18. No incorpora otro sistema de sesiones ni modifica el asset de Input Settings.

Los tres cambios de runtime de esta intervención están en StageASession.Reactions.cs, OperationDirector.cs y EnvironmentalDevice.cs. Las reglas de suspensión H25 y las implementaciones H21–H29 y del menú permanecen conservadas.

## Auditoría de limpieza

El inventario inicial examinó 2016 assets, 3548 archivos de texto y 85 ensamblados: cero GUID duplicados, 43 grupos de contenido idéntico. Estos grupos suman solo 60136 bytes teóricos de duplicación; no constituyen ahorro realizado ni justifican cambiar sus GUID o contratos de carga.

El inventario final, sin el bootstrap temporal de una prueba en curso, registra 2017 assets, 3552 archivos de texto y 86 ensamblados, sin GUID duplicados y con los mismos 43 grupos de contenido idéntico. El incremento neto de un asset corresponde a retirar dos assets y añadir tres archivos del soporte Editor compartido. No se presenta como reducción neta del tamaño del repositorio.

Herramienta reproducible de solo lectura, con salida obligatoria fuera del repositorio:

```powershell
python Tools/audit/audit-assets.py D:/Unity/H29.1-fase2-evidence/limpieza-estabilizacion-20261109/inventario-final
```

### A y B1 se conservan

- Core tiene 78 ensamblados consumidores directos o indirectos en el inventario inicial. StageASession aparece en 101 archivos C#, StageHUD en 4 y RoomLayout en 36.
- StageA contiene 17 assets con 13 consumidores GUID externos. Sus prefabs y recursos siguen utilizados desde desarrollos posteriores.
- StageB contiene 21 assets con 45 consumidores GUID externos. TrialScenario sigue implementando ComparisonScenario y alimenta perfiles Operation/Vivero.
- ViveroVS1 alimenta Alpha/Beta; Alpha alimenta Beta; Beta aporta el estado económico utilizado por Operation/H11. Se mantienen escenas, herramientas, ensamblados y pruebas.

Una retirada futura requeriría migrar perfiles serializados, extraer componentes compartidos conservando contratos y certificar carga, inventario, formas, reacciones, economía y recorridos con sus suites. Esa migración no se ha realizado.

### Retirada demostrada

Los candidatos quedaron registrados antes de su retirada. Se comprobaron referencias GUID, rutas, tipos, escenas, prefabs y ensamblados, así como carga dinámica y generación del bootstrap por el Test Framework. La retirada se hizo con Unity cerrado, con copia externa y verificación SHA-256.

| Elemento | Justificación y resultado |
|---|---|
| Assets/SCRIPTS/XD.cs y su .meta | MonoBehaviour vacío sin consumidores; par retirado |
| Assets/SCRIPTS y su .meta | Carpeta vacía después de retirar XD; retirada con su propio meta |
| Assets/InitTestScenef8096d38-55a0-4abb-aa39-ac65bb525f80.unity y su .meta | Bootstrap residual ignorado por Git, sin consumidores; Unity genera otro nombre con Guid.NewGuid; par retirado |
| Assets/Scenes/SampleScene.unity | Se conserva: ProjectSettings.asset lo referencia como templateDefaultScene |
| Recursos con contenido idéntico | Se conservan: incluyen Resources, variantes y recursos protegidos H21–H29 con contratos propios |

Total retirado: cinco archivos y una carpeta vacía, 6638 bytes. Tres archivos eran versionados y coincidían con HEAD; la escena residual y su meta estaban ignorados. Las copias están en retirados y el manifiesto en retirada-manifest.json. No se borraron metas por separado. No se afirma mejora de FPS ni reducción del build: no se midieron.

## Evidencia de pruebas

La auditoría inicial produjo 722/768: 45 fallos históricos más el fallo H08 CellModule. Tras las correcciones, la primera regresión produjo 763/768; los cinco casos restantes exponían problemas posteriores de teclado o temporización. El grupo dirigido definitivo pasó 7/7. La siguiente batería completa pasó 768/768, con las mismas 768 identidades del XML inicial y los 46 fallos resueltos.

XML de esa batería completa:

`C:/Users/jairi/AppData/Local/NoSparkCodex/TestResults/EditMode/20261110-002948-df72b6433bea416b8b125b6887dddf68.xml`

Log del mismo nombre con extensión .log: cero errores de compilación C#. XML y log completos analizados; resumen y hashes en editmode-final.json.

La regresión batch PlayMode produjo 53/59: H20 17/19 y H21 36/40. Los seis fallos esperaban repintado real:

- H20: CorruptTitleProfileKeepsItsRealEntryButtonDisabled y NativeTitleFocusDecoratesTheActuallyFocusedControl.
- H21: CampaignPresentationTracksActualObjectiveAndExtraction, InputSystemNavigationSelectsActualActivityControl, InputSystemSubmitAppliesActualCampaignOfferOnce y LoanPresentationUsesOneActiveAudioHostAndRealCastFacts.

XML y log batch:

`C:/Users/jairi/AppData/Local/NoSparkCodex/TestResults/PlayMode/20261110-003637-c4feea636b47415bace9599bb2e7213f.xml`

Unity devolvió código 2 y el runner rechazó correctamente el resultado. Los intentos previos sin XML, con cero casos o con errores también se consideran fallidos/inconclusos, nunca aprobados.

En la reanudación se reutilizó la única instancia disponible del proyecto, se comprobó fin de compilación y se enfocó Game View. La prueba individual de foco pasó 1/1, H20 completo 19/19 y la prueba individual del préstamo 1/1. Los XML originales se escribieron mediante el callback ResultsSavingCallbacks del Test Framework, registrado temporalmente en memoria. No se fabricaron resultados a partir de un resumen.

La primera suite GUI H21 produjo 39/40. Los cuatro casos de repintado pasaron, pero FoundryFourRealPulsesAllowTheResearchCommit agotó la espera del mecanismo. La investigación detectó además un defecto de precisión independiente: la regresión nueva EmberKeepsAllFourPulsesAcrossPlayerFrameRates devolvía tres pulsos a 195 fps antes del arreglo. Su XML original está en ember-before.xml. Después del arreglo, las reglas H06 pasan 10/10 y Fundición individual pasa 1/1; sin embargo, H21 completo sigue 39/40. No se considera demostrado que el defecto de precisión causara este fallo de integración: la simulación de StageASession usa FixedUpdate. Se registra el estado real durante otra ejecución para aislar la causa pendiente.

Tras el fallo posterior al arreglo, otras dos ejecuciones completas de H21 pasaron 40/40 (h21-diagnostic-gui.xml y h21-observed-gui.xml), y la secuencia dirigida FailedReward/Foundry/FourGrids pasó 3/3. El observador temporal, retirado después, registró avance normal de física, sin pausa, panel ni kit roto durante Fundición en la última ejecución. No reprodujo el bloqueo; por ello, la causa completa de esa intermitencia permanece sin aislar. Los pases no borran los fallos anteriores del informe ni justifican afirmar que la precisión explicaba todos ellos.

La regresión añade una prueba: la batería completa tiene 769 casos. La repetición final sin TestFilter mediante Tools/ci/run-unity-tests.ps1, con Unity 6000.5.5f1 y el Editor GUI cerrado, pasó 769/769: cero fallidos, omitidos e inconclusos; Unity y runner devolvieron código 0. Las 768 identidades originales permanecen presentes, los 46 fallos iniciales están aprobados y el único caso nuevo es la regresión del ciclo de Brasa.

| Verificación final | Resultado | Evidencia |
|---|---|---|
| EditMode completo, runner batch sin filtro | 769/769 | 20261110-115316-f586e704a53d41ed89be17d19716e724.xml y .log |
| H20 PlayMode, Editor con Game View | 19/19 | h20-final-gui.xml |
| H21 PlayMode, Editor con Game View | 40/40 en las dos últimas suites | h21-diagnostic-gui.xml y h21-observed-gui.xml |
| H06 dirigido después del arreglo | 10/10 | ember-after.xml |
| Fundición individual después del arreglo | 1/1 | foundry-after-gui.xml |
| Secuencia FailedReward/Foundry/FourGrids | 3/3 | h21-foundry-sequence.xml |
| Compilación del log EditMode completo | 0 errores C#; 112 líneas distintas de advertencias CS0618 | Log completo de la batería final |

El XML y log EditMode finales están en C:/Users/jairi/AppData/Local/NoSparkCodex/TestResults/EditMode. Los XML GUI, el log completo gui-full.log, hashes y comparación de casos están en el directorio externo de evidencia. Los resúmenes reproducibles son editmode-revalidacion-final.json, playmode-final.json y ejecuciones.json. No se ha ejecutado toda la batería PlayMode del proyecto: el alcance PlayMode son H20/H21, 59 casos.

La invocación directa del script encontró la política de ejecución de PowerShell de la sesión y no llegó a iniciar Unity. Se invocó mediante powershell.exe -NoProfile -ExecutionPolicy Bypass -File, limitado a ese proceso; no se cambió ninguna política persistente. El runner completó después su ejecución real.

La prueba de precisión varía la subdivisión temporal de EnvironmentalCycle.Tick; no demuestra que el framerate de renderizado cambie el paso físico del proyecto. StageASession llama ese ciclo desde FixedUpdate. No se alteró fixedDeltaTime ni la configuración de física.

## Integridad y límites

La rama y HEAD permanecen intactos y el índice vacío. El respaldo 7ff2d9e sigue siendo ancestro. Los archivos de esta intervención pasan git diff --check; el diff global conserva 680 avisos preexistentes de espacios en 136 metas ajenos, que no se corrigen.

La apertura de Unity volvió a introducir SENTIS_ANALYTICS_ENABLED en ProjectSettings.asset. Tras autorización de cierre, se comprobó que no había assets del proyecto sucios, escena sucia ni prefab abierto. EditorBuildSettings en memoria se serializó exclusivamente a una copia externa y no mostró diferencias reales con el disco. Se desregistraron los callbacks propios y Unity cerró de manera graceful, sin guardar.

Se verificó y restauró únicamente ProjectSettings.asset desde la copia autorizada. SHA-256 antes de restaurar: a6eba6d90d67f8462828c78bf756601eb43a5e84cdda53a8f23dcfcaa254ae21. SHA-256 del respaldo, restaurado y comprobado otra vez después del batch: 5728b45c49c6450861c0cc8ddae6fdc539cf0d7ad6a7b78cc5f0f2f34d3de032. Los otros 155 archivos permanecieron idénticos durante esa restauración. EditorBuildSettings conserva c44185aa1ac8afa301667632fd9ba8e695925cb1e6a98850e52069be09462fd7. No se modificaron paquetes ni preferencias para ocultar el comportamiento automático.

La comprobación final de los 146 archivos ajenos dio cero diferencias. De los 156 archivos del inventario inicial, 155 conservan exactamente su SHA-256 y el runner es la única modificación intencional; su versión original también está respaldada y coincide byte por byte con el hash inicial. Evidencia: integridad-final.json, restauracion-final.json y baseline.json.

HEAD sigue en 4865089c0ef0de51290e2c5f187d747d319286c8, la rama de respaldo sigue en 7ff2d9e9e1bddf6ecc1656c3fb01d6b2f6b39348 y origin/main en 1e8d2b0bbb881ecde9e0b0a4eb347fea48cd8ddd. No se realizaron operaciones de publicación.

Riesgos pendientes: la ejecución batch no certifica pruebas que necesitan Game View; los cambios de runtime requieren atención en regresión; una auditoría estática no prueba ausencia absoluta de carga dinámica. La validación manual completa de gameplay, presentación y audio sigue correspondiendo al director.

## Pendientes y prioridad

1. Aislar la intermitencia observada en Fundición si vuelve a reproducirse: conservar el XML fallido, registrar el estado dentro de la espera y contrastar entrada, kit, fase y avance físico. Dos pases completos consecutivos no demuestran por sí solos su causa raíz.
2. Validación manual del director: expedición, suspensión/reanudación, préstamo, economía, audio, transiciones y menú cinematográfico. Los tests y las llamadas internas no certifican por sí solos la experiencia visual completa.
3. Mantener la verificación de repintado en un Editor con Game View real. El runner batch conserva sus fallos y códigos originales; no se excluyen tests ni se simulan resultados verdes.
4. Revisar por separado las advertencias de API obsoleta de Unity y cualquier futura consolidación de recursos duplicados. No se justifica retirar recursos con consumidores ni migrar cimientos activos como parte de esta estabilización.

No se concede aprobación integral de H29.1 mientras la validación manual y la investigación de la intermitencia sigan pendientes.

## Archivos de esta intervencion

- `Assets/NoSpark/Core/Runtime/EnvironmentalDevice.cs`
- `Assets/NoSpark/Core/Runtime/StageASession.Reactions.cs`
- `Assets/NoSpark/H08Expedition/Tests/Editor/H08FlowTests.cs`
- `Assets/NoSpark/H08Expedition/Tests/Editor/NoSpark.H08Expedition.Tests.asmdef`
- `Assets/NoSpark/H09Integration/Tests/Editor/H09FlowTests.cs`
- `Assets/NoSpark/H09Integration/Tests/Editor/NoSpark.H09Integration.Tests.asmdef`
- `Assets/NoSpark/H10Gameplay/Tests/Editor/H10CheckpointTests.cs`
- `Assets/NoSpark/H10Gameplay/Tests/Editor/H10FlowTests.cs`
- `Assets/NoSpark/H10Gameplay/Tests/Editor/NoSpark.H10Gameplay.Tests.asmdef`
- `Assets/NoSpark/H11Gameplay/Tests/Editor/H11FlowTests.cs`
- `Assets/NoSpark/H12Gameplay/Tests/Editor/H12FlowTests.cs`
- `Assets/NoSpark/H12Gameplay/Tests/Editor/NoSpark.H12Gameplay.Tests.asmdef`
- `Assets/NoSpark/H13Gameplay/Tests/Editor/ArchiveFlowTests.cs`
- `Assets/NoSpark/H13Gameplay/Tests/Editor/NoSpark.H13Gameplay.Tests.asmdef`
- `Assets/NoSpark/H14Gameplay/Tests/Editor/CampaignTests.cs`
- `Assets/NoSpark/H16Gameplay/Tests/Editor/ReturnFlowTests.cs`
- `Assets/NoSpark/H18Gameplay/Tests/Editor/GardenFlowTests.cs`
- `Assets/NoSpark/H18Gameplay/Tests/Editor/HeartFlowTests.cs`
- `Assets/NoSpark/H18Gameplay/Tests/Editor/NoSpark.H18Gameplay.Tests.asmdef`
- `Assets/NoSpark/Operation/Runtime/OperationDirector.cs`
- `Assets/NoSpark/Operation/Tests/Editor/Hito06RulesTests.cs`
- `Assets/NoSpark/StageB/Tests/Editor/StageB1IntegrationTests.cs`
- `Assets/NoSpark/Tests.meta`
- `Assets/NoSpark/Tests/Editor.meta`
- `Assets/NoSpark/Tests/Editor/EditModeSteps.cs`
- `Assets/NoSpark/Tests/Editor/EditModeSteps.cs.meta`
- `Assets/NoSpark/Tests/Editor/KeyboardInputScope.cs`
- `Assets/NoSpark/Tests/Editor/KeyboardInputScope.cs.meta`
- `Assets/NoSpark/Tests/Editor/NoSpark.TestSupport.asmdef`
- `Assets/NoSpark/Tests/Editor/NoSpark.TestSupport.asmdef.meta`
- `Assets/NoSpark/Vivero/Tests/Editor/ViveroIntegrationTests.cs`
- `Assets/NoSpark/ViveroVS1/Tests/Editor/VS1IntegrationTests.cs`
- `Assets/SCRIPTS.meta` (retirado)
- `Assets/SCRIPTS/XD.cs` (retirado)
- `Assets/SCRIPTS/XD.cs.meta` (retirado)
- `Documentation/Technical/H29_1_LIMPIEZA_Y_ESTABILIZACION.md`
- `Tools/audit/audit-assets.py`
- `Tools/ci/run-unity-tests.ps1`

La escena temporal ignorada y su meta figuran adicionalmente en retirada-manifest.json. Los 156 archivos locales del inventario inicial no se atribuyen a esta intervencion; el runner es la unica modificacion intencional dentro de ese conjunto. Los cinco metas nuevos pertenecen al soporte de pruebas y fueron generados por Unity.
