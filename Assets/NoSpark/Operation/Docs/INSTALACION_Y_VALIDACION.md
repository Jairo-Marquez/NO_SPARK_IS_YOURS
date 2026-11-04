# Hito 05 · candidato integrado sobre ca7ff3b

No equivale a Etapa C completa. Unity y el compilador C# no están disponibles en el entorno de producción de este ZIP. Las 114 pruebas aprobadas corresponden a Hito 04 y a la validación comunicada por el usuario, no a este paquete.

## Instalación segura

1. Cierra Unity. Conserva el proyecto limpio de Hito 04 ca7ff3b y una copia completa fuera del proyecto.
2. Extrae solo la carpeta `Entrega` en una carpeta temporal. No superpongas todavía `Assets` manualmente.
3. Con Python 3, verifica sin escribir:

```text
python Verificar_Instalar_Hito05.py --project "C:/ruta/NO_SPARK_IS_YOURS" --package "C:/ruta/NO_SPARK_HITO05_OPERACION_incremental.zip"
```

4. Solo si informa `VERIFIED_READ_ONLY`, instala con los mismos argumentos y `--install`. Primero valida todos los hashes de la base; cualquier diferencia detiene el proceso sin sobrescribir. Los archivos idénticos se omiten. Se crea un ZIP de recuperación junto al proyecto y se verifican los hashes posteriores. Si falla la escritura se revierten los archivos aplicados por el instalador.
5. No se modifica Packages, ProjectSettings, URP, AGENTS ni configuración de entrada. El instalador no modifica el repositorio Git.
6. Abre Unity 6000.5.5f1, espera importación y revisa Console. Si hay errores, no continúes el ensayo: conserva el log para corregirlos.
7. En Test Runner ejecuta EditMode completo. Hay 143 casos identificados en código: 114 anteriores sin cambios y 29 nuevos. Todos están pendientes de ejecución para Hito 05. Algunos casos usan EnterPlayMode desde EditMode, como las pruebas anteriores.
8. Abre exactamente `Assets/NoSpark/Operation/Scenes/NoSpark_Operacion_Fundicion.unity` y pulsa Play. No hay que añadir escenas a Build Settings ni modificar ProjectSettings para probar en el editor.

## Restauración

El ZIP de recuperación creado por el instalador contiene los originales que existían y `new_files.json`. Con Unity cerrado, restaura esos originales y retira exclusivamente los archivos nuevos listados si aún coinciden con el SHA del incremental. Conserva cualquier archivo que hayas modificado después de instalar. El paquete también incluye `Respaldo_base_archivos_modificados.zip`, hecho directamente del ZIP de base, pero la copia creada en tu proyecto es preferible.

Los guardados de pruebas manuales se encuentran en `Application.persistentDataPath/NoSpark/operation-v1.json`, con `.bak` y `.tmp`. No están dentro de Assets. Para empezar una prueba de perfil desde cero, copia primero toda esa carpeta a un lugar seguro y aparta los archivos originales con el juego cerrado. No borres un perfil que quieras conservar. Los tests nuevos usan carpetas temporales aisladas.

## Controles y recorrido

- WASD mover; ratón apuntar; clic izquierdo aguja; espacio esquivar.
- Clic derecho canal A; Q canal B. Manual requiere pulsación; Paso se activa al finalizar la esquiva; Aguja al primer contacto original. Ritmo, tras desbloquear Fundición, conserva hasta cuatro marcas de agujas básicas.
- E: interacción, extracción y salida. En rescate abre los tres cierres; en desconexión apaga los tres interruptores. Eliminar enemigos no es requisito de esos objetivos.
- Tab: bastidor; Esc: pausa. F confirma cesión/trazado en entrada o taller. R conserva su comportamiento en Beta; en la operación el reinicio se hace desde el refugio para no descartar un intento por accidente.
- Paneles de recompensas, taller, rutas y build: botones y rueda de desplazamiento. La simulación permanece detenida durante decisiones.

Refugio → elegir carcasa → nueva operación → efecto adicional → ruta → confirmar decisiones → conservar/ceder Chispa y Cruce/Borde → F. Tras cada encuentro resuelve una oferta y elige el siguiente camino; E en la salida avanza. Después del cuarto, compra/equipa si conviene y confirma la revisión en el bastidor. Tras Jardinero, E lleva a una nueva entrada segura de Fundición, con integridad, remaches y build conservados y Chispa recuperada. El segundo distrito repite la estructura con objetivos y enemigos propios.

Tras Campana resuelve su oferta, vuelve al recinto seguro, busca los tres hexágonos de cobre al norte y al sur y pulsa E junto a cada uno. El panel final permite confirmar restauración y regresar al refugio. Se desbloquean Custodia, Ritmo, Lanza y Brasa para próximos intentos; Corredora se desbloquea al completar un rescate. Acumuladora y operaciones futuras permanecen bloqueadas.

## Guardado disponible y límite crítico

Se guardan puntos seguros: entradas, recompensas resueltas o pendientes, talleres y válvulas posteriores al jefe. Se conservan identidad del intento, perfil, sala/fase, integridad/carga, build/reserva/reliquias, remaches, pagos, rutas elegidas, oferta generada, inventario de taller, compra retornable, cesión y revisión. La copia recuperable, versión y checksum evitan aceptar documentos incompletos como válidos. No se repueblan salas ya resueltas al reanudar.

**No se guarda una suspensión exacta durante combate ni durante avisos ambientales.** Cerrar entonces conserva el último punto seguro. No hay garantía de conservar decisiones tomadas después del último guardado correcto. Los contadores históricos de combate y posición exacta dentro de una sala segura no se restauran. Esta limitación impide aprobar Etapa C completa.

## Checklist manual obligatorio

- [ ] Importación y compilación sin errores; guardar Console completa.
- [ ] Ejecutar las 114 pruebas anteriores y las 29 nuevas, exportando XML del Test Runner. No convertir este checklist en resultados aprobados.
- [ ] Stage A, B1, VS0, VS1, Alpha y Beta: abrir escenarios originales y completar una regresión manual de movimiento, daño, objetivo y salida.
- [ ] Resoluciones 1280×720, 1366×768, 1920×1080 y 640×360: leer ofertas largas, precios, selección, comparación, ayuda y rutas a las tres escalas de texto. Verificar que el scroll permite llegar a todos los botones.
- [ ] En cada resolución, comprobar que HUD y avisos no ocultan al jugador, amenazas, puertas ni objetivos. A 640 se resume el HUD y la información completa queda en el bastidor. Ajustar antes de aprobar si algo se corta.
- [ ] Primera operación: conservar Chispa, rutas de presión/directas; registrar build y economía en ambos talleres.
- [ ] Segunda operación: ceder Chispa, usar rutas de flanco y otra carcasa/build. Verificar diferencia real en coste del canal, red peligrosa, geometría y enemigos.
- [ ] Completar rescate con enemigos vivos y desconexión sin matar todo; verificar cobertura OFF, instalación OFF y núcleo OFF.
- [ ] Confirmar que las alternativas de ruta se cierran y que hay siete principales más guardián en cada distrito.
- [ ] Verificar llegada a Fundición sin curación gratuita, pérdida de inventario o reinicio monetario; la cesión y su revisión empiezan de nuevo en el distrito.
- [ ] Comprobar cada familia: cono del Remachador, tres proyectiles del Artillero, escudo orientado del Escudero y franja anunciada de la Prensa.
- [ ] Campana: cono, filas paralelas entre columnas, tres golpes con aviso individual, recuperación, cobertura y red de Chispa que intercepte o afecte el combate. Medir duración real; no hay medición realizada.
- [ ] Comprar, sustituir, reciclar, rechazar, curar y renovar. Cura una vez por distrito; renovar no la repone. Batería y Dínamo se excluyen.
- [ ] Aislante solo reduce instalaciones cedidas; Costura cura 10 por guardián; Fusible deja 1 integridad y se consume; Cámara devuelve una compra intacta, sin duplicar pieza o saldo.
- [ ] Guardar con oferta pendiente, reanudar, obtener/rechazar una vez; no se duplica el pago ni cambia la oferta.
- [ ] Guardar en taller después de comprar/curar/renovar y después de gastar revisión; reanudar conserva transacciones y casilla cedida original, incluso con efectos iguales en ambos canales.
- [ ] Salir y volver desde cada distrito; no reaparecen encuentros resueltos. Reanudar se abre en pausa segura.
- [ ] En una copia del guardado, truncar el principal y comprobar recuperación desde `.bak`; una versión futura debe bloquearse sin sobreescritura.
- [ ] Perder una expedición: remaches descartados, hitos anteriores conservados. Nuevo intento limpia rutas, tienda y ofertas del anterior.
- [ ] Abrir las tres válvulas tras Campana; no conceder restauración con cero, una o dos. Regresar al refugio, cerrar/abrir y comprobar Custodia y piezas de Fundición.
- [ ] Probar daño asistido 100/75/50/25 %, velocidad de ataques nuevos 100/90/80 %, texto escalable y destellos reducidos. Las ayudas no bloquean hitos.
- [ ] Documentar problemas de lectura, colisión, navegación, balance, duración, rendimiento y audio. No hay audio nuevo ni validación con mando.

## Pendientes de diseño que necesitan respuesta

Para cada una de las dos investigaciones de GDD 14.3 faltan: pista concreta, condición de solución, herramienta de préstamo y premio permanente único. El documento no los enumera. No se han inventado ni concedido premios. La estructura investigable y su integración jugable aún están pendientes de implementación tras aprobar esas decisiones.
