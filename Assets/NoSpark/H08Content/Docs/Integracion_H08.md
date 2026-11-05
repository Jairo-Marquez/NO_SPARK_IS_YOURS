# Hito 08 Vivero de Cobre

Módulo de ambiente cenital para NO SPARK IS YOURS. Base inspeccionada: exportación de GitHub de `Jairo-Marquez/NO_SPARK_IS_YOURS` identificada en el comentario ZIP como `83ed01e48f6cc3ff3e3987777199af5f5dc2287b`. El proyecto indica Unity **6000.5.5f1**.

![Plano del módulo con la ruta sur, trece puntos y las dos variantes del enlace](Plano_H08.png)

El plano se compuso con los PNG y el plano local entregados. Sirve como referencia de arte y coordenadas. La apariencia del shader y el encuadre del anfitrión se comprueban al integrar en Unity.

## Recorrido

La entrada oeste `(-9, -3)` lleva por la calzada sur a la salida este `(9, -3)`. Tres rejillas y flechas de cobre orientan el tránsito. La ruta mantiene el mismo trazado en ambos estados y deja el riego fuera del camino principal.

- **Semilleros al noroeste.** Desde la calzada, subir por x = −7. Los bancales forman un paso transversal hacia x = −4. La cinta, el bancal y la puerta sellada cuentan qué quedó sin terminar.
- **Servicio central.** El ramal por x = 0 acerca a las bombas y a la mesa. Desde el cruce superior se ven el injerto y la muesca. Las dos agujas del riego permanecen a cero.
- **Placas y embarque al este.** Los ramales por x = 4 y x = 7 conectan los relevos y las cajas. El relé exterior reconoce el tránsito. Al sur se lee la señal independiente de Fundición.

## Puntos del plano

Todos son observaciones. Su lectura deja información al jugador y no entrega recursos ni modifica el progreso. Las placas del escenario indican lugares de interés. World decide qué entradas puede leer el perfil y cómo mostrarlas.

| N.º | ID bajo `h08.vivero.` | Coordenadas locales | Título | Condición |
|---:|---|---|---|---|
| 1 | poste | (−8.8, −2.35) | Poste de reparto | always |
| 2 | bancal | (−5.5, 1) | Bancal de injertos | always |
| 3 | deposito | (−7, 2.78) | Depósito sellado | always |
| 4 | valvula | (−0.23, 0.66) | Bomba de riego | always |
| 5 | mesa | (−1.5, −0.65) | Mesa de mantenimiento | always |
| 6 | nicho | (1.8, 2.15) | Injerto de cobre | always |
| 7 | turno | (5.08, 2.05) | Placas de turno | always |
| 8 | cajon | (5.55, −1.70) | Caja de transporte | always |
| 9 | salida | (8.82, −2.27) | Relé del paso oriental | always |
| 10 | testigo | (8.3, −3.4) | Testigo de Fundición | foundryRestored |
| 11 | nudos | (−7, −0.57) | Cinta de evacuación | firstRescue |
| 12 | marca | (0.05, 2.84) | Muesca de inspección | clue |
| 13 | aislante | (4.65, 0.40) | Aislante de ensayo | research |

El hotspot `h08.vivero.salida` es una observación del relé. El ancla de transición está en `(9, -3)`. La salida y el hotspot tienen responsabilidades separadas.

## Dos estados del ambiente

Con `foundryRestored = false`, los cuatro tramos del conducto sureste y el testigo usan sprites apagados. Con `true` cambian cinco sprites. El testigo pasa a ámbar y los tramos muestran pequeñas señales cálidas. El relé de paso, los bancales, el riego y el depósito se mantienen en el mismo estado. Las huellas sólidas y las posiciones coinciden. El Vivero permanece pendiente de restauración.

Los 26 PNG de arte se dibujaron para este módulo. La paleta combina piedra verde grisácea, cobre envejecido, cerámica y hojas de injerto. Se importan como sprites Point a 32 px/u. El material unlit local mantiene esa paleta sin depender de una luz global del anfitrión.

## Integración en la laptop

1. Comprueba la base `83ed01e`. Extrae el ZIP sobre la raíz del proyecto. Todo su contenido está bajo `Assets/NoSpark/H08Content/`. La importación de Unity genera el metadato de la carpeta contenedora `H08Content` si lo necesita. El ZIP incluye los metadatos de los archivos y subcarpetas del módulo.
2. Añade la referencia `NoSpark.H08Content` al asmdef del consumidor cuando hagas la integración. El módulo depende de `NoSpark.Core` para usar `SolidWall`. El asmdef de pruebas también consulta World y Operation.
3. Pasa un ancla exclusiva del sector a `NoSpark.H08Content.H08ViveroBuilder.Build(anchor, profile.foundryRestored)`. Conserva la raíz devuelta. Se coloca con transformación local identidad respecto del ancla. Elige una escala física unitaria para el radio de interacción y el tamaño del jugador.
4. Asigna al consumidor el `TextAsset` **Data/Vivero_H08.json** del módulo. Lee `version` y `hotspots`. Proyecta cada punto con la transformación de la raíz y evalúa `WorldFacts.Matches` con `requires`. Usa el radio de **1,15 u** y una comprobación de visibilidad. El dato no registra lecturas por sí mismo. Los recursos de `Resources/NoSpark/H08Vivero/` corresponden a la construcción visual y a las huellas.
5. Coloca al jugador en `root.transform.TransformPoint(new Vector3(-9, -3, 0))` y usa `(9, -3, 0)` como ancla de salida. Reserva el sector para sus propias colisiones. Los bordes encierran el escenario. El consumidor activa la transición en el ancla, dentro del recinto.
6. Si reconstruyes el ambiente por cambio de perfil, desactiva la raíz anterior antes de destruirla y construir la nueva. Sincroniza las transformaciones antes de consultar física si necesitas un cast en el mismo frame. Entrada, cámara, interacción, persistencia y transiciones pertenecen al anfitrión.

## Verificación

Desde la raíz del proyecto, o desde el ZIP extraído, ejecuta con Python 3.8 o superior:

```text
python Assets/NoSpark/H08Content/Docs/Validar_H08.py
python Assets/NoSpark/H08Content/Docs/Validar_H08.py --base "ruta/al/ZIP-original.zip"
```

La validación estática comprueba formato y campos JSON, IDs y GUID, hashes, referencias de sprites y del material, límites locales, diferencias visuales previstas y continuidad de la ruta sur. Una búsqueda en malla de **0,125 u** comprueba que cada hotspot tiene una posición de aproximación visible dentro de **1,15 u**, expandiendo las huellas por **0,3375 u**. Ese margen incluye el radio de referencia de 10/32 u del jugador.

En Unity 6000.5.5f1, ejecutar **Test Runner → Edit Mode → H08ViveroTests**. Los casos cubren contrato público, carga del TextAsset y condiciones World, construcción local, diferencias de estado y acceso mediante los colliders construidos. Probar luego en la escena del anfitrión el encuadre, la importación del shader, la lectura de los 13 puntos con perfiles correspondientes y ambos tránsitos. Compilación, importación, tests de Unity y prueba jugada siguen pendientes.

## Referencias de producción

- GDD v1.1, secciones de distritos, Quietud y operaciones. TRAMAVIVA 2.0, secciones 12, 15 y 16. Se conserva el Vivero como tránsito antes de que su estación pueda restaurarse.
- Base `World/Runtime/WorldContent.cs`. Condiciones y radio existentes.
- Base `Core/Runtime/StagePhysics.cs`, `SolidWall.cs` y `PlayerActor.cs`. Visibilidad, huellas y radio del actor.
- `Manifiesto_SHA256.tsv` incluye cada archivo del módulo y sus metadatos, excepto el propio manifiesto. La suma del ZIP cubre el conjunto completo.
