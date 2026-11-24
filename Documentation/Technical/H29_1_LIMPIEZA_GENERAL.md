# Limpieza general del repositorio antes de H30

Fecha: 10 de noviembre de 2026. Proyecto autorizado: `D:/Unity/NO SPARK IS YOURS`. Rama `desarrollo/h29-1-estabilizacion-20261109`, HEAD `4865089c0ef0de51290e2c5f187d747d319286c8`. Sin commit, push, merge ni cambios preparados.

La validación manual H29.1 sigue pendiente. Este trabajo es una auditoría estructural y una retirada mínima demostrada; no aprueba gameplay, presentación, balance ni Fundición integralmente.

## Alcance y método

Se inventariaron y calcularon hashes de 4454 archivos existentes no ignorados de Git, conservando como base las 194 rutas locales con cambios previos. El inventario incluye Assets, documentación dentro y fuera de Assets, herramientas, instrucciones, automatización y configuración. No se modificaron los archivos de configuración.

En Assets se revisaron 2017 archivos de contenido y sus metadatos: 238 C#, 86 asmdef, tres asmref, 17 escenas, seis prefabs, 813 PNG, 534 SVG, 59 WAV, dos materiales, dos shaders y otros datos/catálogos. La auditoría de referencias examinó 3553 archivos de texto. Hay cero GUID duplicados y no se encontraron metas huérfanos al inicio.

Se contrastaron GUID, rutas, referencias entre ensamblados, nombres de tipos, carga Resources, entradas Editor, atributos de inicialización, manifiestos y consumidores de herramientas. Un archivo sin consumidores GUID o un tipo sin mención externa no se clasificó automáticamente como eliminable.

El alcance no equivale a ejecutar todas las herramientas históricas, inspeccionar visualmente cada imagen, escuchar cada audio ni demostrar ausencia absoluta de reflexión o carga dinámica. Se preservaron los archivos dudosos.

Library, Logs, UserSettings y .git se conservaron: contienen cachés generadas, configuración del entorno, evidencias o historia, y no se usó su borrado para presentar una mejora de tamaño. No se alteraron Packages, ProjectSettings, URP, GUID funcionales, arquitectura ni reglas del juego.

## Retirada aplicada

| Elemento | Evidencia | Tratamiento |
|---|---|---|
| `Assets/NoSpark/StageA/Runtime` | Carpeta completamente vacía después de la migración histórica a Core; ningún código o herramienta ejecutable consume esa ruta | Retirar exclusivamente esa carpeta vacía |
| `Assets/NoSpark/StageA/Runtime.meta` | GUID `0e6a5a208b5f57a69e8d31ee9795d560`, sin consumidores; archivo intacto respecto a la base, fuera de las modificaciones locales previas | Retirar con la carpeta, después de respaldar y comprobar SHA-256 |

Las menciones de rutas antiguas en ARCHIVOS_ENTREGADOS y los documentos de migración se conservaron como historia. No se trasladó ni borró ningún script de Core o A/B1. La carpeta no contenía ensamblado, escena, recurso ni dato persistente.

Copia externa y manifiesto:

`D:/Unity/H29.1-fase2-evidence/limpieza-general-20261110/retirados/Assets/NoSpark/StageA/Runtime.meta`

SHA-256: `9849c79c3b868c4fcc8e26c76d21dfb6ef6356cee4061460ad672196cc9116af`.

**Resultado de esta orden: un archivo y una carpeta vacía retirados.** El archivo tenía 172 bytes de contenido; Windows informó 176 bytes en AllocationSize antes de retirarlo. Esta cifra no es una medición de espacio libre neto del volumen: el registro MFT, las copias externas, el informe nuevo y las cachés de Unity impiden atribuir una ganancia neta a partir de ella. No se afirma reducción del build, mejora de FPS o ahorro de RAM. El beneficio es organizativo, no una optimización medible de rendimiento.

Las cinco retiradas de la estabilización anterior no se vuelven a contabilizar como trabajo nuevo. Sus copias y evidencias permanecen conservadas.

## Elementos conservados y dependencias encontradas

| Área | Decisión y motivo |
|---|---|
| A, B1 y Core | Conservar escenas, datos, scripts, herramientas y tests. 78 ensamblados dependen de Core directa o indirectamente; StageASession aparece en 101 C#, StageHUD en cuatro y RoomLayout en 36 |
| Etapas iniciales y Vivero VS0/VS1/Alpha/Beta | Las escenas tienen consumidores por ruta en pruebas o menús Editor; sus tipos y datos son compartidos con hitos posteriores. Antigüedad no demuestra sustitución |
| Escenas H08–H13 y World | Conservan consumidores de tests, carga por ruta y entradas Editor. La escena H13 es además la entrada acumulada de campaña |
| Portada H17 y CinematicMenu | Entrada real del proyecto, menú cinematográfico y recursos protegidos; sin cambios |
| SampleScene | ProjectSettings.asset lo referencia como templateDefaultScene; no se retira |
| Plantilla Lit2DSceneTemplate y Assets/Settings | Descubrimiento de plantillas y configuración URP protegidos; no se retiran aunque no aparezca una referencia GUID entrante |
| Resources, materiales y audio | Resources permite carga por nombre. El material H08 tiene ese contrato dinámico; el de H09 tiene además referencia serializada. No hay WAV idénticos en los grupos detectados |
| SolidWall | Clase pequeña y sin métodos, pero es un marcador de colisión utilizado por gameplay y pruebas; no es código muerto |
| H08/H09 link.xml | Preservan tipos usados por carga/integración; son configuración del linker, no residuos XML de pruebas |
| H20_TEST_INVENTORY.json | h20_validate.py lo lee para validar mínimos. No es un diagnóstico desechable por su aspecto o fecha |
| H19DevelopmentCapture | Entrada automática, compilada solo para Development Build fuera del Editor y activada por argumento explícito; no es un archivo de diagnóstico exportado |
| H24PresentationBootstrap | RuntimeInitializeOnLoadMethod y eventos de escena/render; su ausencia de llamadas directas no implica falta de uso |
| CORRECCION_POSTURA_APLICADA.patch | ESTADO_ACTUAL.md y EVIDENCIA_AUTORIZACIONES.md lo identifican como evidencia de una corrección ya aplicada. Se conserva y no se reaplica |
| Documentación histórica | Conserva procedencia, decisiones y autorizaciones. Los NOT_RUN y recuentos antiguos describen su momento; no reemplazan la evidencia actual H29.1 |
| Tools, .agents, CI y configuración de edición/Git | Herramientas vigentes o con capacidades distintas; no se instalaron skills, agentes ni dependencias y no se ejecutaron instaladores históricos |

No aparecieron nuevos scripts vacíos del tipo XD ni escenas temporales InitTestScene abandonadas en la estructura activa durante el preflight. No se identificó otro prototipo anterior independiente que pudiera retirarse sin consumidores o dudas.

## Duplicados que se conservan

Se identificaron 43 grupos de contenido idéntico, que representan 60136 bytes teóricos de copias adicionales, sin contar metadatos. No es ahorro realizado.

- Los asmref de H15 y H16 tienen el mismo contenido porque asignan carpetas distintas al ensamblado compartido. Eliminar uno cambia la compilación de esa carpeta.
- dsp_original.py de H18 y H21 forma parte de dos herramientas de síntesis locales; consolidarlo requiere actualizar imports y conservar la regeneración/procedencia de audio de ambos paquetes.
- Los estados visuales H22/H23, variantes de destellos reducidos, iconos H25 Refugio/Retorno e iconos H28 Confirmado/Recuperado tienen rutas semánticas distintas. Igualdad de bytes no autoriza cambiar esas rutas ni GUID.
- Los objetivos de ViveroAlpha con datos idénticos conservan identidades y referencias por sala; una consolidación exigiría migrar referencias serializadas y certificar sus consumidores.

No se cambiaron GUID ni se crearon redirecciones/adaptadores para deduplicar estos elementos.

## Candidatos pendientes de revisión o aprobación específica

| Candidato | Hallazgo | Por qué no se elimina ahora |
|---|---|---|
| H24Presentation/Runtime/H24VisualWidgets.cs | La búsqueda de tipos y GUID no encontró consumidores externos; contiene helpers públicos DrawIcon/DrawSignal/DrawFocus/DrawGuardian | Forma parte del avance protegido H24. Su retirada o integración necesita confirmar el contrato público y los consumidores previstos; no implica retirar los recursos asociados |
| Instaladores y validadores históricos H08–H21 y aplicar_correccion_b1.py | Hay flujos de entrega de paquetes, presupuestos de pruebas y bases antiguas diferentes del runner actual | Algunos conservan validación o build no cubiertos por run-unity-tests.ps1. No se ejecutan sobre la base acumulada ni se retiran sin una decisión explícita de mantenimiento/archivo |
| Documentos de QA antiguos dentro de Assets | Mezclan evidencia histórica, decisiones y enlaces a manifiestos | Moverlos exige mantener vínculos y la integridad de paquetes/manifiestos. La autorización de limpieza no se usa para perder evidencia o reescribirla como actual |
| Grupos de recursos idénticos | Oportunidad pequeña de consolidación | Hay contratos de carga, identidades serializadas o alcance protegido. Falta una migración aprobada y pruebas específicas antes de cambiar rutas |

El análisis sintáctico de los 23 scripts Python inventariados pasó sin errores; no se ejecutaron sus operaciones de instalación, rollback o exportación. El escaneo de tipos de runtime sin consumidores externos encontró H19DevelopmentCapture, H24PresentationBootstrap y H24VisualWidgets; los dos primeros tienen inicialización automática y se conservaron por esa razón. Este análisis léxico no sustituye un analizador semántico C# ni autoriza retirar métodos públicos por conteos de texto.

## Verificación y resultados reales

Referencia anterior, no repetida en su totalidad para esta limpieza: EditMode 769/769, H20 PlayMode 19/19, H21 PlayMode 40/40, cero errores C#. Las pruebas manuales siguen pendientes.

Se conservaron todos los archivos C# y los 279 archivos de pruebas/soportes y ensamblados. La única modificación C# de esta orden es la sincronización de carga en StageB1IntegrationTests.cs, necesaria tras el fallo real de la verificación; los otros 237 C# permanecen idénticos. El fixture previo completo tiene copia externa byte por byte. Sus dos métodos UnityTest conservan nombres y aserciones; no se añaden ni eliminan casos o ensamblados. La referencia XML de 769 casos se conserva y las fuentes/soportes de los otros casos permanecen intactos. Esto no se presenta como una nueva ejecución de los 769 ni como un nuevo descubrimiento runtime de toda la suite.

El grupo de regresión elegido es NoSpark.StageA.Tests y NoSpark.StageB.Tests: 17 reglas de A, 18 reglas de B1 y dos tests de integración, 37 casos en total. Se ejecutó mediante Tools/ci/run-unity-tests.ps1, Unity 6000.5.5f1, con el Editor del proyecto cerrado.

| Ejecución | Resultado | Evidencia XML en la carpeta EditMode de TestResults |
|---|---|---|
| Primera regresión tras la retirada | 36/37; un fallo real | 20261110-123737-a3499fd73921400188164933aea5fd66.xml |
| Control individual con la carpeta original repuesta temporalmente desde su copia | 1/1 | 20261110-124045-59541d8352624d37bd78af60e918d6c1.xml |
| Regresión tras retirar de nuevo exclusivamente la misma carpeta y meta | 36/37; mismo fallo | 20261110-124218-2ff43fbe6e544676a30172ccd7bdbeb5.xml |
| Control equivalente de los 37 casos con la carpeta original repuesta | 37/37 | 20261110-124619-9800eeb3826442d5ac294b8c56a9cc79.xml |
| Caso aislado con primera espera de carga | 0/1; diagnóstico de operación nula fuera de PlayMode | 20261110-124820-33a47dcd7f7b4078817a3fd86c7c0e91.xml |
| Grupo con primera espera de carga | 37/37 | 20261110-125026-ce07c8bbc9a44c5fab5b7b31edadb9b9.xml |
| Caso aislado con primera protección de compilación | 0/1; EnterPlayMode anidado no completó la entrada | 20261110-125425-106886bf64ed451390ce36deb71753de.xml |
| Caso aislado con ciclo de vida en el enumerador principal | 1/1 | 20261110-125644-74535ef8c588405dae1509ee7f93c311.xml |
| Grupo A/B1 con corrección completa y carpeta retirada | **37/37**, cero omitidos e inconclusos; Unity y runner código 0 | 20261110-125833-af7c6a5bdfc0472eadeb133e24799bba.xml |

El fallo inicial fue BothScenesStartRestartAndBPreviewIsIsolated: NullReferenceException en StageB1IntegrationTests.cs:73 al acceder a session.gameObject. La carga se solicitaba sin comprobar isDone y se desreferenciaba la sesión antes de Assert.IsNotNull. El primer arreglo de espera de escena pasó el grupo 37/37, pero el caso aislado reveló otra condición: la operación de carga devolvía null porque Unity ya no estaba en PlayMode.

El log del caso aislado muestra la secuencia: Entering Playmode, compilación solicitada por Player settings modified, recarga de ensamblados y finalmente Enter play mode before calling any LoadSceneInPlayMode functions. Es una pérdida de estado del fixture durante la recarga inicial, no un archivo de gameplay ausente en la carpeta retirada. La línea temporal y hashes de los logs quedan en diagnostico-fixture.json.

La corrección acotada añade UnitySetUp con RecompileScripts(false), ya utilizado en H08, para conservar el contexto mientras finaliza la compilación pendiente. Antes de cargar espera fin de compilación/importación y, si una recarga salió de PlayMode durante esa preparación, vuelve a entrar mediante la instrucción oficial EnterPlayMode. Esa instrucción está en el enumerador principal de cada UnityTest, como en H08: un intento intermedio de hacerlo dentro del helper anidado falló y se corrigió. Se comprueba el estado real antes de llamar a la API de escena.

Un helper local compartido por los dos tests espera operation.isDone y después el frame de inicialización ya existente. Una comprobación acotada a 30 segundos diagnostica una carga que no termina; no se ha ampliado ningún timeout de UI, combate ni prueba de Game View. Se comprueba la sesión antes de desreferenciarla y se verifica que pertenece a la escena pedida. Todas las aserciones anteriores se conservan, incluidas las correcciones locales B1 de la estabilización previa. No se cambia ningún script runtime, paquete o configuración ni se simula una sesión lista.

No se ejecutaron otra vez las suites completas EditMode/H20/H21 ni las pruebas de Game View: no hubo cambios en gameplay, UI, audio, escenas ni referencias de ensamblados. La modificación del fixture se verifica con su caso afectado y todo A/B1. Los pases PlayMode anteriores proceden del Editor con Game View real, no de un batch que simule repintado.

## Evidencia, organización y límites de cierre

La evidencia nueva está fuera del proyecto en `D:/Unity/H29.1-fase2-evidence/limpieza-general-20261110`: baseline.json, inventario-antes/asset-inventory.json, preflight-candidates.json, auditoria-general.json, retirada.json, control-reposicion.json y la copia retirada. Los XML y logs completos de las ejecuciones están en `C:/Users/jairi/AppData/Local/NoSparkCodex/TestResults/EditMode`.

Para continuar H30, consultar primero el GDD y después H29_1_LIMPIEZA_Y_ESTABILIZACION.md y H29_1_GUIA_VALIDACION_MANUAL.md. Los informes antiguos de cada hito se conservan como antecedentes y contratos, no como prueba del resultado actual.

La incidencia de inicialización del fixture B1 descubierta en esta regresión se corrigió y verificó con el caso aislado 1/1 y el grupo 37/37, con las mismas 37 identidades del XML de referencia. El log final tiene cero errores de compilación C#. Todos los intentos intermedios, incluidos sus fallos, se conservan en ejecuciones.json y los XML/logs originales; los pases finales no los borran del registro.

Quedan pendientes la causa completa de la intermitencia observada en Fundición y la validación manual del director. No se declara H29.1 aprobado integralmente. No hay justificación para una eliminación mayor ni para cambiar arquitectura o reglas con la evidencia disponible. La auditoría no incluye un build Windows nuevo ni certifica rendimiento o calidad visual/auditiva manual.

La comprobación final de hashes sobre los 4454 archivos iniciales encontró exactamente una modificación existente, StageB1IntegrationTests.cs, y una retirada, StageA/Runtime.meta. Los restantes archivos iniciales conservan sus bytes; el único archivo nuevo es este informe. El fixture previo se respalda en antes-fixture con hash idéntico al inicial. Los 146 archivos ajenos identificados permanecen intactos. No se tocaron las eliminaciones previas ni se descartó trabajo local.

Assets conserva 2017 archivos de contenido, 86 asmdef y 2374 metas, sin metas huérfanos. ProjectSettings.asset conserva SHA-256 5728b45c49c6450861c0cc8ddae6fdc539cf0d7ad6a7b78cc5f0f2f34d3de032 y EditorBuildSettings.asset c44185aa1ac8afa301667632fd9ba8e695925cb1e6a98850e52069be09462fd7. No se reintrodujo SENTIS_ANALYTICS_ENABLED en disco.

HEAD y rama no cambiaron, el índice está vacío y no se publicó nada. El diff de esta intervención pasa git diff --check; el diff global conserva los avisos anteriores en metas ajenos, que no se modifican. Evidencia final en integridad-final.json y verificacion-final.json.

Archivos de esta orden: retirada de Assets/NoSpark/StageA/Runtime.meta con su carpeta vacía; modificación acotada de Assets/NoSpark/StageB/Tests/Editor/StageB1IntegrationTests.cs; adición de este documento. El informe y el fixture incrementan el contenido del repositorio: no se presenta esta orden como una reducción neta de su tamaño total.
