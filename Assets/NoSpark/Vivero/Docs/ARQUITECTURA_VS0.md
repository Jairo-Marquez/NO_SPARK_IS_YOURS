# Arquitectura de Vivero VS0

La implementación amplía el flujo compartido mediante un perfil opcional. `StageASession.journey == null` conserva el recorrido A o la comparación B1; las escenas, perfiles y pruebas anteriores permanecen sin editar. Se modifican solamente dos scripts existentes de Core: `StageASession` y `StageHUD`, manteniendo íntegros sus `.meta`.

## Responsabilidades

| Elemento | Responsabilidad |
| --- | --- |
| Core/JourneyDefinition | Contrato de recorrido: salas, ubicación del taller, textos y validación. Sin referencia a Vivero ni StageB. |
| Core/JourneyProgress | Estado puro y único del recorrido: confirmación, combate, resolución idempotente, salida, taller, derrota y reinicio. No hay reloj ni persistencia. |
| Core/StageASession | Reutiliza movimiento, impactos, habilidades, daño, cesión, IA, pool de proyectiles y construcción/limpieza de salas. Delega únicamente el progreso cuando existe un perfil de recorrido. |
| Core/StageHUD | Presenta progreso, instrucciones, planos de las dos salas siguientes y cierre. El panel de Vivero reutiliza las piezas iniciales; B1 conserva su catálogo de ensayo. |
| Vivero/ViveroJourney | Perfil concreto de cuatro encuentros y taller después del segundo. Utiliza el contrato ComparisonScenario existente. |
| Vivero/ViveroSafety | Comprueba límites geométricos, hasta ocho enemigos, clases de enemigo disponibles, puntos seguros y dos parejas por trazado. |
| Vivero/Data | Cuatro perfiles TrialScenario del tipo existente de StageB y un ViveroJourney que los ordena. No se duplica la implementación de las salas de comparación. |
| Vivero/Scenes | Escena de entrada con sesión y referencias serializadas completas a los recursos originales. |
| Vivero/Editor | Abrir escena y validar dependencias sin escribir configuración. |
| Vivero/Tests/Editor | Máquina de estados, assets/geometría, recorrido completo, taller, derrota y reinicios. |

`NoSpark.Vivero` referencia Core. Los cuatro perfiles son instancias serializadas del TrialScenario ya disponible en StageB; ese vínculo de datos no introduce una dependencia Core → StageB. Los tests de Vivero referencian StageB para crear copias temporales de sus perfiles. Se añaden tres ensamblados: runtime, Editor y tests de Vivero; se conservan los seis previos.

## Ciclo de vida

La entrada crea la instancia de jugador y las dos reservas iniciales. Confirmar crea el primer encuentro. Una resolución se registra una vez, apaga peligros y restaura cargas/recargas sin curar. La salida solo se acepta tras resolver y cerca del rombo; el recorrido no avanza mediante temporizadores.

Cambiar de sala desactiva la raíz anterior inmediatamente y la destruye con el ciclo normal de Unity. Se reutiliza el jugador y se teletransporta a la entrada; se vacían historiales, enemigos, conductores, válvulas, puentes y efectos de la sala. Los proyectiles se retiran antes de reconstruir; los del pool permanecen inactivos y pueden reutilizarse. No se crean cámaras, HUD o EventSystem por sala.

El taller se construye como espacio seguro sin enemigos, coberturas ni aparatos. Usa el mismo DonationState que A/B1: el borrador no toca el estado confirmado y la validación se realiza antes de mutar la cesión. Mantener no gasta revisión; cambiar efecto o trazado consume una. F confirma una sola vez y continúa al tercer encuentro. No hay retorno a salas resueltas.

Al salir de la cuarta sala se recupera la cesión y se detiene el recorrido. Derrota también detiene peligros y recupera el efecto. R crea un recorrido y una cesión nuevos y restaura el perfil inicial. La comparación B1 conserva su comportamiento de repetir la decisión anterior porque no activa JourneyProgress.

## Datos y diseño

Se reutiliza el perfil `StageA_Default.asset` por referencia de lectura: 100 integridad, 150 px/s, aguja y esquiva originales, carga independiente 50 y regeneración 8/s. No se copió ni alteró ningún valor de combate. Los enemigos conservan sus estadísticas, avisos e IA; solo cambian posiciones, combinaciones y coberturas de las cuatro salas nuevas.

La composición elegida es 5/6/7/8 enemigos, 26 en total, sin Artilleros en Vivero. El límite es ocho simultáneos y dos parejas de infraestructura. Son datos provisionales del slice, no un compromiso de balance. Los dos trazados son prediseñados y sus posiciones reales se previsualizan en el bastidor.

## Evidencia y alcance de validación

La carpeta externa `Entrega` del incremental contiene inventario con huellas antes/después, diff de los dos scripts, respaldo de esos scripts, resultados estáticos reproducibles y listado individual de las 66 pruebas pendientes. Las comprobaciones estáticas abarcan hashes, `.meta`, GUID, referencias YAML/fileID, ensamblados y sintaxis C# mediante tree-sitter. No equivalen a compilación C#, importación AssetDatabase ni ejecución de NUnit.

No hay Unity ni compilador C# disponible en el entorno de autoría. Por tanto el resultado real de los 29 casos nuevos y la regresión de los 37 anteriores es **NO EJECUTADO**. Tampoco se afirma haber recorrido Vivero manualmente, medido 10–15 minutos o certificado A/B1 sobre este código. La suite y las instrucciones están preparadas para obtener esas evidencias en el Editor del usuario.
