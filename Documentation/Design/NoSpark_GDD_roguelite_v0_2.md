# NO SPARK IS YOURS
## Modo historia con expediciones roguelite

**Revisión 0.2 · actualizada el 22 de noviembre de 2026**  
**Candidata jugable · [Casa de las Fichas C05](<D:/Unity/OperacionFundicion/FichasC05/AbrirFichas.cmd>)**

Esta revisión recoge la dirección confirmada y el estado de la expedición a la Fundición. La valoración humana de la primera expedición fue favorable, según la dirección. Dirección terminó la partida de C01 y comunicó incidencias de presentación, audio y orientación. La valoración específica de Rebote, Perforante y Carrete continúa abierta.

## Dirección elegida

Miga sale del taller para ayudar a Tesa. El encargo inmediato le da una razón concreta para entrar a la Fundición. Al regresar empieza a descubrir que las reparaciones de casa también devuelven vida a Trama. Ese alcance se reconoce en cosas que vuelven a funcionar en lugares que el jugador ya conoce.

El combate básico consiste en moverse, apuntar y disparar. Los objetos, sus combinaciones, la geometría de las salas y los riesgos aceptados cambian el uso de esos mismos controles. Hay espacio para combinaciones muy poderosas. Una oferta peligrosa debe mostrar su ventaja y su coste antes de la aceptación, que siempre es deliberada.

Los poderes de combate duran una expedición y se limpian al volver al taller o reintentar tras caer. Las reparaciones y los hitos narrativos permanecen al reabrir y deben tener una consecuencia reconocible. El telar es un ejemplo de sacrificio opcional de un poder que todavía sirve en combate.

Cargar la aguja y guiar su regreso por el Fuelle queda como antecedente de Spark Steal 0.1.1. El préstamo del Latido también queda fuera del contrato de combate de esta expedición. Los GDD históricos conservan su procedencia y sus propuestas. [Prototipo y evidencia de la maniobra](<D:/Unity/OperacionSparkSteal/Prototype-v0101/evidencias/INFORME_CIERRE.md>) · [Índice de diseño e históricos](README.md)

## Continuidad de la candidata

| Entrega | Qué aporta a la versión vigente |
| --- | --- |
| C07 FULLBUILD · Release12 | Recuperó el mapa de bloques para las once salas de la expedición. [Informe y comparación C07](<D:/Unity/OperacionFundicion/SegundaVisitaC02_PresentacionC07_FULLBUILD/INFORME_PRESENTACION_C07.md>) |
| C07 Guardian Fix · Release13 | Integró la corrección de Campana que pasó en el Player QA Release36. Un proyectil puede dañar al guardián dentro de la apertura existente, `AttackState == 3`. Se conservan las reglas de los ataques directos. [Informe Release13](<D:/Unity/OperacionFundicion/C07GuardianFix_PlayerRelease13/INFORME_C07_GUARDIAN_FIX.md>) |
| Segunda Visita Táctica C01 | Hizo reaparecer el encuentro de Presión en la segunda visita y dio una jugada con cobertura a cada aguja. [Informe táctico](<D:/Unity/OperacionFundicion/SegundaVisitaTacticaC01/INFORME_SEGUNDA_VISITA_TACTICA_C01.md>) · [Cotejo con Release13 y QA](<D:/Unity/OperacionFundicion/SegundaVisitaTacticaC01/Evidence/verificacion-metodos.json>) |
| Apoyo del Patio C01 | Añadió el primer regreso de Tesa con una reacción visible en la galería, ligada al apoyo cerámico guardado. [Informe del Patio](<D:/Unity/OperacionFundicion/PatioApoyoC01/INFORME_APOYO_PATIO_C01.md>) · [Cotejo con la candidata táctica y QA](<D:/Unity/OperacionFundicion/PatioApoyoC01/Evidence/verificacion-metodos.json>) |
| Carrete Astillado C01 · antecedente | Añadió la oferta del ramal de Ventilación y las astillas de las agujas. Conserva el grafo, Campana, el telar, el mapa y la respuesta del Patio. [Informe del Carrete](<D:/Unity/OperacionFundicion/CarreteAstilladoC01/INFORME_CARRETE_ASTILLADO_C01.md>) · [Cotejo con Apoyo del Patio y QA](<D:/Unity/OperacionFundicion/CarreteAstilladoC01/Evidence/verificacion-metodos.json>) |
| Estabilización C01 | Recupera el minimapa local, corrige textos y guía de puertas, y restablece la ganancia musical en espacios tranquilos. [Entrega](<D:/Unity/OperacionFundicion/CarreteAstilladoC01_Estabilizada/INFORME_ESTABILIZACION.md>) |
| Telar de Gemela C01 | Proyecta el trabajo recuperado de Gemela y corrige el aviso de Almacén mientras la salida este sigue bloqueada por combate. [Entrega](<D:/Unity/OperacionFundicion/TelarGemelaC01/INFORME_TELAR_GEMELA.md>) |
| Dos visitas C01 | Verifica las dos expediciones en el mismo guardado ganado y sincroniza la señal de bloqueo en el umbral, el minimapa y el mapa M. [Informe y evidencia](<D:/Unity/OperacionFundicion/DosVisitasC01/INFORME_DOS_VISITAS.md>) |
| Presión y Hornos C01 | Retira la instrucción táctica de Presión y añade un encuentro móvil a Hornos en la segunda visita. [Informe y evidencia](<D:/Unity/OperacionFundicion/PresionYHornosC01/INFORME_PRESION_Y_HORNOS.md>) |
| Hallazgos de Ventilación C01 | Guarda una de dos ofertas en Galería. Carrete conserva sus astillas y Eco añade una marca por descarga. [Informe y evidencia](<D:/Unity/OperacionFundicion/HallazgosVentilacionC01/INFORME_HALLAZGOS.md>) |
| Canal del Patio C01 | Abre un tramo de historia por el oeste del Patio tras la entrega a Tesa. La rueda vuelve a enviar agua al conducto bajo el barrio. [Informe y secuencia](<D:/Unity/OperacionFundicion/CanalDelPatioC01/INFORME_CANAL_DEL_PATIO.md>) |
| Canal del Patio C02 | Restablece la música cinematográfica del título, alinea mapa, minimapa y umbrales y devuelve las sombras de las salas a sus muros. [Informe C02](<D:/Unity/OperacionFundicion/CanalDelPatioC02/INFORME_C02.md>) |
| Trama · Fundición C03 | Proyecta el caudal confirmado desde los tejados, renueva la presentación jugable y combina amenazas que piden cambiar de posición o blanco. [Informe C03](<D:/Unity/OperacionFundicion/TramaFundicionC03/INFORME_C03.md>) |
| Vivero C04 | Continúa la historia desde la rueda, recupera cuatro espacios de Vivero y sitúa a Miga junto al umbral correspondiente al cruzar. Dirección valoró el panorama y la variedad de C03 y encontró todavía baja su dificultad. [Informe C04](<D:/Unity/OperacionFundicion/ViveroC04/INFORME_C04.md>) |
| Casa de las Fichas C05 | Jun encamina a Miga hacia el lector hidráulico de Sira. Añade una incursión breve, una decisión sobre el Carrete de latón y un atajo de vuelta. Corrige cuatro pares de umbrales y unifica el tamaño visible de Miga y su aguja. [Informe C05](<D:/Unity/OperacionFundicion/FichasC05/INFORME_C05.md>) |

Hallazgos de Ventilación C01 parte de Presión y Hornos C01. Presión y Hornos C01 parte de Dos visitas C01. Dos visitas C01 continúa desde Telar de Gemela C01. Carrete Astillado C01 estabilizada conserva la evidencia previa de orientación, música, mapa y minimapa. La C01 original queda como antecedente de la partida humana. [Lanzador de la base](<D:/Unity/OperacionFundicion/HallazgosVentilacionC01/AbrirHallazgosVentilacion.cmd>) · [Informe y evidencia](<D:/Unity/OperacionFundicion/HallazgosVentilacionC01/INFORME_HALLAZGOS.md>) · [Antecedente Presión y Hornos C01](<D:/Unity/OperacionFundicion/PresionYHornosC01/AbrirPresionYHornos.cmd>) · [Antecedente Dos visitas C01](<D:/Unity/OperacionFundicion/DosVisitasC01/AbrirDosVisitas.cmd>) · [Informe y evidencia](<D:/Unity/OperacionFundicion/PresionYHornosC01/INFORME_PRESION_Y_HORNOS.md>) · [Antecedente Telar de Gemela C01](<D:/Unity/OperacionFundicion/TelarGemelaC01/AbrirTelarGemela.cmd>)

## Lo que se juega hoy

### Trama en el título

Desde los tejados se ven Miga, el taller iluminado de Tesa, el cauce y la Fundición. El menú comparte el atlas de Miga con el Player. Nueva muestra el cauce seco y la rueda quieta. El menú refleja el caudal confirmado del perfil que ofrece Continuar. Con el movimiento reducido, el agua sigue siendo visible y la rueda se presenta quieta. Volumen general, música y movimiento se guardan como preferencias del entorno, aparte del progreso.

### Primera visita

Tesa necesita una pieza cerámica. Miga parte del Patio del Nudo y llega a la Fundición por la Galería del Lavadero. En la Fundición, la ruta de avance pasa por Entrada, Almacén, Corredores de presión, Hornos, Cámara de regulación y Cámara principal. Hornos abre el paso a Regulación y Regulación habilita la cámara principal. Campana guarda la pieza. Al despejar la cámara se confirma la pieza y se habilita el atajo sur de vuelta al Patio.

La primera entrada del Lavadero enfrenta a Miga con un Cerrador que se prepara y embiste. En Presión, el Portero cubre el frente y ofrece una oportunidad desde el flanco o tras su golpe. En Hornos, el Fuelle de escoria anuncia una franja, descarga vapor y deja el mecanismo expuesto. La cobertura física recorta el alcance del vapor. La aguja inicial permite responder a las tres conductas.

Gemela se recoge temprano en el Almacén. Rebote se ofrece en Corredores de presión. Ambos se recogen con interacción y se pueden combinar antes del telar. Última Brasa se ofrece en Hornos y se acepta con E. El telar de la Cámara de regulación ofrece instalar o conservar Gemela después de haberla usado. Instalarla consume solo Gemela y guarda la reparación. Conservarla mantiene el disparo doble hasta acabar la expedición. La pieza cerámica se puede obtener con cualquiera de las dos decisiones. [Grafo de Fundición](../../Assets/NoSpark/Renacimiento/Domain/WorldGraph.Foundry.cs) · [Objetivos, objetos y telar](../../Assets/NoSpark/Renacimiento/Domain/Session.Expedition.cs)

### Primer regreso

La entrega de la pieza confirma el apoyo cerámico de Tesa. Después del fundido de regreso, Tesa prueba el apoyo con el cuenco. Una rejilla de ventilación al fondo de la galería del Patio se ilumina, se abre y suena brevemente. Miga conserva el control. La reacción inicial se dispara una vez. Al volver a entrar o cargar el progreso restaurado, Tesa usa el apoyo y la rejilla sigue abierta.

Esta es la solución jugable actual para mostrar la primera reparación y su efecto más allá de Tesa. El borrador 0.1 exploraba un molinete, una instalación en el conducto y dos golpes que revelarían un canal seco. Esas ideas quedan en el historial del diseño. [Comparación del mismo encuadre y sonido del regreso](<D:/Unity/OperacionFundicion/PatioApoyoC01/Evidence/ComparacionPatio.html>) · [Proyección persistente de la rejilla](../../Assets/NoSpark/Renacimiento/Runtime/R04Presentation.Patio.cs)

### Primera salida de historia

Al confirmar el apoyo cerámico, aparece un reguero que cruza el suelo del Patio y termina en el umbral oeste. El minimapa identifica la salida como Canal y el mapa M muestra el enlace. Al acercarse se lee el destino antes de cruzar con E. Desde el mismo Patio, el este sigue llevando al Lavadero para repetir Fundición y descubrir el hallazgo de Ventilación.

Miga encuentra la rueda detenida y la bomba que atasca la compuerta. Puede desplazarse para salir de la descarga y acertar al cierre expuesto con la aguja inicial. Despejado el tramo, E en el mando abre la compuerta. El agua recorre el cauce, mueve la rueda y entra en el conducto bajo el barrio. El umbral oeste devuelve a Miga al Patio, incluso antes de resolver el atasco.

El acceso se deriva del apoyo cerámico guardado y admite ambas decisiones del telar. Continuar reconoce ese apoyo en guardados de Hallazgos C01. El despeje del tramo y el caudal confirmado se guardan como estados distintos. El caudal recuperado se ve al cargar y el apoyo de Tesa permanece. La ida, el regreso y Continuar en el canal conservan el contador de Fundición y el hallazgo. [Grafo](../../Assets/NoSpark/Renacimiento/Domain/WorldGraph.Foundry.cs) · [Recorrido y guardados QA](<D:/Unity/OperacionFundicion/CanalDelPatioC01/INFORME_CANAL_DEL_PATIO.md>)

### Vivero aguas abajo

El conducto sale al este del Canal con el caudal confirmado y desemboca bajo el patio de sobres. Jun recibe los sobres secos de Tesa y espera agua para las raíces. Desde su patio, el este sigue el cauce a los Bancales y a la Cabecera y el norte desvía al Taller de injertos. Descubrir el taller conecta su escalera con el paso de servicio del Lavadero. Es una vía útil para traer equipo temporal de Fundición sin pasar por la mesa del Patio.

El Tensor marca una franja entre anclajes sobre rieles. Salir de la franja antes de que tense el cable mantiene a Miga fuera de su alcance. El mecanismo se abre después. En Cabecera lo acompaña la Cruceta, que anuncia y dispara en cuatro direcciones. El Tensor se puede estudiar primero en Bancales y la aguja inicial basta para ambos encuentros. El riego exige despejar Cabecera y abrir la válvula. Entonces el agua se divide hacia los brotes, cambia lo que Jun prepara y se abre el regreso directo al patio de sobres. El estado permanece al continuar. El panorama sigue mostrando la rueda del Canal. El riego ocurre bajo los tejados.

El mapa incorpora el Vivero dentro de la expedición. El proyecto cuenta ahora 16 salas y 42 conexiones dirigidas en esta candidata. La puerta de llegada usa el extremo de vuelta y deja a Miga dentro del suelo transitable. Nueva, Continuar y la primera entrega narrativa a Tesa conservan sus puntos propios. La etapa deja abiertas las decisiones sobre el Corazón y el número definitivo de distritos. [Grafo](../../Assets/NoSpark/Renacimiento/Domain/WorldGraph.Downstream.cs) · [Secuencia](<D:/Unity/OperacionFundicion/ViveroC04/REVISION.html>)

### Casa de las Fichas

Después del riego, Jun señala la derivación al noroeste del patio de sobres. El agua mueve el archivo que asigna destino a los brotes. En la Sala de turnos, el Guardavía anuncia un carril y lo recorre. En el Taller, al lector de Sira le falta el Carrete de latón. Acoplarlo pone el lector en marcha y deja la reparación registrada. Conservarlo da un rebote temporal a la aguja lanzada cuando el equipo admite Rebote. La Aguja Gemela puede acompañarlo. El uso alternativo de Gemela en el telar de Fundición sigue vigente.

Cabecera ensaya la salida de un cable con el otro lado cubierto por la Cruceta durante un ciclo anunciado. La Cámara de lectura reúne ese patrón con estantes que cortan las líneas directas. Cambiar el lado de salida y priorizar la Cruceta son respuestas viables con la aguja inicial. Al despejar, el atajo devuelve a Miga al exterior de la portada. Sira sale con las fichas. Con el lector reparado las fichas están marcadas por la máquina.

E en la portada abre una elección deliberada. Retirarse por la salida antes de despejar la cámara reinicia encuentros y hallazgos temporales de la incursión. El riego, las reparaciones confirmadas y los hitos previos permanecen. Continuar restaura la habitación y el progreso confirmado del intento. La escalera de Injertos sigue siendo un paso del mundo. Su extremo sur enfrenta el norte del Paso de servicio.

C05 usa 19 espacios y 50 conexiones dirigidas. El minimapa local muestra salidas y bloqueos con fondo translúcido. La presentación iguala la altura aparente de Miga y la aguja aunque cambie el tamaño del encuadre. [Grafo C05](../../Assets/NoSpark/Renacimiento/Domain/WorldGraph.ArchiveRun.cs) · [Secuencia C05](<D:/Unity/OperacionFundicion/FichasC05/REVISION.html>)

### Segunda visita

- Después de entregar la primera pieza, Galería guarda un hallazgo para Ventilación. Miga puede cruzar al norte hacia Fundición o explorar al este. En Ventilación encuentra Carrete astillado o Aguja de Eco con la misma probabilidad. Puede recogerlo con E o seguir de largo. Salir, abrir M y Continuar conservan la oferta o su recogida.
- En Entrada se elige entre Rebote, al norte, y Aguja Perforante, al sur. Son excluyentes. En el Almacén se puede combinar la elección con Gemela.
- Presión combina el Portero que se acerca con el Marcador y la Lanzadera al otro lado de la pantalla. Con Rebote se puede acertar al Marcador desde cobertura usando la pared norte. Con Perforante se puede rodear la pantalla por el sur y alinear al Marcador con la Lanzadera. El Carrete añade otra jugada, apuntar al primer enemigo desde un ángulo que envíe las astillas hacia el segundo.
- El objetivo de Presión indica qué bloquea la salida hacia Hornos. La oferta de Entrada sigue explicando la regla de cada aguja. La posición y el ángulo se descubren en la sala.
- En Hornos, la Lanzadera se recoloca mientras el Fuelle de escoria prepara el barrido. Miga puede salir de la franja, aprovechar la apertura y cambiar de blanco cuando la Lanzadera vuelva a preparar su tiro. La aguja inicial despejó este encuentro en QA. El permiso ganado en la primera visita permanece guardado y el combate suspende el cruce hasta despejar. La salida este lleva a Regulación. En esta visita, Última Brasa se ofrece en Cámara de regulación. [Comparativas C03](<D:/Unity/OperacionFundicion/TramaFundicionC03/COMPARATIVAS.html>)

### Poderes, reparación y progreso

| Elemento | Implementación vigente |
| --- | --- |
| Aguja Gemela | Cada disparo lanza dos agujas con una pequeña apertura. |
| Rebote | Cada aguja puede rebotar una vez en una pared. |
| Aguja Perforante | Una aguja puede atravesar al primer enemigo y alcanzar a otro. |
| Última Brasa | La candidata dirigida muestra el abanico, el paso a 20 de integridad y la derrota por el siguiente golpe que cause daño. Con solo Brasa y aguja lanzada salen cuatro proyectiles en tres direcciones. Aceptar requiere E. |
| Carrete astillado | Cada impacto dañino de una aguja lanzada principal produce dos astillas laterales. Las astillas terminan al tocar un enemigo o una pared y no generan otras. Gemela, Rebote y Perforante siguen actuando sobre las agujas principales. |
| Aguja de Eco · nombre provisional | El primer impacto dañino de una descarga marca el suelo. Tras 1,25 s el pulso inflige hasta 12 de daño a enemigos visibles a 2,25 unidades del punto marcado. Gemela y Perforante conservan sus impactos. La descarga genera una sola marca. |
| Telar, pieza y apoyo | Al instalar Gemela se pierde la segunda aguja y el telar muestra dos hilos con dos lanzaderas en marcha. La reparación se ve al volver y al usar Continuar. La reacción del cuenco y la rejilla de Tesa pertenece a la entrega de la cerámica en el Patio. |

[Disparo, impactos y astillas](../../Assets/NoSpark/Renacimiento/Domain/CombatWorld.cs) · [Limpieza temporal, viaje y reintento](../../Assets/NoSpark/Renacimiento/Domain/Session.cs) · [Estados de la expedición](../../Assets/NoSpark/Renacimiento/Domain/Session.Expedition.cs)

## Mapa de referencia

Dirección aprobó el **mapa completo M** al terminar Carrete Astillado C01. La referencia visual sigue siendo **BRÚJULA C03/E06, `13-mapa.png`**, en el Patio del Nudo. C07 recuperó sus bloques cuadrados, la marca de ubicación y el panel de puertas. `DrawExpeditionMap` usa los estados de `ExplorationMapView` para representar los once espacios de la ruta de Fundición y añadir el tramo del canal después de la entrega. [BRÚJULA](<D:/Unity/OperacionBrujula/C03/E06/evidencias/windows/13-mapa.png>) · [C07](<D:/Unity/OperacionFundicion/SegundaVisitaC02_PresentacionC07_FULLBUILD/MapComparison/03-corregido-C07-Fundicion-Patio.png>) · [Código](../../Assets/NoSpark/Renacimiento/Runtime/R04Presentation.Navigation.cs)

Dirección observó que faltaba el **minimapa de juego** en el Patio del Nudo después de entregar la primera pieza. FARO C02 y EVOLUCIÓN C02 muestran a Miga junto a «Mapa · M», con «Salidas locales · esquema» debajo del botón. Ambas revisiones dibujaban la miniatura con `DrawFinalMinimap` desde `DrawIntegratedUI`. La estabilización conecta esa vista al HUD de expedición. [FARO C02, navegación con ratón](<D:/Unity/OperacionFaro/E06/evidencias/mouse-c02/hud-max-normal-1350.png>) · [EVOLUCIÓN C02, salida este](<D:/Unity/OperacionEvolucion/E07/evidencias/standalone-b28fc891270d4af2a546f44828f7da5b/c02-open-1350-True.png>) · [Método](../../Assets/NoSpark/Renacimiento/Runtime/R04Presentation.Final.cs)

Dos visitas C01 sincroniza los indicadores del umbral, el minimapa y los enlaces de la sala actual en M cuando el combate impide cruzar. En Almacén se verificaron ambos estados desde el mismo punto. En Paso de servicio se confirmó el cruce este a Galería y su correspondencia con el esquema local. [Comparación y recorrido](<D:/Unity/OperacionFundicion/DosVisitasC01/INFORME_DOS_VISITAS.md>)

Durante la misma partida de C01, dirección registró estas observaciones:

- **Pausa.** Caracteres dañados en «Continuar» y «Volver al menú».
- **Objetivo de Tesa.** La frase sobre el apoyo cerámico aparecía en el pie y de nuevo arriba a la izquierda.
- **Música.** Inaudible según el jugador.
- **Orientación.** Hubo una indicación hacia la derecha sin puerta identificable. Su sala sigue pendiente de localizar.

La valoración de Rebote, Perforante y Carrete sigue abierta. [Informe de estabilización](<D:/Unity/OperacionFundicion/CarreteAstilladoC01_Estabilizada/INFORME_ESTABILIZACION.md>)

## Qué acredita la evidencia

- **Presión y Hornos C01.** Un perfil QA ganado en Galería dio origen a las ramas de Rebote y Perforante con Carrete y a la comprobación con el disparo básico. Se registraron oportunidades desde la posición de Miga, los impactos, el paso a Regulación y la reapertura. [Informe y evidencia](<D:/Unity/OperacionFundicion/PresionYHornosC01/INFORME_PRESION_Y_HORNOS.md>)

- **Primera expedición.** Dirección comunicó una valoración humana favorable. El probe independiente acreditó Gemela con Rebote, las dos decisiones del telar y la derrota por un proyectil enemigo real tras aceptar Brasa. El runner de Unity de ese momento se detuvo antes de ejecutar los casos. [Cierre QA de Release3](<D:/Unity/OperacionFundicion/PrimeraExpedicion-C01-Correction/INFORME_CIERRE_PRIMERA_EXPEDICION.md>) · [Recibo del probe](<D:/Unity/OperacionFundicion/PrimeraExpedicion/evidencias/independent-domain-tests.json>)
- **Campana y regreso.** El Player instrumentado registró el bloqueo con guardia cerrada, daño durante las aperturas y la vuelta desde el guardado de Regulación con pieza y apoyo. Release13 integró la corrección y tuvo su propia comprobación de arranque. [Regulación, Campana y regreso con QA Release36](<D:/Unity/OperacionFundicion/QA_C07_Release12_InputPlayer_20261121/QA_INPUT_PLAYER_C07_CONTINUACION.md>) · [Recibo Release13](<D:/Unity/OperacionFundicion/C07GuardianFix_PlayerRelease13/VERIFICACION_GUARDIAN.json>)
- **Segunda visita táctica.** Desde los mismos bytes de un guardado QA, ambas ramas usaron Gemela, despejaron Presión y cruzaron a Hornos. Un rebote acertó tras cobertura y una aguja perforante dañó a los dos enemigos. La valoración humana de esta decisión sigue pendiente. [Eventos de las dos jugadas](<D:/Unity/OperacionFundicion/SegundaVisitaTacticaC01/Evidence/resultado-jugadas.json>)
- **Apoyo del Patio.** El Player QA registró una entrega y un sonido tras dos cruces del atajo. Miga se desplazó durante la reacción. La reapertura conservó los bytes del guardado, el apoyo y la rejilla abierta. [Recibos y reapertura](<D:/Unity/OperacionFundicion/PatioApoyoC01/Evidence/QA-resultados.json>)
- **Carrete.** Los dos recorridos instrumentados partieron del mismo guardado sintético. Gemela produjo cuatro astillas en una descarga y una causó 8 de daño a la Lanzadera después del impacto en el Marcador. Ambos recorridos volvieron al Patio. La limpieza se observó al retornar. El reintento tras caída llama a la misma limpieza, según el código. En la distribución final se comprobó el arranque al Patio. La respuesta humana al desvío y a la combinación sigue pendiente. [Resultado de las dos rutas](<D:/Unity/OperacionFundicion/CarreteAstilladoC01/Evidence/QA-resultados.json>) · [Impacto en combate](<D:/Unity/OperacionFundicion/CarreteAstilladoC01/Evidence/QA-20261121-175008/detour/03-impacto-astilla.png>) · [Arranque final](<D:/Unity/OperacionFundicion/CarreteAstilladoC01/Evidence/arranque-player.json>)

## Discrepancias y decisiones abiertas

| Punto | Fuente contrastada y decisión pendiente |
| --- | --- |
| Hornos en la primera visita | El objetivo de C01 llamaba opcional a Hornos. La puerta este de Regulación requiere `OvenRoute`. La estabilización indica despejar Hornos para abrirla y guía a Regulación una vez abierta. [Objetivo](../../Assets/NoSpark/Renacimiento/Domain/Session.Expedition.cs) · [Grafo](../../Assets/NoSpark/Renacimiento/Domain/WorldGraph.Foundry.cs) |
| Galería en la segunda visita | La puerta norte conduce a Fundición y la este a Ventilación. En C01 la frase general «La entrada está al este, después de la galería» aparecía en el Patio de la primera visita. La causa de la indicación que reportó dirección sigue pendiente de reproducción. [Objetivo](../../Assets/NoSpark/Renacimiento/Domain/Session.Expedition.cs) · [Grafo base](../../Assets/NoSpark/Renacimiento/Domain/WorldGraph.cs) · [Grafo de Fundición](../../Assets/NoSpark/Renacimiento/Domain/WorldGraph.Foundry.cs) |
| Almacén con Gemela, encuentro activo | Se reprodujo el objetivo este con puerta visible pero cruce bloqueado. La candidata indica despejar la sala y permite cruzar a Presión tras el encuentro. La sala que observó dirección sigue pendiente de localizar. [Investigación de puertas](<D:/Unity/OperacionFundicion/TelarGemelaC01/ORIENTACION.md>) |
| Última Brasa · candidata dirigida | En la estabilizada faltaban las agujas laterales y el aviso omitía el coste. En Última Brasa C01, el Player QA registró cuatro agujas sin otros poderes, un golpe del Portero que llevó de 20 a 0 y el disparo inicial recuperado tras reintentar. Se capturó el aviso en Hornos y Regulación. La decisión del jugador sigue abierta. [Informe y evidencia](<D:/Unity/OperacionFundicion/UltimaBrasaC01/INFORME_ULTIMA_BRASA.md>) |
| Consecuencia propia del telar | La candidata muestra dos pasadas en el bastidor al instalar Gemela. Conservar mantuvo dos agujas y el telar quieto. Instalar dejó una aguja con Rebote y el trabajo fue visible al reentrar y continuar. La reacción del jugador queda para un hito acumulado. [Secuencia](<D:/Unity/OperacionFundicion/TelarGemelaC01/SECUENCIA_TELAR.html>) |

## Después de la partida

1. Determinar si Rebote o Perforante invitó a cambiar de posición por iniciativa propia y si la elección siguió importando después del primer intercambio.
2. Decidir si el desvío se descubre y recompensa lo suficiente. Valorar si la oferta debe seguir siendo fija mientras se ajustan el daño y la lectura de las astillas, o si ya hay base para decidir su rareza.
3. Confirmar si el cuenco y la rejilla bastan para reconocer el primer regreso. Observar si el reguero orienta al nuevo umbral y si el agua que alcanza la rueda se reconoce al regresar.

El alcance del canal más allá del conducto, el número de distritos, el estado físico del Corazón y la generación de salas siguen abiertos. Las salas de la candidata son de autoría manual. El mapa muestra el alcance jugable de la candidata.

[Borrador 0.1 conservado](NoSpark_GDD_roguelite_v0_1.md) · [Estado de continuidad](../Development/ESTADO_ACTUAL.md)
