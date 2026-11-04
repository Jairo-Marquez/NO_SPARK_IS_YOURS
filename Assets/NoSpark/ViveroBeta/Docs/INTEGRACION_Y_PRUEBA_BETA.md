# Hito 04 · Vivero Beta integrado

Base: `NO_SPARK_IS_YOURS-main (3).zip`, correspondiente al commit `5941da2` indicado por el usuario. El ZIP no contiene un historial Git verificable; su SHA-256 exacto está en el manifiesto. Se trabaja sobre Hito 03, sin aplicar incrementales anteriores ni migradores históricos.

## Instalar

1. Salir de Play y guardar una copia recuperable del proyecto actual.
2. Ejecutar opcionalmente `python Entrega/Verificar_Beta.py --project RUTA_PROYECTO --phase before`. El verificador solo lee archivos. Si la base difiere, revisar el diff antes de reemplazar trabajo local.
3. Copiar únicamente `Assets` del incremental a la raíz del proyecto. Los seis scripts existentes modificados conservan sus `.meta` íntegros; las demás rutas son nuevas. No copiar Entrega dentro de Assets.
4. Abrir Unity **6000.5.5f1** y esperar la importación/compilación. Revisar cualquier modificación inesperada de Packages, ProjectSettings o URP, sin aceptarla como parte de esta instalación.
5. Abrir **Assets/NoSpark/ViveroBeta/Scenes/NoSpark_Vivero_Beta.unity** y Play. No hace falta registrar escenas en Build Settings. Repetir el verificador con `--phase after`.

El ZIP incluye manifiesto con hashes antes/después, respaldo de los seis scripts existentes y sus metadatos, diff y evidencia estática. Las escenas y recursos de A, B1, VS0, VS1 y Alpha se conservan byte por byte. Los cambios compartidos son puntos opcionales de extensión, con comportamiento anterior por defecto.

## Ciclo de expedición

Entrada → efecto adicional / build / primera ruta → encuentro → recompensa / reserva / ruta siguiente → … → cuarto encuentro → taller → tres principales restantes → Jardinero → oferta final / extracción / resultado.

Siguen siendo siete principales y un guardián. Cada posición principal ofrece ruta directa o de flanqueo, con un perfil físico diferente: coberturas, posiciones y composición de amenazas; algunas bifurcaciones cambian rescate por desconexión. Las variantes vuelven al mismo paso siguiente. Confirmar una ruta cierra la alternativa; no añade encuentros ni permite cobrar la alternativa descartada. El guardián es único y compartido por ambas rutas.

El panel muestra objetivo, funciones enemigas, premio y planos de las dos posiciones siguientes, con ambas alternativas si aún no se han elegido. Los planos utilizan las coordenadas reales de las coberturas, interacciones e infraestructura. Ámbar identifica instalación local; cian representa infraestructura cedida; apagado se muestra atenuado.

## Recompensas y build

- Primera entrada: oferta adicional de Chispa/Escarcha, ambas garantizadas; puede omitirse sin cobrar. La build base mantiene sus efectos iniciales.
- Cada principal no jefe paga **10 remaches** y ofrece **tres piezas**, excepto el tercero, con **tres reliquias**. El Jardinero paga **30** y ofrece tres reliquias.
- Elegir una carta consume la oferta. Rechazar la oferta completa paga **8** adicionales; reciclar una pieza de la oferta paga **6**, una reliquia **10**. Ninguna opción puede cobrarse dos veces.
- Las dos primeras ofertas de piezas incluyen Abanico y Paso/Aguja para cumplir las garantías de forma no básica y activador no Manual. No se ofrecen piezas cuyo desbloqueo corresponde a otros distritos.
- Hay **seis espacios de reserva**. Equipar intercambia con la pieza anterior; no crea copias. Con reserva llena, se puede reciclar antes o marcar explícitamente una reserva para reemplazarla y reciclar su contenido por 6.
- Cada pieza muestra su comportamiento, coste/recarga o suplemento. La build muestra activador, forma, efecto, coste efectivo, recarga, capacidad y regeneración de cada canal. Los botones comparan pieza anterior y nueva.
- Reciclar una pieza equipada deja el valor neutral del GDD: Manual / Dardo / Neutro. Las casillas neutrales no se pueden reciclar repetidamente para generar moneda.
- La casilla del efecto cedido permanece reservada y protegida; no se puede reemplazar ni reciclar hasta recuperar la cesión. Se pueden cambiar las otras piezas del canal.
- Hay **tres ranuras de reliquia**, con reemplazo explícito que recicla la anterior por 10. El catálogo de esta entrega contiene cuatro reliquias con efectos funcionales: Batería ancha, Dínamo ligero, Aislante y Costura firme.

| Reliquia | Efecto implementado |
| --- | --- |
| Batería ancha | Ambos canales: capacidad 65 y regeneración 6/s en la carcasa inicial |
| Dínamo ligero | Ambos canales: capacidad 40 y regeneración 9/s; excluye Batería |
| Aislante | Reduce 40% el daño de aparatos cedidos; no reduce la instalación local ni ataques enemigos |
| Costura firme | Recupera 10 de integridad al resolver el guardián, sin superar el máximo ni repetir el pago |

El modelo identifica cada reliquia por su identidad de catálogo y no equipa copias repetidas simultáneamente; sí permite sustituir/reciclar una reliquia poseída. No se inventa una regla de acumulación de copias. El catálogo completo de reliquias y los desbloqueos de campaña no forman parte de esta entrega; no se ofrecen cartas sin implementación.

## Taller después del cuarto

Cuatro piezas de **30**, una reliquia de **55**, cura de **30 integridad por 25** una vez por distrito y renovación de stock por **15**. Las compras validan dinero, espacio y compatibilidad antes de descontar. Un artículo vendido no se vuelve a comprar hasta renovar; renovar no restaura la cura. La selección de stock es una secuencia curada del catálogo disponible, no un sorteo nuevo al abrir/cerrar la ventana.

Primero se resuelven compras/build en el panel Beta. Al continuar se abre el bastidor existente para confirmar conservación, cesión o revisión de trazado con F. Cancelar ese borrador no altera la cesión confirmada. La revisión de cesión conserva la transacción y los límites existentes; no se sustituye por una simulación.

## Controles

Durante el combate: WASD, ratón, clic izquierdo aguja, Espacio esquiva, clic derecho A / Q B si Manual, Tab consulta, Esc pausa. E interactúa con cierres/interruptores y confirma salidas. R comienza otra expedición, con build inicial, sin remaches ni rutas heredadas.

Las ofertas y compras se realizan con los botones del panel desplazable; no avanza el combate, no se gasta carga y no se acumula input mientras está abierto. Después de resolver una recompensa y elegir ruta, confirmar el panel y pulsar E en la salida. En entrada/taller, confirmar después el bastidor con F. La extracción de rescate/desconexión se detiene primero en la recompensa; una segunda E tras resolverla continúa el recorrido.

## Dos recorridos manuales de aceptación

**Expedición 1:** conservar Chispa, elegir rutas directas; obtener Abanico y equiparlo en A; elegir Batería en la tercera oferta. Comparar 65 de capacidad y 6/s, coste del efecto personal y conductores apagados. En taller, con remaches suficientes, comprar Costura firme y comprobar la cura de 10 tras el Jardinero.

**Expedición 2:** reiniciar; ceder Chispa/Cruce y elegir flanqueos. Equipar Aguja o cambiar una forma, elegir Dínamo o Aislante. Comprobar habilidad real al impactar una aguja, reserva distinta, variación del objetivo/geometría/enemigos y conductores activos. Con Aislante, un arco cedido de 18 debe causar 10,8; la instalación local sigue causando 18. No modificar vidas enemigas para alargar las partidas.

Checklist adicional:

- A/B1/VS0/VS1/Alpha conservan controles, escenas independientes, reglas y pruebas anteriores.
- No se puede cerrar una decisión con oferta pendiente o ruta sin confirmar; las alternativas descartadas permanecen inaccesibles.
- Intentar comprar sin dinero, tomar una carta con reserva llena sin reemplazo, repetir compra/pago/rechazo y equipar Batería junto con Dínamo: la transacción debe rechazarse sin perder recursos.
- Reciclar piezas/reliquias y reemplazar con reserva llena: verificar importes exactos y ausencia de copias.
- Renovar después de comprar cura: no repone la cura. Comprar reliquia en una ranura ocupada: recicla únicamente la anterior.
- Rescate y desconexión mantienen victoria sin matar enemigos; matar a todos no reemplaza los tres objetivos.
- Cancelar y confirmar revisión del taller; comprobar suplemento de Chispa, sello y trazado en los siguientes encuentros.
- Derrota, reinicio y resultado: se descarta la moneda, no reaparecen pagos, se reconstruye la build inicial y no se duplican cámaras/HUD/controladores.
- Probar scroll, botones y legibilidad en 1280×720, ventana pequeña y pantalla ancha; verificar que no se dispara al elegir cartas.

## Validación y límites

No hay Unity/CLI ni compilador C# disponible en el entorno de autoría. Se han realizado verificaciones estáticas y de integración de archivos, no importación ni ejecución de NUnit. En Test Runner/EditMode ejecutar **114 casos en fuente: 92 de regresión y 22 nuevos**, comprobar el descubrimiento real y guardar XML/consola. Las integraciones nuevas ejercitan dos expediciones con daño controlado y verifican Aislante; no sustituyen jugar con controles reales.

No se presenta como Beta terminada ni certificada hasta aprobar compilación, todos los casos y ambos recorridos manuales. No se afirma duración medida.

La entrega no añade guardado/reanudación, hitos permanentes, otro distrito ni catálogo completo de reliquias. La oferta del guardián se obtiene y puede equiparse, pero continuar a un distrito siguiente sigue fuera de este recorrido. R inicia una expedición nueva. Persisten las limitaciones heredadas de Alpha que requieren evaluación manual de navegación, legibilidad y presupuesto de peligros del guardián; no se declaran resueltas por las pruebas de economía.

Se corrigieron solapamientos de posiciones de enemigos/nodos detectados en perfiles Alpha creando copias propias para Beta. Los perfiles originales Alpha no se editaron. Los hashes y coordenadas de las variantes están incluidos en la evidencia estática.

## Recuperación

Con Unity cerrado y sin trabajo posterior, restaurar únicamente los seis scripts y sus metadatos de `Entrega/Respaldo_pre_Beta.zip`. Retirar solo las rutas nuevas del manifiesto cuyos hashes sigan coincidiendo. Si hay cambios locales, combinar manualmente el diff. No borrar Assets ampliamente ni usar reset destructivo. No se ejecutaron migradores históricos, commits, push ni creación de ramas.
