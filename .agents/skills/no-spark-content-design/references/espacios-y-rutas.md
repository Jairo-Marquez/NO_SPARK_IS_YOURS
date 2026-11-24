# Ficha de espacio y comprobación de rutas

Registrar ID estable, nombre provisional, estado editorial, fuente/orden, objetivo observable, entrada segura, salida y regreso. Dibujar cobertura y amenaza de modo que exista una opción legible de observar/retirarse; decoración no debe fingir receptores o esconder avisos. Cantidades, distancias y tiempos candidatos siguen sujetos a prueba humana, no son balance nuevo aprobado.

WorldGraph actual define SpaceDefinition(Id,Label,Encounter) y Connection(Id,From,To,Door,RequiredRoute); Validate exige IDs únicos, destinos existentes, regreso, requisitos reconocidos y conectividad. Su alcance no demuestra accesibilidad jugable ni orden de desbloqueos: comprobar también alcanzabilidad inicial y tras cada restauración, ciclos de bloqueo y rutas opcionales. Los cinco espacios y las doce conexiones dirigidas corresponden al grafo base de Renacimiento documentado en F01 el 13/11/2026. Para cada encargo, usar el inventario de la composición y revisión identificadas en su evidencia.

Ficha de máquina: ID, contrato existente reutilizable, condición de elegibilidad, señales, trabajo interrumpido/confirmado, efecto temporal y persistente separados. La presentación no concede efecto porque termine una animación. Enemigos: ID, patrón candidato o implementado, telegraph, amenaza visible, cobertura y escape; no importar un sistema archivado.

Validación externa: referencias y IDs únicos; todos los nodos alcanzables en estado previsto; salida/regreso coherente; ninguna llave detrás de su propio acceso obligatorio; requisitos declarados; impacto de repetir/cancelar. Añadir controles negativos (destino ausente, ID repetido, bloqueo circular). No ejecutar generadores o pruebas del juego para validar una ficha.

Para El patio que vuelve a respirar, primero descomponer objetivos, itinerario, encuentro y restauración del §14 en fichas candidatas, mapear cada una a contratos y pendientes H5/R04. No crear el contenido ni declarar la slice iniciada desde esta referencia.
