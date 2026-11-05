# Fundición de barro · Lo que aún puede volver a casa

## Intención

Vivero H08 usa bancales, musgo, injertos y un eje de paso sur. Fundición cambia la silueta, los materiales y la circulación: tabiques pesados, prensa inmóvil, ramales de presión, un horno abovedado y carros que obligan a rodear. El recinto es una nave de servicio con un pequeño archivo lateral, no una copia recoloreada del invernadero.

La pregunta ambiental es concreta: ¿qué ocurre en una ciudad cuando nadie puede reparar una bisagra, una tubería o una taza? Las piezas no se ordenan como botín. Son trabajos en espera de regresar a casas distintas.

## Composición y recorrido

La entrada está al suroeste. El primer plano reúne cajas de devoluciones, una rueda de alivio y un paño con herramientas. La pasarela de servicio debe rodear un carro detenido; se abre después frente a la prensa y al relé. La nave oriental conserva una zona libre de espera, el horno como foco principal y un segundo rodeo junto a la cerámica en enfriamiento. La salida se reconoce por la compuerta y sus guías.

El archivo de moldes está al noroeste, protegido por tabiques y con acceso lateral ancho. Es opcional: no contiene llaves, dinero ni un requisito de avance. El molde remendado, visible sobre el banco, y el delantal en su gancho justifican detenerse. La observación especial no cuenta un origen secreto: muestra que incluso el instrumento que reparaba objetos había sido reparado.

El plano marca una polilínea guía principal de 20,4 unidades y un desvío de 6,347 unidades. Son medidas geométricas de autoría, no duración de juego ni un recorrido real medido. No se añaden esperas, temporizadores o encuentros para alargar el tramo.

## Arte modular original

Se aportan **32 PNG RGBA** importables como Sprite: dos pavimentos, muro, pasarela, rejilla, tramos y codos de cobre, válvula con manómetro, relé con aislantes, compuerta, prensa, cerámica agrietada/reparada, cajonera de moldes, banco, molde grapado, herramientas, paño, bobina, caja, lámpara, carbón, señal, testigo energético, surcos de ruedas, delantal, medidas de tiza, dos capas de calor y el horno principal.

El horno es una imagen original generada para esta entrega con transparencia, copiada sin modificación como `Resources/NoSpark/H09Foundry/kiln.png`. Los módulos geométricos se dibujaron mediante fuentes SVG propias y se rasterizaron a PNG; los pavimentos y las capas de luz son texturas procedurales originales. No se reutilizaron ni recolorearon los sprites de H08. Las fuentes SVG permiten corregir módulos sin depender de una ilustración aplanada.

El aspecto sigue siendo de prototipo: el horno tiene mayor detalle pictórico que los módulos geométricos. Esa diferencia está declarada; necesita homogeneización artística posterior y revisión a escala de juego. Los recursos ya se consumen por el builder, no son solo referencias visuales.

Paleta: carbón `#191b1d`, acero `#383b3c`, arcilla `#a46749`, cobre envejecido `#936443`, cerámica `#bfaf92` y ámbar `#e9b968`. El cian queda limitado al testigo de energía del relé en la variante restaurada. No hay vegetación ni iluminación cian ambiental. Las lámparas de paso son acentos estáticos pequeños, no indicadores de restauración.

El calor se representa con capas alfa locales, sin luces globales, Bloom, nuevas configuraciones URP o audio. Los cuerpos y las sombras de material son legibles con el shader unlit del módulo. La escala se define en unidades locales; PPU 32 coincide con la base. Los objetos grandes mantienen huellas físicas más bajas que su dibujo para permitir aproximarse por delante.

## Narrativa distribuida

Hay **18 hotspots, 12 siempre disponibles**. Las demás condiciones añaden observaciones vinculadas a rescate, pista, investigación o restauración que LAPTOP debe evaluar con World. El JSON no introduce flags de perfil nuevos.

| Grupo | Objetos y función narrativa |
|---|---|
| Devoluciones | Bisagras, vajilla y un canalón comparten carro: Fundición servía a trabajos cotidianos. |
| Huellas de trabajo | Paño, lima, codo pulido, delantal y surcos: permanece la forma de trabajar sin inventar personajes. |
| Archivo | Moldes, medidas y grapas: reparar significaba conservar una forma útil y adaptarla a quien la usaba. |
| Infraestructura | Aislantes pequeños, prensa suspendida y conductos: la inmovilización interrumpe un proceso concreto. |
| Retorno del servicio | Juntas reparadas y calor en el cobre: las piezas pueden volver a ser utilizadas cuando existe restauración real. |

Los textos son observaciones breves sobre objetos; solo el molde especial usa dos páginas. No hay diálogos de personajes, nombres definitivos, biografía de la protagonista ni explicaciones nuevas del origen de Quietud. Los detalles de utilería son propuestas ambientales revisables, no nuevos hitos de campaña.

## Antes y después

Antes: horno sin fuego, relé sin testigo activo, cerámica agrietada, conductos inmóviles y mesa de trabajo detenida. Después, **solo cuando Build recibe true**, aparecen calor de boca y pavimento, un testigo energético, indicador de paso y cerámica con juntas reparadas. No se cambia la geometría, no se paga una recompensa y no se afirma que llegar al escenario restaure nada.

La prensa y los aparatos no adquieren una simulación productiva propia. Los estados temporales de válvula, relé y compuerta quedan en manos de LAPTOP. El módulo ofrece señales visuales iniciales y anclajes, no otra implementación de mecanismos.

## Fuentes y pendientes

Se revisaron el Vivero H08 real de la base y el GDD v1.1, especialmente identidad de distritos y restauración visible de Fundición. No se encontró una copia independiente de TRAMAVIVA en las fuentes disponibles; no se atribuyen a ese documento decisiones no verificadas. El GDD conserva la autoridad.

Pendientes: importación/compilación y shader en Unity 6000.5.5f1, prueba del tamaño junto al jugador y su cámara, composición bajo el HUD LAPTOP, legibilidad de cada aparato, colisiones reales y recorrido de ambos estados, validación conjunta de interacción/persistencia y armonización del nivel de detalle del arte. No se ha medido duración, rendimiento ni experiencia emocional con jugadores.
