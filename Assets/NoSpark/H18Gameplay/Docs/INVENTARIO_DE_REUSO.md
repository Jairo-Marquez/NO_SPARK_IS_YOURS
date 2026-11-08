> ANTECEDENTE HISTÓRICO C01. Describe la auditoría previa al permiso de los 15 scripts; sus frases «no aplicado» y hashes originales no describen la copia actual. Leer ESTADO_ACTUAL.md y los manifiestos del paquete de revisión.

# C01 — Inventario real de reutilización y propuesta H18

Estado: auditoría estática completada; H18 jugable NO implementado. Se preservan íntegros los archivos heredados y la copia congelada.
Base declarada 0ab8b92e37c0ce8b236222fc52016f970f8a014b. El ZIP no incluye .git: el verificador acredita snapshot, no procedencia criptográfica del commit.
Ejecución: `python 09_VERIFICAR_BASE.py PROYECTO_BASE/NO_SPARK_IS_YOURS-main` → 2319 verificados, 0 faltantes, 0 distintos, 1237 GUID, 0 duplicados.

## Mapa de dependencias inspeccionado

- NoSpark.Core: sesión, JourneyDefinition, actores, efectos, canales y checkpoint. Depende de Unity.InputSystem/UI/URP.
- NoSpark.Vivero: recorrido VS0 de cuatro salas y ViveroSafety; límites geométricos y validación específicos del prototipo.
- NoSpark.ViveroVS1: ViveroExpedition de cuatro objetivos y ViveroPilotKit; no tiene progreso permanente.
- NoSpark.ViveroAlpha: AlphaJourney de ocho salas, AlphaEnemy (Sembrador/Nido/Jardinero), AlphaDirector y AlphaWallet de demo.
- NoSpark.ViveroBeta: BetaJourney, BetaState/BetaSnapshot y BetaDirector; reutiliza AlphaEnemy y kit VS1. Estado económico y rutas verificables.
- NoSpark.Operation: depende de Core, Beta, Alpha, VS1 e InputSystem. OperationJourney consume BetaJourney y compone Fundición/Embalse/Archivo. OperationDirector es la única autoridad jugable; Store mantiene envelope/SHA/backup. Interfaces IReservoirGameplay/ILivingReservoir/IArchiveGameplay evitan depender de assemblies de contenido.
- NoSpark.World: depende de Operation/Core; TramaRefuge usa un único Director, WorldFacts interpreta el perfil. No existe operación Vivero permanente.
- H14Gameplay: depende de Core/Operation/World/Beta; CampaignGuide interpreta perfil y CampaignView prepara tres destinos. H15/H16 runtime se compilan en la assembly H14 mediante asmref.
- H17Gameplay: depende de H14/Core/Operation/World/InputSystem. AlphaState.ContentComplete mide SOLO tres servicios de alfa; AlphaApplication controla portada/menú. No es la condición de acceso al Corazón.
- H18Signals starter: bus únicamente presentacional. Se copió sin modificar a la copia de trabajo. No emite señales de avance ni crea estado.

## Reutilización, duplicados y riesgos

1. Reutilizar plantillas direct/flank y objetivos Beta mediante Preview/PreviewObjective. Mantener recorrido de siete encuentros, taller tras el cuarto y guardián por distrito. VS0/VS1 son demos de cuatro salas y no deben lanzarse como sustituto de campaña completa.
2. Reutilizar AlphaEnemy para patrones y máxima de 3500 del Jardinero. Auditado: Nido delega TryBud en AlphaDirector; dicho Director trae AlphaWallet/OnGUI de demo. Conectar un proveedor de brotes H18, sin importar la economía demo. Podador/Corredor están en EnemyActor; Sembrador/Nido/Jardinero en AlphaEnemy. Los avisos/colisiones reales siguen NOT_RUN.
3. Reutilizar los assets geométricos y ViveroPilotKit; ViveroSafety limita VS0 a tres coberturas/Podador-Corredor, por lo que no acredita por sí sola seguridad de las salas ampliadas.
4. Reutilizar BetaState para pagos y recompensas. No crear cuarta wallet ni duplicar el pago de guardián/de depósito. Reutilizar BeginNextDistrict, registrando que hoy recupera/reconfigura cesión según flujo existente y debe contrastarse con el requisito H18 de continuidad, no alterarlo silenciosamente.
5. Separar el flag permanente Vivero del intento y del depósito liberado. No escribir avances en worldSeen ni en un archivo propio de H18 para evadir el contrato.
6. Los defaults a Archivo y los arrays de tres destinos son un riesgo de acceso erróneo al añadir enum. La validación actual del save rechaza una cuarta operación; el contador visual no la implementa.
7. Las tres piezas Vivero faltan también en los enums/catálogo/checkpoint. Modificar únicamente los ocho scripts citados en el contrato sería insuficiente para C10. Las rutas adicionales abajo necesitan permiso específico.

## Fuentes originales consultadas

Se localizó en Biblioteca `GDD_NO_SPARK_IS_YOURS_v1_1-2.pdf` (23 páginas) y se leyeron las páginas 14–17, además del extracto del encargo. §14.1 confirma otro distrito accesible → Jardinero → depósito; §14.2 las tres piezas; §13.2 postura de 6, interrupción 0,7 s y protección 5 s; §15.4 la elección de epílogo. El PDF original sí pudo consultarse en esta sesión; no se finge que el extracto especifica planos o pares finales. La consulta no confirma que el documento con nombre ligeramente distinto sea una revisión editorial posterior; coincide en título/versión y reglas contrastadas.

Permanecen B-GDD-01/B-GDD-02: pares/orden/activación de fases de Quietud y planos de las cuatro salas no aparecen cerrados en esas secciones. No se crea combate/final ficticio. Disponibilidad Vivero se debe derivar de un distrito inicial distinto realmente accesible, no imponer tres restauraciones como regla inventada.

## Propuesta por archivo — NO aplicada

La lista solicita autorización de alcance; no concede permisos por sí sola. Los diffs de implementación y hashes finales solo existirán tras desarrollar la solución autorizada. La propuesta de esquema adjunta es un ejemplo revisable, incompleto y no aplicable como implementación funcional.

| Ruta exacta (prefijo Assets/NoSpark/) | Contrato inspeccionado | Hallazgo | Cambio propuesto |
|---|---|---|---|
| Operation/Runtime/OperationSave.cs | CampaignProfile; RunSave; SaveDocument/RunDocument; OperationSave.Validate; OperationSaveStore | Solo tres flags y tres CampaignOperation; versiones de sobre 1–5; guardar añade perfil JSON pero serializa explícitamente RunDocument. Una subclase o flag externo no resuelve persistencia del intento. | Agregar campos de Vivero/depósito e identidad de operación, validación y versión compatible; mantener SHA/backup/rollback, sin migradores históricos. |
| Operation/Runtime/OperationDirector.cs | Start, Resume, SaveSafe, CompleteOperation/Reservoir/Archive, Write | Autoridad única de intentos, confirmaciones, derrota, reemplazo y restauración. No existe CompleteVivero. | API transaccional Vivero y evento confirmado tras Write exitoso; señales de H18 deben salir de ese evento, nunca del render. |
| Operation/Runtime/OperationJourney.cs | Preview, RoomCount, WorkshopAfterRoom, ExtraWorkshops, ConfigureEnemy, DressRoom | 16 salas Fundición/Archivo; 13/9 Embalse. Preview elige Vivero para room<8; no hay orden inicial distinto con Vivero como destino. | Punto de extensión inverso a H18, al estilo IArchiveGameplay, que permita otro distrito inicial y Vivero final sin dependencia cíclica. |
| H14Gameplay/Runtime/CampaignGuide.cs | Mission, Objective, Result, Restored, Next, Checkpoint | Defaults de varias funciones tratan valores distintos a Fundición/Embalse como Archivo. Un enum adicional sin casos explícitos daría textos/hitos incorrectos. | Casos explícitos para nueva operación y siguiente objetivo; mantener comportamiento H17 y rechazar IDs desconocidos. |
| H14Gameplay/Runtime/CampaignView.cs | Operations, MissionIcons, preparación/mapa/diario | Arrays de tres operaciones y uso de índices por enum. No basta añadir un botón desde H18. | Registro de nueva operación con selección y reemplazo vivo mediante APIs del Director. |
| World/Runtime/TramaRefuge.cs | RequestNewAttempt/RequestReservoir/RequestArchive; construcción de servicios | Puente físico del refugio, conserva un solo Director; hooks AlphaHeader informativos no lanzan operaciones. | Conexión mínima de solicitudes y servicio Vivero; conservar control y pausa de H17. |
| H17Gameplay/Runtime/AlphaApplication.cs | Main, Limit, Enter, opciones y salida | Portada carga H13 desde Build Settings; el límite de tres servicios es presentación alfa. | Enlazar presentación ampliada sin confundir límite de alfa con cuatro reguladores ni introducir reinicio de perfil. |
| World/Runtime/WorldContent.cs | WorldFacts.Known/Matches/Sector/Status | Vivero index0 siempre PendingRestoration; Corazón index4 siempre Blocked. Este archivo adicional no está en la lista de ocho excepciones. | Agregar derivación desde el perfil confirmado para Vivero/Corazón; no inventar banderas visuales. |
| Core/Runtime/StageRules.cs | TriggerKind, ShapeKind, EffectKind; ChannelState; DonationState | Cercanía, Satélites e Impulso ausentes; TryConfirm limita las leyes aceptadas. | Ampliación aditiva de IDs y restricciones; no renumerar valores existentes. |
| Core/Runtime/AbilityCatalog.cs | Shape, TriggerCooldown, Supplement, IDs, ColorFor | Catálogo arroja excepción para piezas desconocidas; no hay entradas de las tres piezas Vivero. | Entradas según GDD y validación de costes/IDs; ninguna oferta antes de restauración. |
| Core/Runtime/AbilityCaster.cs | Lanzamiento de formas y aplicación de efectos | Punto de ejecución compartido de habilidades; añadir solo assets no implementaría piezas. | Conectar implementaciones nuevas de H18 preservando contactos/reacciones y sin multiplicar ejecución. |
| Core/Runtime/StageASession.cs | Update/FixedUpdate, canales, interacción y formas | Reloj y despacho de activaciones centralizados; Cercanía con disparo sostenido necesita integración en ese ciclo. | Hook acotado de activación/forma H18; conservar prioridades A/B, pausa y protección ambiental. |
| Core/Runtime/SessionCheckpoint.cs | Validate | Límites numéricos: trigger<=3, shape<=5, effect<=4 y law 0..4. Rechazaría nuevos equipos legítimos. | Validación aditiva y lectura de rangos antiguos; cambios solo tras aprobación. |
| ViveroBeta/Runtime/BetaSnapshot.cs | TryRestore; Capture; BeginNextDistrict | Economía e inventario persistidos; validador legado tiene catálogo limitado. | Puente de validación compatible para nuevas piezas sin reconstruir economía ni estado separado. |
| ViveroBeta/Runtime/BetaState.cs | ChooseRoute; PayAndOffer; ofertas; costes | Autoridad económica existente. Parte del catálogo extendido está fijo; no usar AlphaWallet en campaña. | Ofertas de Vivero condicionadas al hito real; preservar pagos únicos y rutas excluyentes. |

`AlphaState.cs` se propone conservar: su límite H17 de tres servicios debe seguir separado de la condición canónica de cuatro. Tampoco se solicita aquí cambiar ProjectSettings, Packages, URP, escenas históricas ni GUID. Si los ajustes de postura/Impulso requieren otro archivo tras diseño, se presentará el diff y permiso adicional antes de tocarlo.

## Comprobaciones y cobertura pendiente

- Snapshot y metadatos heredados: PASS estático, comprobador suministrado ejecutado.
- Starter Signals: copiado byte por byte; su comportamiento en Unity NOT_RUN.
- C01: PASS auditoría de código; no equivale a integración ni a QA de juego.
- C02–C11/C14: pendientes de autorización para cambios heredados y posterior implementación/pruebas; ningún objetivo se declara terminado por este documento.
- C12/C13: además requieren cierre de B-GDD-01/02 antes de presentar un final jugable como aprobado.
- C15: exportación incremental permitida; compilación/Test Runner/PlayMode/Windows NOT_RUN. Las 499 pruebas H17 son historial del usuario, no ejecución nueva.

## Regresión prevista tras autorización

Saves H17 schema 1–5; perfil 0–4; intento de cada operación con equipo antiguo/nuevo; rollback de perfil+intento al fallar escritura; recuperación .bak; depósito como objetivo terminal independiente; recompensa idempotente al repetir; H09–H17 completas; nuevos IDs/costes/cooldown y dos contactos de Retorno sin regresión; entrada a Corazón solo tras persistir cuatro; cero cues de restauración en carga/UI. Pruebas reales de geometría, amenazas simultáneas, postura, cesión y los dos distritos, más smoke externo Windows.

## Hashes de los archivos propuestos

Todos conservan sus hashes originales; ningún cambio propuesto está aplicado.

| Ruta | SHA-256 actual/original |
|---|---|
| Assets/NoSpark/Operation/Runtime/OperationSave.cs | 21fee3db600c306a8cfc6406d9c72d3dd520c266eae962478cd13470f5624e71 |
| Assets/NoSpark/Operation/Runtime/OperationDirector.cs | 0cb5b0f61495fa7b097b1e422a555ab268c858f9ce2a2b41543adc841150697b |
| Assets/NoSpark/Operation/Runtime/OperationJourney.cs | 6d1dfef04594ff8f1c94efe9b4cb6072c3c94dcaf8985d98a4bf5f39e9277c7f |
| Assets/NoSpark/H14Gameplay/Runtime/CampaignGuide.cs | 7d728edae5ec164ed659d6a3b33cecc1c3f02d855f86572ccc6db1571ae1c88f |
| Assets/NoSpark/H14Gameplay/Runtime/CampaignView.cs | 6466f4c131a884abbee51af8d191c22165cac549c82b42a4581740428576d2ed |
| Assets/NoSpark/World/Runtime/TramaRefuge.cs | 6354b8c9a87921d614694a676dbfbff9aed8cf8d7c09cf0c33a86662b3d2679e |
| Assets/NoSpark/H17Gameplay/Runtime/AlphaApplication.cs | f762a6c8af26523554f0402d7c3cead833805ae1fc7616b0fdcd114fd0a4a239 |
| Assets/NoSpark/World/Runtime/WorldContent.cs | 684cf2d54ced591b1e20690c0e7b884bfebbb38fd485a5266494456e6f50c124 |
| Assets/NoSpark/Core/Runtime/StageRules.cs | b7dff30df44580a10502cdd22eb6dd1209d4e415be8f1641ed984fe97be78e10 |
| Assets/NoSpark/Core/Runtime/AbilityCatalog.cs | 491645e2e48cb835792f33c5f2245340fe5c18a21aa68ac34015c75ea9edab06 |
| Assets/NoSpark/Core/Runtime/AbilityCaster.cs | ab1acf5456cecbcce7274516f2f53256a52d46c20927ed86d8fb11db9a4acadd |
| Assets/NoSpark/Core/Runtime/StageASession.cs | bf811566b1747952ca131f07c391450e3d82895bf796fd8856c28c52146fce33 |
| Assets/NoSpark/Core/Runtime/SessionCheckpoint.cs | b759c91eb803c671517f97c8eb61537038c5814833054b0ee6f43067c780c4bb |
| Assets/NoSpark/ViveroBeta/Runtime/BetaSnapshot.cs | 642a1dc50f0f90c1f9cae0e43c507d8565c7146f00410733e5e7cf9b1d251404 |
| Assets/NoSpark/ViveroBeta/Runtime/BetaState.cs | 888deae30cf76c384427180b5f983124c3535d93dccf77c13311fe4df7bdd573 |
