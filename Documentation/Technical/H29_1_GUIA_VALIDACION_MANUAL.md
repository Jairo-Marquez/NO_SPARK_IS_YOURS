# H29.1 — Guía final de validación manual

Fecha: 10 de noviembre de 2026. Proyecto: `D:/Unity/NO SPARK IS YOURS`. Unity **6000.5.5f1**. Rama `desarrollo/h29-1-estabilizacion-20261109`; HEAD de referencia `4865089c0ef0de51290e2c5f187d747d319286c8`.

**Estado inicial de todos los casos manuales: NO COMPROBADO.** Esta guía se preparó leyendo el código y el GDD v1.1; no constituye una nueva ejecución del juego. La última evidencia automatizada es EditMode 769/769, H20 PlayMode 19/19, H21 PlayMode 40/40 y cero errores C#. No se repitieron baterías para elaborar este documento.

El GDD es la autoridad. Una interfaz que diga PROPUESTA_NO_APROBADA o prototipo no queda aprobada como diseño por funcionar técnicamente. H29.1 requiere todavía intervención del director y no se declara aprobado integralmente.

## 1. Preparación y protección del progreso — director

1. Abre exclusivamente este proyecto con la versión indicada. Espera a que terminen importación y compilación; no abras otra instancia del mismo proyecto ni ejecutes batchmode en paralelo.
2. Conserva las modificaciones locales. No guardes escenas ni prefabs como consecuencia de esta revisión, no cambies Packages, ProjectSettings, URP, GUID ni timestep. Si Unity solicita guardar ajustes, registra el contenido antes de decidir. En particular, no reincorpores SENTIS_ANALYTICS_ENABLED.
3. Antes de Play, copia el guardado existente y su `.bak`, si existe, a una carpeta externa con fecha. La ruta del código es `Application.persistentDataPath/NoSpark/operation-v1.json`; comprueba los valores reales de Company Name y Product Name del proyecto para localizarla en `%USERPROFILE%/AppData/LocalLow`. No presupongas una carpeta por el nombre del repositorio ni edites esos ajustes. Copiar no significa borrar o sustituir la partida original.
4. Usa un perfil con progreso adecuado y registra sus desbloqueos. Si falta una pista o restauración, márcalo BLOQUEADO POR PRERREQUISITO y consíguelo jugando; no cambies flags del JSON, no inyectes fixtures ni confundas un botón bloqueado con un fallo.
5. Abre Console y Game View. Conserva el log anterior; usa Clear solo después de guardarlo. Mantén Game View visible y enfocada mientras juegas. Usa, por ejemplo, 1280×720 y después 1920×1080 desde el selector de Game View, sin cambiar la configuración del proyecto.
6. Registra escena, perfil, resolución, preferencias de accesibilidad, carcasa, actividad, ruta, hora y periféricos conectados. Un mando con deriva puede interferir: anótalo antes de atribuir movimientos a un defecto.

**Esperado:** Editor listo, perfil protegido, ninguna instancia duplicada. Un cambio automático de configuración o una solicitud de guardado no se descarta ni acepta a ciegas. La restauración de configuraciones queda fuera de esta guía de juego.

## 2. Escenas de entrada reales

| Escena | Uso |
|---|---|
| `Assets/NoSpark/H17Gameplay/Scenes/NoSpark_H17_Inicio.unity` | Entrada principal: menú cinematográfico, opciones y acceso al Refugio |
| `Assets/NoSpark/H13Gameplay/Scenes/NoSpark_H13_El_Archivo_Recuerda.unity` | Campaña acumulada y Refugio; entrada directa secundaria para contrastar una incidencia |

Comienza por **H17_Inicio**, pulsa Play y entra por sus controles. La campaña usa la escena H13 aunque su nombre mencione Archivo; no implica que debas empezar en ese distrito. Las actividades H21 se abren desde el Refugio y crean su entorno en runtime: no hay que buscar una escena H21 independiente ni abrir prototipos A/B1. No cambies de escena manualmente mientras está activo un intento para simular una transición.

## 3. Controles comprobados en el código y el asset de Input System

Haz clic en Game View antes de usar el teclado. Los clics sobre botones deben actuar sobre la UI sin disparar al escenario.

| Contexto | Control | Acción esperada |
|---|---|---|
| Juego | WASD o flechas | Movimiento; diagonal sin velocidad adicional |
| Juego | Ratón | Apuntado por posición del cursor |
| Juego | Clic izquierdo | Ataque de aguja |
| Juego | Espacio | Esquiva |
| Juego | E | Interactuar cerca de estaciones, mecanismos o salida; algunos objetivos requieren mantener E |
| Juego | Clic derecho / Q | Canal A / canal B cuando su activador sea Manual; los canales automáticos siguen su activador real |
| Juego | Esc | Pausa o cierre de panel según contexto; en actividad abre la vía de ayuda/retorno |
| Juego | F10 | Menú de alfa; «Volver al juego» devuelve el control |
| Preparación de sala | F | Confirmar/iniciar cuando el estado lo permite; usar primero los botones visibles para resolver decisiones |
| Juego | Tab | Panel de preparación/plan, según estado; no asumir navegación universal de menús |
| Menú cinematográfico | Arriba/abajo, W/S o Tab; Enter o Espacio | Cambiar selección y activar el control habilitado enfocado |
| Paneles con navegación Input System | Arriba/abajo o W/S; Enter | Navegar y confirmar; comprobar el foco visible del panel concreto |
| Menús | Ratón | Elegir controles visibles; Esc vuelve/cierra según el panel |

Enter también está vinculado al ataque en el mapa Player. Comprueba que al confirmar UI no se filtra un ataque al juego. No uses R para esta validación de continuidad: existe como reinicio legado y no es una operación de guardar/reanudar.

Opcional con mando conectado: stick izquierdo mueve; botón oeste ataca, sur esquiva y norte interactúa. La portada admite cruceta, sur para aceptar y este para volver. Esto no demuestra soporte completo de canales A/B con mando: sus bindings adicionales actuales son ratón/Q. Registra por separado las carencias que observes.

## 4. M01 — Menú cinematográfico y entrada

1. Desde H17_Inicio, observa fondo, logo, animación, transiciones, texto y audio. Comprueba que Game View avanza y que el menú no queda congelado.
2. Recorre los botones con teclado y después con ratón. Activa Opciones, vuelve y cancela Salir. El resaltado debe corresponder al control que realmente se activa, con una sola activación por pulsación.
3. Si no hay intento guardado, Continuar debe estar deshabilitado. Si hay un intento válido, debe estar disponible. Un caso con guardado corrupto no se prepara alterando la partida real: véase M12.
4. En Opciones revisa texto 100/125/150 %, destellos reducidos, volumen y legibilidad en ambas resoluciones. Anota el valor inicial para recuperarlo al terminar. «Guardar preferencias» escribe las preferencias de la partida; es una acción deliberada del director.
5. Con perfil existente, entra por Nueva expedición y lee su confirmación. La portada indica que entrar al Refugio conserva perfil e intento: **no es un reinicio ni reemplazo inmediato**. Prueba Cancelar y después «Conservar progreso y entrar».

**Esperado:** portada conservada, ninguna superposición ilegible, botones bloqueados sin activación, entrada a campaña sin borrar progreso. La confirmación de reemplazo real corresponde a iniciar otra operación desde el Refugio.

## 5. M02 — Refugio, movimiento e interacciones

1. Ya en el Refugio, termina o salta la introducción usando su opción visible. Camina con WASD/flechas, detente y prueba diagonal. Observa colisiones y dirección de apuntado.
2. Acércate a Mapa, Expediciones y Diario y pulsa E. Comprueba aviso de proximidad, apertura del panel correcto y cierre con Esc. Habla con un residente y avanza las líneas con E o su botón.
3. Abre F10 y vuelve al juego. Comprueba que el personaje no continúa moviéndose por una tecla anterior y que navegar un panel no lo desplaza por detrás.
4. Revisa el Mapa y Diario: las restauraciones y lecturas deben corresponder al perfil, no a ejemplos o logros no obtenidos.

**Esperado:** Refugio seguro sin amenazas ni pagos repetibles; descansar allí no cura ni modifica un intento suspendido. El control vuelve sin entradas atascadas ni paneles obsoletos.

## 6. M03 — Expedición real y combate

1. En la estación Expediciones pulsa «Preparar Encender la Fundición». Si ya existe un intento, usa M07 antes de aceptar cualquier sustitución.
2. Resuelve las decisiones de entrada que aparezcan, revisa equipo y ruta y confirma con los controles de preparación. La ruta inicial puede incluir exploración H08: sigue los avisos y usa E en la salida; no presupongas que toda entrada es un combate inmediato.
3. En el primer combate apunta y dispara con clic izquierdo, esquiva con Espacio y prueba los canales según sus activadores. Observa recargas, impactos, integridad y avisos enemigos. Un canal cedido no debe seguir funcionando como si conservases ese efecto personal.
4. Alterna movimiento, disparo y esquiva cerca de obstáculos. Comprueba que las señales anuncian peligros y que las acciones no generan efectos ni sonidos duplicados.
5. Elimina amenazas. En combate normal debe resolverse el encuentro; en rescate/desconexión también hay que cumplir cierres y extracción. Matar enemigos no sustituye esos objetivos.

**Esperado:** UI e indicadores responden a acciones reales. La oferta aparece por resolución efectiva, no por esperar. Pausar detiene la simulación; volver a jugar no repite la última acción.

## 7. M04 — Objetivos, economía y recorrido

1. Al resolver un encuentro, registra remaches, reserva, equipo y oferta antes de elegir. Selecciona una opción una sola vez con teclado; comprueba la selección visible y la aplicación única.
2. Intenta avanzar con una decisión pendiente y luego resuélvela. El mensaje debe explicar el bloqueo; al confirmar debe abrirse solamente la ruta elegida.
3. En el taller registra precio y saldo, compra un elemento disponible y verifica el cambio exacto indicado por la UI. Revisa equipo/reserva, cura y sus límites. Una acción no disponible debe quedar bloqueada sin cobrar.
4. En un punto permitido, prueba una cesión y observa el efecto prestado al entorno y su bloqueo en el canal. Comprueba la devolución en la condición correspondiente del recorrido.
5. Avanza de Vivero hacia Fundición por el flujo del juego. Registra distrito, sala, carcasa, equipo y saldo antes/después del enlace. Consulta M06 para el cierre de la operación.

**Esperado:** no se duplican pagos, piezas ni compras; el progreso y distrito reflejan la sala real. Las transiciones conservan el intento y la build que corresponde. No se crea otro intento guardado para presentar una nueva etapa.

## 8. M05 — Actividades H21 y préstamos

Prerrequisitos: Refugio, sin campaña suspendida para iniciar la investigación, pista descubierta para esa investigación. Algunos retos requieren Archivo restaurado o progreso posterior; respeta el bloqueo anunciado.

1. Abre «H21–H24 · Actividades opcionales». Selecciona una entrada habilitada y verifica título, objetivo, equipo temporal y requisito.
2. Pulsa «Entrar con equipo temporal» y espera a que deje de indicar preparación. Verifica que controlas el préstamo mostrado y que no aparecen dos cámaras activas compitiendo por la imagen o el audio.
3. En una investigación consulta principio y después solución completa. Esto no debe impedir el registro. Pulsa «Confirmar equipo temporal y continuar», supera los dos combates, usa E junto a sus salidas y confirma el siguiente tramo/taller cuando se ofrezca.
4. Resuelve la cámara con su mecanismo real; para Fundición sigue M09. Para Investigación Vivero 01, la solución indica tres impactos originales de aguja en un nodo y un arco real, además de neutralizar objetivos.
5. Confirma «Confirmar registro único» cuando esté disponible y regresa al Refugio. Comprueba el registro cosmético y que el préstamo desaparece de tu equipo permanente y reserva. No debe aportar remaches ni poder permanente.
6. Repite una actividad ya registrada si está permitida: no debe producir otro pago o duplicar su registro. Prueba también volver al último punto seguro y devolver el préstamo antes de completarla, y reanudar por su control visible.

**Esperado:** objetivos y contador reales, devolución íntegra del préstamo, controles sin listeners aparentes duplicados y una sola sesión controlable. Durante una actividad puede existir la sesión original inactiva junto al host temporal: el mero recuento de componentes no demuestra duplicación. Al salir no debe quedar otro host activo ni otro intento de campaña.

## 9. M06 — Final de expedición y regreso

1. Completa el recorrido de Encender la Fundición y su guardián. Resuelve la oferta pendiente.
2. Sigue la fase de las tres válvulas seguras; usa el control «Volver al recinto seguro y abrir válvulas» si es el que presenta el estado actual.
3. Antes de abrir las tres válvulas, comprueba que no se declara restaurado el distrito solo por derrotar al guardián o volver al Refugio.
4. Abre las válvulas y usa «Confirmar restauración y regresar al refugio» cuando proceda.
5. Comprueba Mapa, Diario, desbloqueos, resumen de retorno, audio y estado del intento. Sal y entra de nuevo como en M08 para confirmar persistencia.

**Esperado:** la restauración se confirma una sola vez después de los requisitos y el guardado; un regreso o suspensión no equivale a restauración. La presentación refleja el resultado real y no repite recompensas al volver a abrir un panel.

## 10. M07 — Suspensión, bloqueo H25 y sustitución

1. En un punto seguro de campaña, anota operación, sala/etapa, oferta/ruta, remaches, integridad, carcasa, canales, cesión, reserva y reliquias. Usa «Guardar en este punto seguro» y después «Guardar y volver al refugio». Conserva captura del mensaje de confirmación.
2. En el Refugio abre actividades e intenta seleccionar una investigación. La solicitud debe quedar bloqueada por la existencia del intento de campaña. No exijas un mensaje concreto: el panel actual puede mostrar un requisito genérico. Registra si el motivo resulta confuso.
3. No debe aparecer un préstamo ni empezar una segunda actividad; cerrar el panel no debe cambiar el intento, equipo, recursos o guardado por esa solicitud rechazada. Otras acciones legítimas, como guardar una lectura, pueden cambiar el archivo: compáralo antes/después de esta solicitud aislada.
4. En Expediciones pulsa «Reanudar el mismo intento». Compara los datos anotados: debe reconstruirse el mismo punto seguro y conservar la build, no crear una expedición nueva. Reanudar puede mostrar una pausa segura; confirma con la UI correspondiente.
5. Para verificar sustitución, suspende otra vez y elige iniciar una operación distinta. **Prueba primero Cancelar**: debe conservarse todo. Aceptar reemplazo consume deliberadamente el intento anterior; haz esa parte solo si decides sacrificar ese intento protegido por una copia. Conserva el perfil permanente.
6. Tras finalizar correctamente la campaña o retirarla mediante su confirmación visible, verifica que una actividad permitida vuelve a poder iniciarse. No retires la campaña solo para desbloquear la prueba si deseas conservar ese intento.

**Esperado:** prevalece H25: no iniciar actividades sobre una campaña suspendida. Cambiar carcasa para el próximo intento no altera la carcasa del suspendido. Un intento derrotado pendiente de guardar no se revive mediante Reanudar.

## 11. M08 — Guardado, cierre y recuperación de checkpoint

1. Desde un punto seguro realiza el guardado y anota su confirmación y datos como en M07. Copia el archivo y `.bak` fuera del proyecto cuando no se esté escribiendo.
2. Abre F10 y recorre la confirmación de salida. Si avisa que estás entre puntos seguros, debe explicar la vuelta al último checkpoint y la pérdida del avance posterior. Prueba Cancelar antes de confirmar.
3. En el Editor no presupongas que «Salir» cerrará el proceso como en un ejecutable. Tras guardar y confirmar la salida permitida, detén Play con el botón del Editor. Abrir de nuevo H17_Inicio y pulsar Play debe leer la misma partida; detener Play no sustituye la prueba del diálogo de salida.
4. Entra, reanuda desde el Refugio y compara operación, checkpoint, oferta, rutas, economía, cesión y equipo. Recorrer un encuentro ya resuelto no debe renovar su recompensa ni tienda.
5. Comprueba la tarjeta de continuidad: «Última escritura confirmada» significa una escritura real; «Intento suspendido» no significa restauración; un registro presente no significa una recompensa nueva. Si aparece error, conserva la sesión y el último archivo válido.

**Esperado:** recuperación consistente del último punto permitido, sin duplicar recursos. No se promete guardar cada instante de combate. La prueba de corte abrupto, archivo corrupto o escritura fallida necesita un perfil desechable y un procedimiento asistido separado; no se hace sobre tu progreso real en esta guía.

## 12. M09 — Fundición: reproducción y observación de la intermitencia

### Qué está y qué no está demostrado

El caso pendiente observado fue `FoundryFourRealPulsesAllowTheResearchCommit`, en **Investigación Fundición 01**, esperando «canonical mechanism and chamber». Hubo una suite GUI 39/40 antes y otra 39/40 después del arreglo de precisión; posteriormente dos suites GUI pasaron 40/40, el caso individual 1/1 y la secuencia FailedReward/Foundry/FourGrids 3/3. Esto no demuestra la causa completa del timeout ni autoriza declararlo resuelto.

Se corrigió aparte una pérdida de pulso reproducible en EnvironmentalCycle al subdividir el tiempo: pasos de 1/195 s daban tres pulsos. La regresión de pasos entre 1/30 y 1/600 s pasa ahora. StageASession llama al ciclo desde FixedUpdate: no debe atribuirse el timeout completo al framerate de Game View sin evidencia.

### Recorrido manual

1. Reúne la pista visible de Fundición junto al relé mediante E, si aún falta. Vuelve al Refugio y finaliza/retira correctamente cualquier campaña que bloquee actividades, conservando previamente su progreso según M07.
2. Abre actividades, elige **Investigación Fundición 01**, semilla **21002**. No selecciones Fundición 02 ni Horno abierto como sustitutos: tienen condiciones distintas. Captura el equipo y objetivo mostrados.
3. Entra con equipo temporal, consulta principio y solución y confirma. Completa los dos combates de manera normal; E en las salidas, confirmando el tramo siguiente cuando se ofrezca. En la cámara final neutraliza los objetivos y comprueba que eliminarlos no basta para confirmar el registro.
4. Con Brasa cedida, apunta la aguja a una rejilla y dispara un impacto original. Sal de su triángulo y deja completar el ciclo **sin abrir pausa ni paneles durante la observación**. Graba desde antes del impacto.
5. Según el GDD, página 10, hay aviso de 0,8 s, fase activa de 2 s y un pulso de 6 de daño cada 0,5 s, seguido de recuperación de 3 s. No te quedes dentro para contar daño salvo que elijas expresamente una prueba de riesgo. Si los cuatro pulsos no tienen señales visuales/auditivas distinguibles, anota «recuento no observable»: no los deduzcas solo por duración o por ver un color activo.
6. Con mecanismo y objetivos resueltos, debe habilitarse la confirmación del registro. Abre el panel con Esc si corresponde al estado y pulsa «Confirmar registro único». Regresa y comprueba préstamo devuelto y registro único.
7. Realiza hasta tres recorridos manuales dirigidos si no aparece el fallo: uno desde una sesión Play nueva, otro después de regresar de otra actividad permitida en la misma sesión y otro reanudando el punto seguro disponible de la investigación. No fuerces una escritura fallida para imitar el nombre FailedReward del test. Anota cada resultado; tres pases no cierran una intermitencia.

### Si el mecanismo no permite terminar

1. Antes de pausar o intentar otro impacto, graba el estado, objetivo, enemigos restantes, equipo, rejilla, mensaje y tiempo transcurrido. Si sigue bloqueado unos 30 s sin pausa y con los objetivos resueltos, registra el bloqueo; esto es una observación manual, no un cambio del timeout de tests.
2. Distingue: Game View sin foco o congelada; pausa/panel visible; enemigos u objetivo aún pendientes; impacto que no alcanzó la rejilla; ley/equipo distintos; o ciclo aparentemente completado sin habilitar registro.
3. Conserva Console y Editor.log completo. Si es necesario, pausa después de la captura para preservar la situación; no reinicies, vuelvas al Refugio, cambies el equipo ni cierres Unity antes de recoger evidencia. No cambies timestep, resolución o calidad para hacer desaparecer el fallo.
4. Solicita diagnóstico asistido de solo lectura sobre esa sesión. Los valores reales relevantes son `ActivitySession.RoomIndex`, `Phase`, `Paused`, `PanelOpen`, `Elapsed`, `Player.Integrity.Value`, `Devices[i].Cycle.Phase`, `TotalPulses`, `Remaining`, y los estados de H21TrialJourney `Awaiting`/`ProgressValue`; también el equipo y el indicador interno kitBroken. No todos estos valores aparecen en el Inspector normal: requieren lectura asistida, sin añadir gameplay ni escribir propiedades.
5. Compara reloj de frames, ticks físicos y esos estados antes de atribuir una causa. Si faltan datos, deja la causa como NO AISLADA. Un solo éxito posterior no invalida el bloqueo capturado.

La ruta manual comprueba el comportamiento del jugador; no reproduce literalmente el fixture, que elimina enemigos y aplica impactos mediante llamadas internas. Si no se reproduce manualmente, sigue abierta la posibilidad de aislamiento/orden del fixture. Cualquier ejecución dirigida adicional del test se planificará según nueva evidencia; no hace falta repetir ahora baterías completas.

El contador de esta investigación puede mostrar un objetivo 0/1: no es un contador obligatorio de pulsos 0/4. En la sesión auditada el log completo fue `Logs/Editor.log` del proyecto; si tu apertura usa otra salida, comprueba la ruta indicada por Unity. La ruta habitual de Windows es `%LOCALAPPDATA%/Unity/Editor/Editor.log`. Guarda la copia correspondiente a la sesión en que aparece la incidencia, junto con el vídeo y la hora.

## 13. M10 — Audio, presentación y transiciones

1. Escucha portada, entrada al Refugio, interacción, inicio de actividad, disparo/canal, mecanismo, resolución, guardado y retorno. Registra qué señales son audibles; no supongas que cada estado tiene un sonido propio.
2. Tras varios ciclos Refugio → actividad → Refugio, una misma acción no debe sonar varias veces ni dejar audio de una actividad cerrada. La música/ambiente deben corresponder al contexto y no tapar avisos importantes.
3. Comprueba en Hierarchy/Inspector, sin deshabilitar componentes, que hay un único AudioListener activo y habilitado. Una cámara inactiva con su listener no es un segundo listener audible. Anota cualquier mensaje de listeners múltiples en Console.
4. Durante enlaces de distrito, inicio de préstamo y reanudación, comprueba cámara, carga/preparación, controles y tarjetas: sin flash de estado antiguo, jugador controlable por duplicado, panel de otra actividad ni transición que pague otra vez una recompensa.
5. Repite lectura de objetivos a texto 150 % y destellos reducidos. Los avisos deben seguir distinguiéndose por forma/texto además de color, sin recortes que oculten la acción necesaria.

**Esperado:** presentación, animación y audio coherentes con hechos reales. La observación estética y la claridad para el jugador requieren criterio del director; las pruebas automáticas no las certifican.

## 14. M11–M12 — Cobertura condicionada y pruebas asistidas

- **M11, progreso avanzado:** cuando el perfil lo habilite, recorre Embalse, Archivo, Abrir el Vivero e Interrumpir Quietud desde Expediciones. Repite objetivo, extracción, checkpoint, economía y retorno con sus reglas reales. No abras Corazón por edición de flags ni consideres restaurado un servicio sin su confirmación. Si no se alcanza ese progreso en esta sesión, registra el tramo pendiente, no APROBADO.
- **M12, errores deliberados:** corrupción del archivo, recuperación desde `.bak`, fallo de escritura y derrota con escritura pendiente requieren un perfil desechable y preparación asistida que preserve el original. La evidencia automatizada ya existente no equivale a intervención manual. Su preparación no se ejecuta ni autoriza implícitamente al seguir los pasos normales de esta guía.
- Las investigaciones/prototipos marcados PROPUESTA_NO_APROBADA requieren decisión de diseño del director aparte de su QA técnico. No se cambia el GDD para dar por válidas disposiciones provisionales.

## 15. Registro de resultados y criterio de cierre — director

Crea un registro fuera de Assets, por ejemplo en una subcarpeta nueva de `D:/Unity/H29.1-fase2-evidence`, y conserva los originales automatizados en `limpieza-estabilizacion-20261109`. No sobrescribas XML/logs anteriores.

| Caso | Estado inicial | Evidencia que debe completar el director |
|---|---|---|
| M01 Portada/opciones/foco | NO COMPROBADO | Vídeo o capturas; perfil y resoluciones |
| M02 Movimiento/Refugio/interacciones | NO COMPROBADO | Controles utilizados y retorno del foco |
| M03 Combate | NO COMPROBADO | Avisos, esquiva, daño y canales reales |
| M04 Objetivos/economía/recorrido | NO COMPROBADO | Saldos, equipo y decisiones antes/después |
| M05 Actividades/préstamos | NO COMPROBADO | Registro único y devolución del préstamo |
| M06 Restauración/retorno | NO COMPROBADO | Requisitos y persistencia confirmados |
| M07 Suspensión/reanudación/reemplazo | NO COMPROBADO | Mismo intento; rechazo H25; cancelar sustitución |
| M08 Guardado/checkpoint | NO COMPROBADO | Copias, mensajes y comparación tras volver a Play |
| M09 Fundición | PENDIENTE — causa no aislada | Resultado por intento; vídeo/log y estado del bloqueo si aparece |
| M10 Audio/presentación/transiciones | NO COMPROBADO | Escucha real, legibilidad y listeners activos |
| M11 Progreso avanzado | SEGÚN PRERREQUISITOS | Tramos realmente jugados y pendientes |
| M12 Errores deliberados | NO EJECUTADO MANUALMENTE | Preparación asistida separada, si se decide realizar |

Usa APROBADO MANUALMENTE, FALLIDO, BLOQUEADO POR PRERREQUISITO o NO COMPROBADO y añade fecha, pasos exactos, esperado/observado y archivos de evidencia. No conviertas un caso bloqueado o no jugado en aprobado por referencia a un test.

**Intervención necesaria:** el director debe realizar y registrar M01–M10, decidir y cubrir M11 según el perfil, decidir la comprobación manual asistida de M12 y resolver la aceptación de los elementos provisionales. La captura de una incidencia de Fundición requiere mantener la sesión disponible para análisis. La aprobación integral solo puede emitirse después de revisar esa evidencia y las incidencias abiertas; esta guía no la concede.

## Fuentes locales contrastadas

- GDD v1.1: `D:/Unity/ArchivoNoSpark/GDD-v1.1-Historico-20261113/GDD_NO_SPARK_IS_YOURS_v1_1_texto.md`, reglas de infraestructura Brasa y préstamos; el PDF original conserva autoridad.
- `Assets/Settings/InputSystem_Actions.inputactions` y `Assets/NoSpark/Core/Runtime/StageInput.cs`: bindings reales.
- `Assets/NoSpark/H17Gameplay/Runtime/AlphaState.cs`, AlphaApplication.cs y CinematicTitleView.cs: escenas y menús.
- `Assets/NoSpark/World/Runtime/TramaRefuge.cs`: estaciones y entrada a expediciones.
- `Assets/NoSpark/Operation/Runtime/OperationDirector.cs` y OperationDirector.H25H29.cs: guardado, continuidad y eventos CampaignSnapshotChanged/CampaignCueCommitted.
- `Assets/NoSpark/H21Gameplay/Runtime/H21Catalog.cs`, H21Experience.cs y H21TrialJourney.cs: requisitos, préstamo, objetivos y confirmaciones.
- `Assets/NoSpark/Core/Runtime/EnvironmentalDevice.cs`: ciclo del mecanismo; StageASession.cs: actualización física.
- `Assets/NoSpark/H21Gameplay/Tests/PlayMode/H21ActivityTests.cs`: alcance exacto del caso de Fundición.
- `Documentation/Technical/H29_1_LIMPIEZA_Y_ESTABILIZACION.md`: resultados, hashes, limitaciones e inventario de cambios existentes.
