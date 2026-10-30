> La organización y migración vigentes se describen en `CORRECCION_B1.md`: runtime compartido en Core y perfil concreto en StageB/Runtime. La sección de organización inferior documenta la entrega anterior.

# Reglas y arquitectura de B1

## Catálogo compartido

`AbilityCatalog` es la fuente común de parámetros de formas, suplementos, recargas mínimas e identificadores. No hay una clase por combinación. `ChannelState` consulta explícitamente el catálogo y rechaza valores desconocidos, sin convertir formas nuevas en Halo ni activadores nuevos en Paso.

| Activador | Condición | Recarga mínima |
|---|---|---|
| Manual | Pulsación correspondiente, apuntado actual | 0,8 s |
| Paso | Final de la esquiva, origen en posición final | 1,5 s |
| Aguja | Primer contacto de la aguja básica original cuando el canal está listo | 1,2 s |

Aguja se procesa después de resolver el contacto original; A antes de B si ambos responden a ese mismo contacto. No se acumula una activación si no hay carga o el canal está en recarga. El disparo básico termina en su primer contacto. La implementación interpreta «primer impacto» como contacto físico válido con enemigo, soporte activo o muro; no requiere causar daño. El GDD no restringe esa condición a enemigos. La forma nace en el protagonista con su apuntado actual. Estos dos detalles de interpretación se hacen explícitos para revisión de diseño.

| Forma | Daño | Coste base | Recarga | Geometría |
|---|---:|---:|---:|---|
| Dardo | 20 | 12 | 0,8 s | 300 px; 320 px/s; primer contacto |
| Halo | 16 por objetivo | 20 | 2 s | Radio 60 px; un barrido por ejecución |
| Abanico | 10 por dardo | 18 | 1 s | Tres dardos a -15°, 0°, +15°; 220 px; 320 px/s |
| Lanza | 18 por objetivo | 20 | 1,5 s | Trazo instantáneo de 260 px; hasta cuatro enemigos; se detiene en muro |

Cada canal conserva 50 de carga y regenera 8/s. Recarga efectiva = máximo entre activador y forma. El fallo por carga/recarga no gasta. Abanico comparte un `HitInfo.Execution` entre los tres proyectiles; cada dardo conserva su daño (pueden acertar al mismo enemigo). Conductores y reacciones usan la identidad común para sus límites. Lanza ordena contactos por distancia; desempata enemigos por índice de aparición y no repite un objetivo. El barrido termina al cuarto enemigo; soportes atravesados reciben la misma ejecución.

El grosor provisional de Lanza es 2 px (el GDD no da grosor): el trazo y sus extremos representan el mismo barrido circular usado para colisiones. No es un proyectil de velocidad arbitraria.

## Estados, orden y procedencia

- Escarcha: -25% durante 2 s; suplemento 4.
- Resina: -15% durante 4 s; suplemento 3.
- Chispa: marca 3 s; siguiente impacto directo propio descarga 8 a otro enemigo vivo a 70 px; suplemento 6.
- Puente: Resina previa + impacto Chispa; consume Resina y enlaza al enemigo vivo más cercano a 80 px durante 1,5 s. Ambos reciben -30%, sin daño ni inmovilización. Un empate de distancia se resuelve por índice de aparición.

`StatusEffects` toma la mayor ralentización vigente, nunca las suma. El Puente no consume Escarcha; al terminar el vínculo puede seguir aplicándose Escarcha o Resina si aún duran. El vínculo acaba antes si uno de sus extremos muere. Con varias fuentes de Puente, la penalización sigue siendo 30%.

Orden: daño directo; reacción válida del catálogo (en B1 solo Puente); respuesta de una marca Chispa que ya existía al recibir el impacto; estado normal del efecto entrante, solo si no reaccionó. La marca preexistente es una respuesta al impacto directo, no una segunda reacción de la tabla del GDD. Un Puente no impide que esa marca previa responda, pero sí evita que la Chispa entrante aplique una marca nueva.

Si no existe compañero a 80 px no hay Puente válido: se conserva Resina y se aplica Chispa normal. Si el daño directo mata al preparador, no se crea un vínculo desde su cadáver. Si no existe receptor a 70 px, una marca previa conserva su tiempo restante; no se consume ni se refresca accidentalmente. El receptor secundario no recibe marca, no consume su propia marca y no activa canales.

`ExecutionHistory` limita Puente por ejecución/objetivo, incluso si una válvula vuelve a aplicar Resina antes de que otro proyectil de ese Abanico toque al mismo enemigo. Los demás impactos mantienen su daño directo, pero no añaden la marca normal del detonante a ese objetivo tras la reacción. Reacciones de otros efectos quedan fuera del catálogo B1.

`HitInfo` conserva ID, bando, origen, daño, efecto y, para habilidades, canal A/B y forma. La descarga secundaria conserva el ID de origen con `HitSource.SparkDischarge`. `BridgeLink` conserva ese ID y los dos objetivos. Aguja solo acepta `Needle` propio; válvulas y conductores solo aceptan impactos originales habilitados por `CanCharge`. Arcos, descargas y vínculos son terminales.

## Leyes y cesión

`DonationState` admite Neutro (conservar), Chispa o Resina. Guarda un único canal de origen y una única ley. Valida antes de modificar sellos/ley/trazado/revisión. Cambiar efecto y trazado juntos consume una sola revisión cuando se usa el flujo de taller. El método booleano previo sigue disponible para A y sus pruebas.

Los borradores del panel son copias independientes; cambiar piezas o ley no modifica el estado confirmado. Confirmar sella solo el efecto; la forma y el activador se conservan, y el suplemento se elimina. Recuperar lo devuelve a su propia casilla, sin sistema de reserva ni tienda añadido.

- Chispa reutiliza las dos parejas y la lógica A: tres impactos válidos distintos por pareja, aviso 0,8 s, arco terminal 18, recuperación 2,5 s. Una ejecución no carga ambos extremos ni vuelve a cargar la misma pareja en otro ciclo.
- Resina usa dos válvulas alternativas: un impacto original de cualquier bando produce un charco de radio 45 px durante 4 s; después hay 4 s de recuperación. No acumula impactos pendientes. Aplica Resina personal a enemigos mientras pisan el área (queda su duración restante al salir); reduce el movimiento normal del protagonista un 25% mientras solapa el charco. Conserva el recorrido/tiempo de esquiva del GDD. La válvula no aplica daño ni activa canales.

El GDD no especifica aviso previo para Resina: el área tiene un contorno discontinuo de referencia, se rellena y pasa a borde continuo al activarse. La duración de recuperación se cuenta después de terminar el charco. Son interpretaciones explícitas, sin cambiar cifras de diseño.

B1 habilita exactamente dos aparatos compatibles y ninguna otra zona peligrosa ambiental; así el máximo de dos volúmenes se respeta por construcción. Las otras leyes están apagadas. Este límite no constituye todavía un planificador general para futuras salas con más aparatos o peligros locales.

## Reutilización y organización

Se reutilizan `StageASession`, `StageInput`, `StagePhysics`, `StageVisuals`, `StageHUD`, `PlayerActor`, los tres `EnemyActor`, `ProjectileActor`, `ConductorPair`, sus prefabs, material URP existente, imagen provisional y asset Input System. No se duplican controladores, resolutores ni la aplicación completa de A.

Nuevos sistemas compartidos: `AbilityCatalog`, `StatusEffects` / `ExecutionHistory` / `ResinValveState`, `BridgeLink`, `ResinValve` y `TrialScenario`. Se mantienen en el ensamblado y carpeta Runtime existentes para evitar mover tipos referenciados y crear dependencias circulares entre A y B. `Core` no aporta aquí una ventaja concreta.

`StageB/Data` contiene un perfil B1 y geometría de comparación; `StageB/Scenes` su escena; `StageB/Editor` el acceso/validador; `StageB/Tests/Editor` sus pruebas; `StageB/Docs` esta documentación. Arte y prefabs se referencian desde A; no se crean copias ni carpetas vacías.

## Compatibilidad y migración

No se movieron ni eliminaron archivos, clases o ensamblados existentes. No se modificó ningún `.meta` existente. No hay migración manual.

Enums conservados: Manual=0, Paso=1; Dardo=0, Halo=1; Neutro=0, Chispa=1, Escarcha=2. Añadidos: Aguja=2; Abanico=2, Lanza=3; Resina=3. Los demás enums permanecen intactos.

`StageAConfig` añade `comparison` (null por defecto), `effectA` (Chispa) y `effectB` (Escarcha). Con `comparison == null` se mantiene el flujo A de tres salas y revisión única. Su asset y escena originales no se reserializan. B1 utiliza otro asset con perfil de comparación y Resina en B. `HitInfo` añade parámetros opcionales, conservando todas las llamadas previas; es un estado runtime, no un asset serializado.

Dos correcciones comunes acompañan la ampliación: se conserva el temporizador de Chispa cuando falta receptor y el desempate del receptor prioriza distancia antes de índice. A conserva controles, valores iniciales, geometrías y flujo. Su ausencia de regresiones en ejecución requiere la prueba en Unity indicada en el documento de validación.
