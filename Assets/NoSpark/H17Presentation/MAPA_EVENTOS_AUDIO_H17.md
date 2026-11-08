# H17 · Mapa de eventos sonoros (propuesta de integración)

Se inspeccionó OperationDirector, CampaignGuide, RefugeConsequences y CampaignReturnSnapshot de la base. No se añaden APIs ni callbacks. Esta tabla indica dónde confirmar un resultado al integrar posteriormente. La base no proporciona un bus de eventos de audio H17. No conectar por coincidencia de cadenas Message ni por cada frame o reconstrucción de panel.

| ID | Evento o fuente existente / observación futura | Restricción |
|---|---|---|
| amb_menu | Portada cálida e incierta | Portada visible. Solo una vez por transición real. |
| amb_refuge | Refugio contenido | Refugio presente, nivel bajo. Solo una vez por transición real. |
| amb_foundry | Cerámica y resonancia térmica | Estancia real en Fundición. Solo una vez por transición real. |
| amb_reservoir | Agua, conductos y presión | Estancia real en Embalse. Solo una vez por transición real. |
| amb_archive | Papel y mecanismos | Estancia real en Archivo. Solo una vez por transición real. |
| layer_refuge_foundry | Calor de servicio confirmado | CampaignGuide.Restored(profile, Foundry) confirmado y persistido. Solo una vez por transición real. |
| layer_refuge_reservoir | Agua del servicio confirmado | CampaignGuide.Restored(profile, Reservoir) confirmado y persistido. Solo una vez por transición real. |
| layer_refuge_archive | Mecánica documental confirmada | CampaignGuide.Restored(profile, Archive) confirmado y persistido. Solo una vez por transición real. |
| ui_focus | Cambio de foco | Cambio efectivo de selección. Solo una vez por transición real. |
| ui_confirm | Confirmación reversible | Acción reversible aceptada. Solo una vez por transición real. |
| ui_back | Volver o cancelar navegación | Navegación de retorno realizada. Solo una vez por transición real. |
| ui_disabled | Acción no disponible | Intento explícito de acción bloqueada. Solo una vez por transición real. |
| ui_warning | Atención antes de acción importante | Confirmación importante mostrada. Solo una vez por transición real. |
| ui_error | Fallo general | Acción fallida confirmada. Solo una vez por transición real. |
| ui_save_success | Guardado realmente confirmado | Escritura válida completada; no simple pulsación. Solo una vez por transición real. |
| ui_save_failure | Fallo de guardado | Error de escritura o validación real. Solo una vez por transición real. |
| ui_load_success | Carga válida | Lectura válida o Resume exitoso. Solo una vez por transición real. |
| mission_launch | Lanzamiento efectivo | Inicio aceptado por OperationDirector. Solo una vez por transición real. |
| mission_cancel | Suspensión o retirada correcta | Retorno o retirada completado con éxito. Solo una vez por transición real. |
| checkpoint_reached | Checkpoint persistido | SaveSafe verdadero y checkpoint nuevo realmente escrito. Solo una vez por transición real. |
| return_safe | Regreso al refugio | Regreso efectivo sin inferir restauración. Solo una vez por transición real. |
| return_restored | Restauración confirmada | CompleteOperation/CompleteReservoir/CompleteArchive exitoso y nuevo hito guardado. Solo una vez por transición real. |
| return_no_restore | Regreso sin restaurar | Regreso efectivo sin nuevo servicio confirmado. Solo una vez por transición real. |
| journal_new | Entrada realmente nueva | Transición real Locked a New o descubrimiento nuevo validado. Solo una vez por transición real. |
| alpha_limit | Límite de contenido disponible | Tres servicios confirmados mediante fuentes existentes. Solo una vez por transición real. |

## Anclajes comprobados en el código existente

OperationDirector.SaveSafe retorna bool y restaura Save.run previo si Write falla. Write es privado y captura errores; la integración deberá observar el resultado real donde corresponda, no llamar un método nuevo inventado. Que SaveSafe devuelva false también puede significar punto no guardable: solo ui_save_failure cuando se haya confirmado un fallo de guardado, no por toda denegación.

TryStartOperation y las rutas de inicio existentes permiten confirmar comienzo; Resume retorna bool tras restaurar checkpoint. ReturnToRefuge retorna bool. WithdrawArchive retorna bool después de Write. CompleteOperation, CompleteReservoir y CompleteArchive escriben antes de publicar restauración, revierten en caso de error y solo generan restorationNotice si el hito era nuevo. Usar ese criterio para return_restored. Repetir una operación ya restaurada no debe repetir una primera restauración.

CampaignGuide.Restored interpreta los servicios persistidos. RefugeConsequences.ReadingStatus distingue Locked/New/Read mediante WorldFacts.Seen. MarkWorldSeen permite lectura idempotente pero leer no equivale a descubrir: journal_new solo en una transición de disponibilidad inédita confirmada, nunca en cada visita ni al marcar leído. CampaignReturnSnapshot es informativo; reconstruirlo no produce eventos.

La lectura inicial de OperationSaveStore y el arranque H17 de CELULAR requieren integración posterior. No se les atribuye un callback no observado. Al cargar una partida no reproducir restauraciones antiguas. Para guardar un nuevo checkpoint, escoger checkpoint_reached o ui_save_success, sin superponer ambos por la misma escritura. En retorno escoger return_restored si hay nuevo hito persistido, si no return_no_restore; return_safe es alternativa genérica. El aviso alpha_limit es informativo, una vez al entrar en su pantalla, y conserva refugio/registros/repeticiones.

Los tres layers de refugio solo se mezclan con su servicio confirmado y guardado. Vivero pendiente y Corazón bloqueado no reciben capas de restauración. La ambientación de distrito no acredita por sí misma servicio activo. Quitar los 25 WAV debe dejar todas las acciones funcionales.
