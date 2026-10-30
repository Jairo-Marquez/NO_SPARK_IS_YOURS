# NO SPARK IS YOURS - Prototipo A

Implementación para el proyecto adjunto y el GDD v1.1. Requiere Unity **6000.5.5f1** y los paquetes que ya contiene ese proyecto.

## Instalación

1. Cierra Unity y extrae el ZIP.
2. Copia la carpeta `Assets` del ZIP en la raíz de tu proyecto, donde ya están `Assets`, `Packages` y `ProjectSettings`. Combina las carpetas. **No borres tu carpeta Assets.**
3. Se añade únicamente `Assets/NoSpark/` y su `.meta`. No hay archivos originales que reemplazar en el proyecto inspeccionado. Conserva todos los `.meta` incluidos.
4. Abre el proyecto con Unity **6000.5.5f1** y espera la importación.
5. Abre `Assets/NoSpark/StageA/Scenes/NoSpark_EtapaA.unity` y pulsa **Play**. Haz clic en Game si necesita foco.

La escena ensambla automáticamente cámara, geometría, enemigos, proyectiles, interfaz y referencias al comenzar Play. Antes de Play contiene el controlador con referencias serializadas y un esquema de la primera sala mediante Gizmos. No necesita configurar capas, etiquetas, Build Settings, paquetes ni asignar componentes a mano.

También puedes abrirla desde **NO SPARK IS YOURS > Etapa A > Abrir escena de prueba**. El menú de validación inspecciona los assets importados y las referencias. El menú de copia crea otra escena usando las API del editor, en una ruta nueva dentro de Assets; es opcional.

## Controles

| Acción | Control |
|---|---|
| Movimiento en ocho direcciones | WASD; también flechas del asset existente |
| Apuntado independiente | Ratón |
| Aguja básica continua | Clic izquierdo mantenido |
| Esquiva | Espacio |
| Canal A, cuando usa Manual | Clic derecho |
| Canal B, cuando usa Manual | Q |
| Canal que usa Paso | Se activa automáticamente al terminar una esquiva |
| Consultar bastidor / editar en seguridad | Tab |
| Confirmar preparación o revisión e iniciar | F; también botón del panel |
| Relé / salida de sala resuelta | E cerca del elemento |
| Pausa / cerrar panel | Esc |
| Reiniciar ensayo completo | R |

Inicialmente A = Manual + Dardo + Chispa y B = Paso + Halo + Escarcha. Q no activa un canal configurado con Paso. El panel permite intercambiar las piezas iniciales sin duplicarlas. La casilla cedida conserva su efecto reservado y queda sellada.

## Cómo comparar conservar y ceder

1. En la entrada selecciona **Conservar Chispa** y confirma. Marca con el Dardo del canal A y sigue con la aguja: otro impacto propio descarga 8 a otro enemigo situado a 70 px como máximo. Si no hay secundario, la marca continúa hasta caducar. Un zigzag identifica la marca.
2. Resuelve el encuentro. El rombo ámbar de la derecha es la salida: acércate y pulsa E.
3. En el taller puedes mantener la decisión, recuperar Chispa o cederla y elegir Cruce/Borde. La previsualización de las dos salas siguientes no modifica el estado real. **Cancelar cambios** restaura la selección anterior. Una modificación de cesión/trazado confirmada consume la única revisión.
4. Las salas 2 y 3 usan esa decisión; no hay otra revisión. Al cerrar una sala desaparecen peligros residuales y se restauran cargas y recargas, sin curar integridad. Al terminar el circuito se recupera Chispa.
5. Pulsa R y repite con la misma configuración, eligiendo **Ceder - Cruce** o **Ceder - Borde** desde la entrada. Son las mismas plantillas y posiciones enemigas. Compara posición, prioridades y riesgo, además del resultado numérico.

Cada pareja comparte tres indicadores. Agujas, habilidades originales y proyectiles originales del Artillero pueden cargarla. El tercer impacto inicia un aviso de **0,8 s**, seguido de un arco instantáneo de **18** y recuperación de **2,5 s**. Un mismo identificador de ejecución cuenta una sola vez por pareja. El aviso discontinuo y el arco usan el mismo segmento y anchura. La red puede dañar al protagonista; la esquiva invulnerable y la protección tras recibir daño se respetan.

## Alcance implementado

- Movimiento normalizado, apuntado, aguja, esquiva con barrido contra muros, invulnerabilidad y protección tras daño.
- Dos reservas independientes; Manual/Paso, Dardo/Halo, Chispa/Escarcha; coste y recarga del GDD. Habilidades neutrales después de ceder.
- Podador, Artillero y Corredor provisionales: movimiento, avisos, ataque, daño y muerte única.
- Tres salas fijas con dos parejas de conductores, Cruce y Borde, entrada segura y una revisión de taller.
- HUD, consulta pausada del bastidor, cancelación de previsualización, derrota y reinicio. Resultados en memoria durante Play para comparar el ensayo anterior.
- PNG adjunto copiado sin alterar sus píxeles; importación como sprite con transparencia real, filtro Point. Ojos ámbar provisionales al apuntar hacia abajo; no es animación final.

El taller después de la primera sala y la recuperación al terminar la tercera pertenecen al **circuito de ensayo**. No representan la estructura de siete encuentros y guardián de un distrito de campaña. No se añaden recompensas ni progresión por repetirlo.

## Inspección y protección

Se inspeccionaron `AGENTS.md`, la skill unity-cli, `player.cs`, `SampleScene`, `Square.prefab`, el asset de acciones, los ajustes URP y los archivos de versión y paquetes. El script original tiene Start/Update vacíos, pero no se reemplazó. La escena original conserva su cámara, luz y prefab.

Se reutilizan Move, Attack, Jump, Interact y UI/Point de una **copia temporal** de `InputSystem_Actions.inputactions`. Look contiene delta de ratón, por eso el apuntado absoluto usa Point. A/B, F, R, Tab y Esc se añaden solo a la copia en memoria. El asset y la configuración global de entrada permanecen intactos.

El material sin iluminación se referencia desde el material URP 2D que ya usa `Renderer2D.asset`; no se añade ni cambia ningún shader o renderizador. Las colisiones consultan componentes locales, sin editar la matriz física ni las capas del proyecto.

La comparación SHA-256 con el ZIP original confirmó que **ningún archivo original fue modificado o eliminado**, incluidos todos los archivos fuera de Assets. Todos los archivos de esta entrega son nuevos. `ARCHIVOS_ENTREGADOS.txt` enumera las rutas. Para revertir únicamente esta entrega elimina `Assets/NoSpark/` y `Assets/NoSpark.meta`.

## Comprobaciones y pendientes

**Realizado aquí:** lectura del proyecto/GDD, revisión estática de código y ensamblados, análisis de YAML/JSON, identificadores de recursos y componentes serializados, transparencia del PNG, comparación de archivos originales y verificación de contenido del ZIP. El informe detallado está en `VERIFICACION.txt`.

**No realizado:** compilación C#, importación de estos assets en Unity, Play Mode, ejecución de los tests NUnit, compilación de shaders del paquete URP, medición de FPS ni pruebas con jugadores. No hay editor Unity ni unity-cli disponibles en este entorno. Las pruebas suministradas están preparadas para **Window > General > Test Runner > EditMode > NoSpark.StageA.Tests**; no se presentan como aprobadas.

**Incidencia previa conservada:** `manifest.json` declara URP 17.6.0, mientras `packages-lock.json` registra URP 17.5.0 integrado. No se tocó ninguno. La resolución efectiva debe comprobarse al abrir el proyecto con su editor exacto; este prototipo no solicita actualizar paquetes.

**Errores conocidos:** no se detectaron referencias estáticas locales sin destino en la entrega. Esto no acredita ausencia de errores de importación, compilación o ejecución; quedan pendientes las comprobaciones de Unity indicadas arriba.

**Limitaciones de etapa A:** arte y movimientos visuales provisionales; navegación local para estas tres plantillas; sin audio, mando completo, guardado, inventario de reserva, economía, reliquias, reacciones avanzadas, otras leyes, campaña ni distritos de producción. El zoom, la legibilidad, los valores de enemigos y el balance están pendientes de probar. La resolución lógica de referencia es 640 x 360, con UI escalable; no se ha validado escalado entero en todos los monitores.

`PRUEBAS_EN_UNITY.md` contiene el recorrido de aceptación y los casos de riesgo que faltan ejecutar.
