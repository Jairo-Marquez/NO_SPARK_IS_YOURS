# Vivero VS1 · Integración y prueba

Base de esta entrega: `NO_SPARK_IS_YOURS-main (1).zip`, SHA-256 `4d265f2a57a5a548bef29f01eab4d284171f83217da536dd8990617c55151fec`. Es la versión adjunta con VS0 integrado. Los 66 casos aprobados son el estado previo comunicado por el usuario; deben volver a ejecutarse tras integrar VS1.

## Integración

1. Conservar un respaldo del proyecto actual y salir de Play. Comparar los tres scripts compartidos con los hashes `before_sha256` de `Entrega/Inventario_VS1.json`. Ante modificaciones locales distintas de la base adjunta, combinar el diff; no reemplazarlas a ciegas.
   Verificación opcional de solo lectura: `python Entrega/Verificar_Entrega_VS1.py --project RUTA_PROYECTO --phase before`. Después de copiar, repetir con `--phase after`. Un resultado STOP requiere revisar los archivos indicados.
2. Copiar únicamente `Assets` del ZIP incremental a la raíz del proyecto. Los únicos archivos existentes reemplazados son `Core/Runtime/JourneyDefinition.cs`, `StageASession.cs` y `StageHUD.cs`; conservar sus `.meta`. Todo ViveroVS1 y los tres scripts Encounter son nuevos.
3. Esperar la importación en Unity **6000.5.5f1**. No aceptar cambios de Packages, ProjectSettings o URP como parte de esta entrega. No ejecutar ningún migrador histórico.
4. Abrir **`Assets/NoSpark/ViveroVS1/Scenes/NoSpark_Vivero_VS1.unity`** y pulsar Play. No se necesita modificar Build Settings. La escena VS0 permanece en su ruta anterior.
5. Ejecutar `Window > General > Test Runner > EditMode > Run All`: hay **84 casos en fuente**, 66 de regresión y 18 nuevos. Confirmar el número descubierto y guardar el resultado XML real. Las pruebas de integración entran/salen de Play desde EditMode.

`Entrega/Respaldo_Core_pre_VS1.zip` contiene los tres scripts originales con sus `.meta`. `Cambios_Core_VS1.patch` permite revisar el diff. El inventario y la evidencia estática están fuera de Assets, en Entrega; no copiarlos dentro del proyecto.

## Recorrido y controles

| Tramo | Función | Condición de avance |
| --- | --- | --- |
| Entrada segura | Elegir conservar o ceder Chispa/Cruce/Borde | F confirma |
| Entrada | Combate introductorio, coberturas laterales | Eliminar tres amenazas; E en el rombo |
| Cierres | Rescate, recorrido entre tres puntos y pasillos | Abrir I, II, III y llegar al rombo; E extrae con enemigos vivos si se desea |
| Taller seguro | Una oportunidad de revisar cesión/trazado para las salas restantes | F confirma; cancelar no modifica estado; mantener no consume revisión |
| Red local | Desconexión y cambio físico del espacio | I retira cobertura, II apaga instalación local, III apaga núcleo; E confirma extracción |
| Salida | Combate de cierre con geometría e infraestructura distintas | Eliminar cinco amenazas y E en la salida |
| Resultado | Recuperar efecto cedido y mostrar resumen | R reinicia toda la expedición |

WASD mueve; ratón apunta; clic izquierdo dispara aguja; Espacio esquiva; clic derecho activa A si es Manual, Q activa B si es Manual. Tab consulta el bastidor; Esc cierra consulta o pausa. **E** requiere cercanía y línea de visión con el objetivo; no funciona con consulta/pausa abierta. No se añadió una duración de interacción ni un orden obligatorio entre los tres interruptores, ya que el GDD no los especifica.

Los marcadores cuadrados son cierres de rescate; los redondos/hexagonales son interruptores de desconexión. Una, dos o tres barras identifican I/II/III además del color. El estado se refleja en el HUD. La salida pasa de barra roja a señal cian al habilitarse. Cada transición cambia el nombre/número de encuentro y el objetivo del HUD.

En desconexión hay **dos parejas físicas en total**: una asociada a la cesión y otra instalación local neutral independiente. La local tiene anillos ámbar y barras II, y su línea aparece ámbar en la previsualización. Apagarla no recupera Chispa ni modifica la decisión del taller. Se reutiliza ConductorPair; no se crea una tercera fuente ambiental ni una nueva ley. El núcleo es provisionalmente el terminal lógico III que habilita extracción, sin inventar escudos, jefes o daño adicional.

Matar enemigos en rescate/desconexión no abre cierres ni acciona interruptores. Las amenazas son finitas y no reaparecen. Tras confirmar extracción se detienen peligros y se desactivan enemigos residuales, se restauran cargas y recargas y se conserva integridad. No hay recompensas ni progreso permanente nuevos.

## Kit piloto V0.2

- Se copian los 16 PNG originales de 32×32 RGBA, sin cambiar sus bytes. No se importan la maqueta, el atlas, el generador ni las láminas como recursos de gameplay.
- Importador Sprite Single, 32 PPU, Point, sin mipmaps y sin compresión. Cada módulo de suelo ocupa una unidad de mundo. La escala se comprueba mediante metadatos/dimensiones y un test de importación; la lectura visual final requiere Unity.
- La raíz `Kit piloto · decoración SIN colisiones` contiene suelo, perímetro, tuberías y acentos de conductores. No tiene Collider2D. Las jardineras visuales cuelgan de la cobertura lógica, sin añadir colliders; al desactivar la cobertura desaparecen juntas.
- Las paredes del kit son proxies exteriores al borde caminable; sus imágenes no definen la colisión. Los conductores decorativos se sitúan solo bajo dispositivos reales, atenuados; avisos, impactos y daño siguen usando la lógica existente.
- La decoración cian se atenúa para reservar la lectura de peligro a los avisos reales. El kit sigue siendo arte piloto; no se afirma aprobación visual ni medición de rendimiento.

## Validación manual obligatoria

1. Ejecutar A, B1 y VS0 y repetir sus pruebas de movimiento, habilidades, cesión, taller, final y reinicio. Deben seguir siendo escenarios independientes.
2. En VS1, completar una expedición conservando y otra cediendo Chispa. Comprobar que los objetivos se entienden sin consultar código.
3. Rescate: intentar salir con 0/3 y 2/3; debe rechazarse. Abrir los tres cierres con enemigos vivos y extraer. Repetir matando a todos primero: debe seguir exigiendo los cierres.
4. Interacciones: probar lejos, detrás de un muro, durante pausa/Tab y pulsando repetidamente. No deben contarse a distancia, atravesar cobertura ni duplicarse.
5. Taller: cancelar varios borradores, mantener una decisión y confirmar un cambio de trazado. Verificar planos reales de las dos siguientes salas y conservación de integridad.
6. Desconexión: probar interruptores en distinto orden. I debe abrir el espacio de la cobertura; II debe cancelar incluso un aviso local pendiente, conservando la cesión; III debe cambiar núcleo a OFF. Con uno pendiente, no se extrae; con los tres, E en la salida sí permite salir con enemigos vivos.
7. Finalizar y reiniciar. Repetir reinicio y derrota durante rescate/desconexión: cierres, cobertura, instalación y núcleo deben volver a su estado inicial en el siguiente recorrido; no duplicar cámaras/HUD/objetos.
8. Observar a escala de gameplay y en 1280×720 y ventana pequeña: separación visual entre suelo, colisión, objetivo y peligro; comprobar alineación, costuras, controles y enemigos atascados. Medir duración real solo al jugar, sin inferirla del número de salas.

## Estado de validación y límites

En este entorno no hay Unity Editor ni compilador C#. Se ejecutan comprobaciones de archivos, sintaxis, referencias y geometría; **los 84 casos de Unity, la compilación, el recorrido manual, la duración y el rendimiento quedan pendientes**. No hay XML NUnit fabricado ni certificación de A/B1/VS0/VS1 sobre este delta.

Se conserva el tramo comprimido de cuatro encuentros y taller de VS0. El cierre sigue siendo provisional: no sustituye los siete encuentros y guardián de un distrito completo del GDD. La colocación de interruptores, su activación instantánea con E y el uso de una pareja como instalación local son soluciones provisionales de autoría, sin nuevos valores de combate ni reglas permanentes de campaña.

Para revertir, con Unity cerrado y sin cambios posteriores, restaurar únicamente los tres scripts del respaldo y retirar las rutas nuevas identificadas en el inventario tras comparar sus hashes. No borrar Assets ampliamente ni usar un reset destructivo. No se modificaron configuraciones protegidas ni se realizaron commits/push.
