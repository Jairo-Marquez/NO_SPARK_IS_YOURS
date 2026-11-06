# H16 — Huellas de regreso · CELULAR

Candidato incremental sobre la base declarada `ee42cf1`. No se declara integración final ni aprobación en Unity.

## Acceso y comportamiento

Usar el menú existente **No Spark > Probar campaña H14**. Abre la escena de campaña H13 con las integraciones H14/H15. En el refugio, caminar a **Expediciones** o **Diario** y pulsar **E**. El resumen **Estado al regresar** aparece dentro de esos paneles, sin crear una escena ni una ventana de llegada nueva.

El bloque muestra Fundición, Embalse y Archivo, cada uno como bloqueado, disponible/pendiente o restaurado; debajo muestra el punto seguro del intento y el siguiente objetivo. Vivero conserva su estación pendiente y Corazón permanece bloqueado. La confirmación de reemplazo tiene prioridad: mientras está abierta, el resumen no se inserta encima de ella. El aviso de restauración sigue procediendo exclusivamente de `CampaignView.Arrive` / `OperationDirector.TakeRestorationNotice`.

`CampaignReturnSnapshot` toma valores de `OperationDirector.Save`, `CanUseCampaign`, las disponibilidades y las funciones publicadas de `CampaignGuide` / `WorldFacts`. No conserva referencias a perfil o intento, no invoca la validación del guardado, no escribe, no marca lecturas ni consume avisos. Se vuelve a calcular al dibujar el panel. Su información no concede autorización para sustituir una expedición.

Cuando `CanUseCampaign` es falso, Preparación y Diario muestran un resumen no verificable y omiten las acciones de esos paneles. El mensaje de `OperationDirector` sigue visible en su lugar original. Un error de escritura conserva el diagnóstico y el comportamiento de reintento de H14; H16 no añade un estado persistente de error ni deduce restauraciones del texto del mensaje. El resumen siempre es informativo y no contiene botones.

## Contrato de recursos

Los siete recursos son opcionales y se buscan en `Resources/NoSpark/H16Presentation/`: `service_locked`, `service_pending`, `service_restored`, `attempt_suspended`, `attempt_empty`, `next_objective`, `return_safe`.

Se muestran a 32 × 32 unidades lógicas. Si faltan, o el cargador produce `UnityException`/`ArgumentException`, se conserva todo el texto. Se memoriza también el resultado ausente para no cargar en cada evento de IMGUI. Si se incorpora arte durante una sesión Play, reiniciar Play para reconstruir esa caché. No se incluyen imágenes H16 ni se cambia su importación.

El texto usa la piel `ReadableUI` y el scroll del refugio; no tiene altura fija. Las escalas 100/125/150 % están contempladas en la implementación y en las pruebas, pero la legibilidad visual real está **NOT_RUN**.

## Archivos y dependencias

- Nuevo: `Runtime/CampaignReturnSnapshot.cs`, representación inmutable y derivación de estados.
- Nuevo: `Runtime/CampaignReturnPanel.cs`, dibujo sin acciones y carga opcional de iconos.
- Nuevo: `Runtime/NoSpark.H16Gameplay.Runtime.asmref`, reutiliza la assembly `NoSpark.H14Gameplay` con GUID `dae747e70993540594a12a5758d65c3e`.
- Nuevo: pruebas, documentación y todos los `.meta`, incluida la raíz H16Gameplay.
- Modificado: `Assets/NoSpark/H14Gameplay/Runtime/CampaignView.cs`. Agrega el resumen en Preparación y Diario, evita acciones de esos paneles ante fallo de carga y retira las líneas duplicadas de checkpoint/próximo objetivo. No altera los métodos de llegada, confirmación, inicio o selección de ruta.
- `CampaignGuide.cs`, H15, Operation, World, escenas, prefabs, arte y configuración conservan sus bytes originales.

La nueva assembly de pruebas referencia H14Gameplay, Core, Operation, World y ViveroBeta. Las pruebas nuevas acceden a internals mediante una declaración `InternalsVisibleTo` ubicada en el código H16, compilado en H14. No se añadió una assembly runtime independiente ni se cambiaron dependencias antiguas.

## Resultado real

**Unity: NOT_RUN.** No hay ejecutable Unity/UnityHub, compilador C# ni conexión Unity Pipeline disponible en este entorno. No se ha compilado ni ejecutado Test Runner. Tampoco se ha jugado el recorrido ni se han tomado capturas del juego.

Se prepararon **25 casos NUnit EditMode y 5 flujos UnityTest** en la carpeta Editor. Los flujos entran en Play desde el runner EditMode y usan checkpoints controlados; no representan una partida manual ni vencer guardianes. Las 451 pruebas de H15 son el antecedente declarado en el encargo, no un resultado obtenido aquí. Se conservaron byte por byte los 130 archivos dentro de las carpetas heredadas de pruebas, incluidos metadatos y asmdefs.

Comprobado fuera del motor: 2.047 hashes de base, alcance de los cambios, GUID nuevos únicos, metadata de activos/carpetas, resolución de referencias de assemblies, ausencia de escrituras/consumo de avisos en el módulo H16, integridad ZIP e instalador. Ver `QA_H16_CELULAR.md` y los resultados del paquete exterior para las ejecuciones y límites exactos.

## Matriz de aceptación

Las rutas de pruebas son `H16Gameplay/Tests/Editor/` salvo indicación. Todas las pruebas C# están **NOT_RUN**.

| Funcionalidad | Archivo que la implementa | Prueba que la cubre | Resultado real |
|---|---|---|---|
| Perfil nuevo; Fundición siguiente; Vivero pendiente y Corazón bloqueado | CampaignReturnSnapshot.cs + WorldFacts existente | ValidServicesRoundTripIndependentlyOfReadState | NOT_RUN; implementación inspeccionada |
| F, F+E, F+A y F+E+A; recarga; independencia de lecturas | CampaignReturnSnapshot.cs | ValidServicesRoundTripIndependentlyOfReadState | NOT_RUN |
| Desbloqueado no equivale a restaurado; disponibilidad individual | CampaignReturnSnapshot.cs | AvailabilityComesFromEachRealOperation; CompletedServicesRemainRestoredWhenContentIsUnavailable | NOT_RUN |
| Contenido Fundición no disponible | CampaignReturnSnapshot.cs | MissingFoundryEntryDoesNotAdvertiseAPlayableMission | NOT_RUN |
| Checkpoints Vivero/destino de Fundición, H12 y H13; economía, semilla y esquema | CampaignReturnSnapshot.cs + OperationSave existente | ExistingCheckpointsRetainIdentityEconomyRouteAndSchema | NOT_RUN |
| Resumen nuevo tras cambiar el guardado, sin retener referencias mutables | CampaignReturnSnapshot.cs | SnapshotRetainsValuesAndTheNextCaptureUsesNewData | NOT_RUN |
| Fallo de carga no parece un perfil nuevo | CampaignView.cs + CampaignReturnSnapshot.cs | UnusableSaveNeverLooksLikeAnEmptyOrRestoredCampaign; MissingDataIsReportedWithoutRepairingIt | NOT_RUN |
| Abrir/cerrar paneles no escribe ni consume consentimientos | CampaignView.cs + CampaignReturnPanel.cs | ReadingFromDirectorPreservesDiskMessageAndLiveConsent; PanelsRenderAtAllTextScalesWithoutChangingSaveMessageOrConsent | NOT_RUN |
| Suspensión y retirada sin restauración | OperationDirector existente + snapshot | SuspendedAndWithdrawnArchiveNeverAnnounceRestoration | NOT_RUN |
| Derrota sin restauración ni intento restante | OperationDirector existente + snapshot | DefeatRemovesAttemptWithoutRestoringItsDestination | NOT_RUN; derrota controlada |
| Aviso solo tras confirmar y persistir; captura no lo consume; no se repite al cargar | Arrive existente + snapshot | ConfirmedRestorationIsPersistedAndCaptureDoesNotConsumeItsNotice | NOT_RUN; checkpoints finales controlados |
| Cancelar y fallar al reemplazar conserva intento; reanudación | ReplacementReview existente + snapshot | CancelAndFailedReplacementPreserveTheExactCheckpoint | NOT_RUN |
| Recursos faltantes, fallidos y textos completos | CampaignReturnPanel.cs | MissingOrFailedOptionalResourcesKeepTextForEveryContractId | NOT_RUN |
| Texto 100/125/150 %, paneles reales, mensajes conservados | CampaignReturnPanel.cs + CampaignView.cs | PanelsRenderAtAllTextScalesWithoutChangingSaveMessageOrConsent | NOT_RUN; inspección visual también pendiente |
| Base, alcance, GUID y asmref | Manifiestos del paquete | Comprobador estático | PASS fuera de Unity |
| Instalación y rollback | integrar_h16.py exterior | test_package.py exterior | PASS fuera de Unity; ver log |

## Prueba manual en laptop

1. Cerrar Unity antes de instalar. Mantener aparte los guardados reales; usar un perfil de prueba o copia del directorio de datos. H16 no incluye partidas ni modifica archivos de usuario al instalarse.
2. Instalar el incremental con el script exterior; abrir con Unity **6000.5.5f1**. Esperar importación y comprobar la consola. No actualizar paquetes.
3. Ejecutar el filtro `NoSpark.H16Gameplay.Tests` en **Window > General > Test Runner > EditMode**, y después toda la regresión EditMode. Guardar XML y logs. Revisar también las pruebas UnityTest que entran/salen de Play.
4. Con un perfil nuevo, usar **No Spark > Probar campaña H14**. En Expediciones y Diario comprobar Fundición pendiente, Embalse/Archivo bloqueados, ausencia de intento y siguiente objetivo Fundición. No debe abrirse un aviso de restauración.
5. Suspender en Vivero, luego en checkpoints H12 y H13: abrir ambos paneles, comprobar el texto, reanudar y comparar identificador, sala, equipo, remaches, plan/semilla y fragmentos. No debe aparecer «servicio restaurado» por suspender.
6. Preparar otra operación, abrir confirmación y cancelar con el botón o Esc. Volver a abrir: debe conservarse el intento anterior y no quedar consentimiento para sustituirlo. El resumen no debe tapar esa confirmación.
7. Confirmar cada servicio por el recorrido real. Revisar el aviso único, su entrada en el resumen, los otros servicios y el horno/canaleta/proyector. Cerrar y abrir el juego: servicio persistente, sin aviso nuevo repetido.
8. Volver por retirada y por derrota; no debe restaurarse el destino. Comprobar el intento según el resultado real: suspendido al pausar, eliminado tras retirada/derrota confirmada.
9. Comparar la lectura de una confirmación o registro H15: solo cambia su estado de lectura; el resumen de servicios y el checkpoint permanecen iguales. Mantener el misterio de Quietud.
10. Probar 640×360, 1280×720 y 1920×1080, con texto 100/125/150 %. Verificar scroll hasta el mensaje del director y el botón Cerrar, ausencia de recortes/solapamientos y que los iconos nunca sustituyen palabras.
11. Probar sin H16Presentation y después con los siete PNG LAPTOP. Para comparar ausencia/presencia, mover temporalmente el paquete visual completo fuera de Assets en una copia de prueba, incluyendo sus `.meta`, y restaurarlo conservando GUID; no borrar archivos reales.
12. Los fallos de carga/escritura se ensayan automáticamente sobre almacenes temporales. No corromper el guardado real para probarlos. Comprobar que el error permanece visible, que la operación fallida no produce restauración y que la confirmación de reemplazo sigue siendo necesaria.

## Límites y riesgos declarados

- El ZIP fuente no tiene `.git`. Los hashes prueban igualdad con la base adjunta; la correspondencia con `ee42cf1` procede del manifiesto y registro del usuario. El instalador exige ese HEAD cuando encuentra un repositorio Git local.
- El GDD completo no está incluido. Este cambio usa los estados publicados y no introduce canon, contenido, premios o mecánicas.
- Las pruebas preparadas y la inspección estática no garantizan compilación, física, recorrido manual ni legibilidad. La aceptación depende de ejecutar Unity en la laptop.
- `OperationDirector.CanUseCampaign` señala errores de carga; los errores de escritura usan `Message` y rollback existentes. H16 no modifica ese contrato ni impide los reintentos ya permitidos por H14. El resumen no añade ninguna acción.
- El guardado no cambia de esquema. No se necesita migración, y no se añaden flags.
