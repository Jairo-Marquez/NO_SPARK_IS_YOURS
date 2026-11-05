# QA de Hito 10 · El precio de encender Trama

Abre `Assets/NoSpark/H10Gameplay/Scenes/NoSpark_H10_El_Precio_De_Encender_Trama.unity` y pulsa Play. Usa una copia del proyecto y respalda la partida. H10 comparte el archivo de campaña de la base en `Application.persistentDataPath/NoSpark/operation-v1.json`. Las pruebas automáticas emplean archivos temporales. Conviene cerrar Unity durante la instalación.

| Prueba manual | Procedimiento | Evidencia exigida |
|---|---|---|
| Entrada y Vivero | Inicia Encender la Fundición desde el refugio. Recorre Vivero. Deja Chispa equipada en uno de los canales y vence al Jardinero. | Mismo recorrido, encuentros y oferta. Visitar o atravesar Vivero no restaura su estación. |
| Conservar | En Fundición, pulsa E en el rombo cerca de la entrada. Purga la válvula. Sube por el norte, rodea la prensa, cruza el postigo y baja al relé. | Postigo norte abierto, sur cerrado y conducto apagado. Chispa sigue en el canal personal. |
| Ceder | En un intento independiente, pulsa E en el hexágono. Purga la válvula y cruza la pasarela sur hasta el relé. | Postigo norte cerrado. Conducto cian, paso sur abierto y casilla de Chispa sellada. El otro canal mantiene su configuración. |
| Orden y vuelta | Intenta avanzar sin preparar el relé. Después de elegir, usa Esc y guarda al refugio. Reabre el juego y reanuda. | Sigue en el mismo intento. Mismo paso abierto desde la entrada segura. Válvula, relé y compuerta se reinician. El horno permanece frío en un perfil sin restaurar. |
| Acceso y combate | Acciona válvula → relé → compuerta. E en la salida. Elige itinerario y confirma en el bastidor. Si cediste, prueba Cruce o Borde. En el taller, revisa la cesión. | El acceso por sí solo no restaura. La primera sala respeta la decisión. La revisión del taller sigue disponible y se gasta al confirmar un cambio. |
| Restauración | Completa Fundición con cada alternativa. Derrota a Campana, resuelve su oferta, abre tres válvulas seguras y confirma el retorno. Cierra y reabre. | Solo tras confirmar se calienta el horno y se habilitan las consecuencias existentes. Se conserva el hito al reabrir y el intento terminado queda cerrado. |
| Sin Chispa | Llega con ambas casillas sin Chispa. Examina el hexágono y luego elige conservar. | Indica el requisito sin escribir la elección ni alterar la casilla. El paso norte queda disponible. |
| Escenas y presentación | Repite con H08/H09 y un guardado anterior. Prueba H10 con y sin el módulo visual de laptop. | Las escenas anteriores mantienen sus conectores. H10 es jugable con señales provisionales. Si H09 intenta reanudar un cruce H10 ya decidido, se informa qué escena abrir. |
