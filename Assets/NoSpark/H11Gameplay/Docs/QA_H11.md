# QA jugable · Devolver el agua

Abre `Assets/NoSpark/H11Gameplay/Scenes/NoSpark_H11_Devolver_El_Agua.unity` en Unity 6000.5.5f1. Prueba en una copia de campaña. En el refugio puedes omitir la introducción, consultar el mapa en la mesa central y preparar operaciones desde el mapa o el terminal de salida.

| Caso | Pasos | Observación esperada |
|---|---|---|
| Desbloqueo | Abre un perfil nuevo. Revisa el mapa. Repite tras ceder Chispa y suspender H10. Finalmente confirma Fundición por su flujo real. | Devolver el agua aparece solo tras confirmar Fundición y abrir H11. |
| Entrada | Inicia Devolver el agua y completa Vivero hasta Jardinero y su oferta. | Conservas el mismo intento, integridad y bastidor. La estación de Vivero sigue pendiente. Apareces caminando en la isla oeste del Embalse. |
| Dos elecciones | E en una de las tomas de la isla oeste. Cruza el primer paso y acciona uno de los dos mandos de la isla central. Repite las cuatro combinaciones. | Cada mecanismo cambia una colisión real. La toma sur empuja hacia atrás. El puente norte tiene corriente a favor. Los dos rodeos secos evitan la corriente. Los pretiles impiden caer. |
| Guardar antes de Bomba | Guarda y vuelve con Esc tras la primera toma. Cierra y abre, y reanuda. | Vuelves a la entrada segura con esa toma y su paso activos. El ciclo de corriente vuelve a empezar. Ni la canaleta ni el mapa se marcan restaurados. |
| Bomba madre | E en la compuerta, prepara el bastidor y confirma el combate. Observa cono, anillo con abertura, corriente transversal y cambios de atraque. Prueba derrota y victoria. | El daño e integridad siguen el combate existente. Derrota termina el intento y mantiene los hitos previos. El combate en curso no es un punto seguro. |
| Oferta única | Vence a Bomba madre, comprueba el pago de guardián y resuelve la oferta. Vuelve a las pasarelas. Guarda y reanuda. | El pago se registra una vez; no reaparece la Bomba ni se repite el premio. |
| Canal y retorno | Pulsa E en uno de los dos canales y observa el flujo. Visita el marcador de retorno. En otro intento elige el otro canal. | Se enciende la canalización elegida. La elección queda en ese intento y no cambia el canon. El perfil cambia solo al confirmar el retorno. |
| Consecuencias | Reabre la partida tras confirmar el retorno. Revisa canaleta, balizas y mapa. Inicia un intento con Acumuladora y mira la oferta inicial. | Canaleta con agua, balizas encendidas, Embalse restaurado. Acumuladora tiene 90 integridad, 65 carga sin reliquias y 135 px/s. Resina aparece junto a Chispa y Escarcha. |
| Regresión | Inicia o reanuda Fundición desde H11. Carga H08/H09/H10 y prueba un guardado antiguo. Prueba abrir un intento H11 en la escena H10 con los scripts actualizados. | Las escenas previas mantienen su recorrido. Un intento H11 pide abrir H11. H08/H09/H10 conservan los datos previos. |
| Presentación | Repite primero sin H11Presentation y luego con sus sprites. | Se avisa una vez en Console de los recursos ausentes; las formas de reserva conservan los avisos y colisiones. |

En Test Runner, abre **EditMode → NoSpark.H11Gameplay.Tests**. Los tres tests `UnityTest` entran en Play desde EditMode. El flujo automatizado acelera combates para probar las transiciones. Usa el recorrido manual para evaluar legibilidad, dificultad y duración real.
