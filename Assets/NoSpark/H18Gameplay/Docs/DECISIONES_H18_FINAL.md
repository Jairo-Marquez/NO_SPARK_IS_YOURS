# H18 — decisiones ejecutadas bajo delegación de dirección

El usuario indicó: «Te dije que te daba el control total,  acaba el hito por tu cuenta,  confio en ti». Esta delegación posterior se utiliza para resolver los planos y parejas que el dictamen anterior mantenía pendientes. Son decisiones de implementación de esta revisión, NO citas ni modificaciones del GDD. No implica haber pasado pruebas o publicar en main.

## Quinta operación: Interrumpir Quietud

Requiere las cuatro restauraciones realmente persistidas. Reutiliza Vivero (7 encuentros, taller tras el cuarto y Jardinero) → Fundición (mismo bucle y Campana). Conserva integridad, bastidor, dinero y ley/trazado/canal sellado; renueva la revisión de cada distrito. Añade cuatro salas del Corazón, incluyendo a Quietud en la cuarta. Total: 20 encuentros, dos talleres de equipo. El tramo final es fijo, sin recompensas de ramas ficticias.

| Sala Corazón | Perfil nuevo | Objetivo | Amenazas |
|---|---|---|---|
| 1 · Cierre de cobre | Heart01.asset | Rescate, tres cierres y salida | Podador, Remachador, Sembrador |
| 2 · Conmutación de cerámica | Heart02.asset | Desconexión, cobertura/instalación/núcleo y extracción | Escudero, Remachador, Artillero |
| 3 · Galería de pulso | Heart03.asset | Combate | Sembrador, Podador, Prensa, Artillero |
| 4 · Núcleo de Quietud | Heart04.asset | Guardián 6000 integridad y elección segura | Quietud, dos patrones concurrentes |

Los perfiles son ScriptableObjects nuevos de H18Gameplay, con .meta y referencias reales a HeartScenario.cs. No se modifica ninguna escena o perfil histórico. Los cuatro trazados tienen controles de geometría y dos fuelles en Cruce/Borde. La tabla BellowsLayouts contiene 68 claves únicas y conserva las 72 filas de cobertura (64 anteriores + ocho de Corazón); los cuatro casos duplicados de guardianes compartidos no se eliminan del diagnóstico.

## Quietud: tres parejas aprendidas

| Integridad | Pareja | Parámetros reutilizados |
|---|---|---|
| Más de 4000 | Cono de Campana + semillas de Jardinero | Cono: aviso 0,6 s, alcance 3, semicono 50°. Semillas: aviso 0,8 s, dos posiciones, radio 0,75 |
| 4000 a más de 2000 | Anillo de Bomba madre + repetición de Archivista | Anillo: aviso 1,05 s, abertura ±30°, pasos 15°, velocidad 150 px/s. Repetición: muestras separadas 0,57 s, aviso 1 s y tiros separados 0,42 s |
| 2000 o menos | Franja de Campana + carga de Jardinero | Franja 0,65 de ancho, aviso 1 s, tres golpes con nuevo aviso. Carga recta: aviso 0,8 s, 260 px/s durante 0,62 s |

Las fronteras 4000/2000, el emparejamiento, su orden y los planos son elecciones delegadas, no reglas previamente cerradas en el documento original. Las geometrías/timings de los ataques proceden de FoundryEnemy, GardenEnemy, MotherPump y ArchivistGuardian/ArchiveMachine. No se añaden leyes elementales.

Cada cambio dura un segundo de simulación activa. Desactiva los avisos de la pareja anterior y retira sus proyectiles hostiles, conservando los proyectiles del jugador, la cesión y la protección de postura. El reloj de transición no se alarga por la interrupción de postura. No se concede invulnerabilidad al jefe. Los patrones respetan paredes y barridos de movimiento; balance y legibilidad real aún requieren Unity.

## Victoria, guardado y epílogos

La derrota real de Quietud solo se registra al guardar el punto seguro final. Un fallo de escritura revierte el indicador permanente y conserva el checkpoint anterior. El pago del guardián usa la misma economía Beta, con idempotencia de sus IDs; no se añade una wallet.

Tras resolver la recompensa, E junto a la salida abre circulación/conservación. El panel bloquea movimiento, tiene scroll a 100–150 % y confirma mediante OperationDirector. La elección y el cierre del intento se escriben antes de anunciar el epílogo. Si falla el guardado, la elección anterior y el intento se conservan. Una carga no vuelve a emitir la ceremonia. El epílogo puede consultarse o cambiarse desde el refugio sin repetir campaña ni quitar piezas.

La presentación tiene texto y gráficos nativos distintos aunque no haya PNG/WAV. Los 48 IDs visuales y el bus de 24 cues siguen siendo el contrato opcional de LAPTOP. No se han inventado archivos en sus carpetas. Su ausencia no impide la campaña; no se afirma importación o audio comprobados sin sus archivos y sin Editor.

El sobre de guardado usa versión 7 para intento final/victoria/elección; sigue leyendo 1–6. Los valores nuevos se añaden al final de los enums. Se preservan los cuatro flags de servicio y se rechazan elecciones futuras sin sobrescribir el principal con un backup antiguo.

## Evidencia y límite de esta entrega

Existen 146 casos H18 escritos: 136 EditMode y diez UnityTests. Incluyen 20 encuentros acelerados para comprobar conexiones (no para medir dificultad), cuatro salas, fronteras de fase, limpieza selectiva de proyectiles, victoria fallida/reintentada, elección fallida, carga sin señales repetidas y ambos finales.

Aquí se ejecutaron verificación SHA/GUID, parser C#, modelos geométricos y preflight de incorporación en copia limpia. Unity, las 146 pruebas, el build Windows y smoke siguen NOT_RUN hasta obtener sus resultados reales. El build y el ejecutor están preparados; eso no equivale a ejecutarlos ni cierra G4/G5.
