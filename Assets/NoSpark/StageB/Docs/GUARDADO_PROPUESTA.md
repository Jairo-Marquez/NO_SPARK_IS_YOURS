# Preparación del guardado — propuesta, no implementación

B1 no escribe partidas, perfiles, preferencias ni resultados en disco. El resultado anterior y los canales elegidos solo viven en memoria durante Play. Este documento especifica los datos que deberán conservar futuras entregas; no es una API de guardado terminada.

## Versión e identidad

Propuesta de `schemaVersion: 1`, `catalogVersion: "gdd-1.1-b1"`, `rulesVersion: "b1.1"`. Validar las tres antes de restaurar. No aceptar silenciosamente catálogos desconocidos ni usar índices del enum como única identidad. Una migración posterior debe ser explícita y probada; no se implementa ninguna en B1.

IDs de piezas implementados en `AbilityCatalog`:

| Tipo | IDs |
|---|---|
| Activador | `trigger.manual`, `trigger.paso`, `trigger.aguja` |
| Forma | `shape.dardo`, `shape.halo`, `shape.abanico`, `shape.lanza` |
| Efecto | `effect.neutral`, `effect.chispa`, `effect.escarcha`, `effect.resina` |

Convención propuesta para entidades:

- Intento: GUID persistente generado al comenzar el futuro intento, distinto de los GUID de Unity.
- Escenario B1: `b1-comparison-v1`, ya serializado en `TrialScenario.stableId`.
- Sala: ID de instancia del intento + ID de plantilla. El ensayo A puede usar `a-trial-v1/room/0..2`.
- Canales: `channel.a`, `channel.b`. Protagonista: `player`.
- Enemigo: ID de sala + `/enemy/` + índice de aparición. El índice ya es estable en los ensayos y no se reutiliza para otra entidad.
- Aparato: ID de sala + `/conductor/0..1` o `/valve/0..1`, más el trazado confirmado. Las válvulas B1 ya exponen su ID compuesto de escenario e índice en runtime. Al implementar partidas se completará el prefijo de instancia.
- Ejecución: ID de intento + contador monotónico de 64 bits. Conservar el siguiente contador; jamás usar `GetInstanceID()` ni volver a empezar en cero al cargar.
- Proyectil: ID de ejecución + índice de proyectil. Abanico usa un ID de ejecución común y tres índices distintos. Actualmente esos índices futuros no se serializan; la identidad común de ejecución sí está implementada.
- Vínculo: ejecución causante + objetivo preparador; referencias a ambos IDs de enemigo.
- Objetivo de ensayo: ID de sala + `/objective/eliminate`; tipo `objective.eliminate`. Rescate/desconexión no se definen todavía como sistemas implementados.

Los GUID de `.meta` resuelven recursos del catálogo; no sustituyen la identidad persistente de una instancia de enemigo o disparo. La versión de geometría debe conservar posiciones y trazados reales para no regenerarlos de forma distinta.

## Estado de intento que deberá persistirse

| Sistema | Datos mínimos |
|---|---|
| Flujo | Sala actual, fase, salas resueltas, entrada/salida habilitadas, tiempo de simulación, resultado ya registrado |
| Canales | IDs de piezas, sello y casilla reservada, carga/capacidad/regeneración, recarga restante; no derivar carga a partir del tiempo de pared |
| Cesión | Ley, canal fuente, trazado, revisión utilizada, decisión aplicada a cada sala pendiente/resuelta |
| Protagonista | Posición, apuntado, integridad, protección postimpacto, esquiva en curso/dirección/tiempo, recarga de esquiva y aguja |
| Enemigos | ID/tipo, posición, vida, muerto/activo, fase IA, objetivo, dirección fijada, aviso/recuperación/carga restantes, reloj local de movimiento |
| Estados | Chispa y duración; Escarcha y duración; Resina y duración; enlaces de Puente, extremos, ejecución y duración |
| Proyectiles | Ejecución, canal/forma, procedencia, bando, efecto/daño, índice, posición/dirección, velocidad y alcance restante; no guardar referencias Unity vivas |
| Conductores | Contador compartido, fase, aviso/recuperación restantes, IDs de ejecuciones ya aceptadas por pareja, marca de aviso recién iniciado |
| Válvulas | Fase, duración de charco o recuperación, ejecuciones aceptadas, marca de activación recién iniciada |
| Reacciones | Conjunto ejecución/objetivo ya reaccionado; contactos originales de Aguja ya procesados |
| Objetivo | Tipo, objetivos pendientes, completado, resolución confirmada; muertos no reaparecen al cargar |
| Métricas | Daño personal/ambiental, bajas y registro de ensayo, si se decide conservarlos |
| UI temporal | No persistir borradores como estado confirmado; descartar la previsualización pendiente o versionarla por separado |

La ralentización efectiva se reconstruye desde estados y vínculos activos; no se guarda una suma. La penalización ambiental del protagonista se recalcula contra los charcos restaurados. Los temporizadores no avanzan por el tiempo transcurrido fuera del juego.

## Punto de captura y restauración propuesto

Capturar al terminar un paso completo de simulación: daño, reacciones, activaciones, contactos y muerte/resolución deben quedar confirmados antes de la foto. No capturar a mitad de `ResolveHit`, de la confirmación de cesión o entre los proyectiles de un contacto simultáneo. Una activación Paso pendiente debe haberse consumido o quedar representada con ID/tiempo si se permite otro punto de captura.

Restaurar con la simulación detenida: validar esquema y catálogo; crear geometría; crear entidades por ID; restaurar estados, proyectiles, aparatos y deduplicadores; reconstruir vínculos/avisos; resolver referencias; reanudar desde el mismo paso. No ejecutar de nuevo una reacción, conceder una recompensa, consumir una revisión ni volver a generar enemigos por el mero hecho de cargar.

Antes de B con guardado real faltan DTOs, serializador, captura/restauración, escritura atómica, respaldo, gestión de archivos corruptos, migraciones y pruebas de round-trip. Las pruebas futuras deberán suspender durante un aviso de arco, un charco, una esquiva y un Puente, y comprobar exactamente tiempos, identidades y deduplicación al reanudar. El esquema de perfil permanente seguirá separado del intento; B1 no implementa progresión permanente ni economía.
