> **Corrección B1:** antes de incorporar este paquete, sigue `CORRECCION_B1.md`. Requiere migrar rutas; las instrucciones de copiar nueve scripts de este documento pertenecen a la primera entrega y quedan sustituidas. Los controles y el recorrido de juego siguen vigentes.

# NO SPARK IS YOURS — B1 incremental

Ampliación de Etapa A para Unity **6000.5.5f1**, C# y URP 2D. Reglas: GDD v1.1, secciones 5–9. B1 incluye una sala de comparación, tres activadores, cuatro formas, tres efectos personales y dos leyes. La escritura de partidas no está implementada.

## Base utilizada

Proyecto original `Packages.zip` con la entrega `NO_SPARK_IS_YOURS_EtapaA_Assets.zip` integrada. Las 77 entradas de aquella entrega coincidían byte por byte con la base antes de comenzar B1. SHA-256 del ZIP A:
`b0fdbff05b25e58b73ba219efd1e1cd907e943e0d0bb8f485f0730922635ccf7`.

El usuario confirmó que A funciona en su editor. Eso no constituye una ejecución de B1 por parte del asistente. No se recibió un nuevo proyecto posterior a aquella entrega; cualquier edición local adicional debe conservarse y compararse antes de reemplazar los nueve scripts indicados en el manifiesto.

## Incorporación

1. Sal de Play y cierra Unity. Conserva una copia de `Assets/NoSpark/` para poder volver al estado anterior.
2. Consulta `ARCHIVOS_B1.txt` y, si editaste los scripts de A, compara sus hashes con `BASE_ARCHIVOS_MODIFICADOS.json` antes de reemplazarlos.
3. Extrae el ZIP y **fusiona su carpeta `Assets/` con la carpeta `Assets/` del proyecto**. Sustituye únicamente los nueve scripts enumerados. No borres la carpeta original.
4. Conserva los `.meta` existentes. El ZIP incluye `.meta` de recursos nuevos; no vuelve a incluir los `.meta` intactos de scripts modificados.
5. Abre con Unity 6000.5.5f1 y espera la importación. No se requiere instalar paquetes, asignar referencias ni registrar escenas en Build Settings.
6. Abre `Assets/NoSpark/StageB/Scenes/NoSpark_EtapaB1.unity` y pulsa Play. También existe el menú `NO SPARK IS YOURS > Etapa B1 > Abrir comparación`.

La escena A sigue en `Assets/NoSpark/StageA/Scenes/NoSpark_EtapaA.unity`. La sala, cámara y HUD de ambos ensayos se construyen al comenzar Play, como en la entrega A.

No hay movimientos ni eliminaciones. Copiar el ZIP basta para incorporar el cambio. Para revertir: restaura los nueve scripts desde tu copia, retira **solo** los archivos nuevos enumerados en el manifiesto y sus `.meta`, y elimina carpetas nuevas únicamente si quedan vacías. No retires otros recursos añadidos por ti.

## Recorrido de B1

La entrada abre el panel seguro. Los botones bajo cada canal recorren activadores, formas y efectos. No son desbloqueos ni una economía de campaña; son un catálogo técnico de ensayo.

Configuración inicial de B1: A = Manual / Dardo / Chispa; B = Paso / Halo / Resina. Escarcha está disponible en el botón de efecto. A conserva su inicio original: Manual / Dardo / Chispa y Paso / Halo / Escarcha.

Selecciona **Conservar**, **Chispa/Cruce**, **Chispa/Borde**, **Resina/Cruce** o **Resina/Borde**. Para ceder, el efecto debe estar equipado. El panel indica el canal sellado, la pérdida del efecto/suplemento y la ganancia ambiental. Los dos mapas representan la misma sala con ambos trazados. Cancelar descarta todas las ediciones sin tocar los canales ni la ley confirmados.

Pulsa F o «Confirmar e iniciar». En cada ensayo se mantienen geometría, enemigos, posiciones, integridad inicial y recursos. Elimina las tres amenazas. E en el rombo de salida muestra el resultado. R regresa al panel y repite con los **últimos canales y decisión confirmados**; el resultado anterior permanece en memoria. Salir y volver a Play restaura los valores iniciales del perfil.

La casilla de un efecto confirmado como cedido permanece reservada: puedes variar activador y forma, pero no sustituir ese efecto. Para editarlo, confirma Conservar y pulsa R. Si ambos canales tienen el mismo efecto, solo se sella uno; el panel identifica cuál.

## Controles

| Acción | Control |
|---|---|
| Mover / apuntar | WASD o flechas / ratón |
| Aguja básica | Botón izquierdo mantenido |
| Esquiva | Espacio |
| Activación Manual A / B | Botón derecho / Q |
| Paso | Automático al finalizar una esquiva |
| Aguja como activador | Automático en el primer contacto de una aguja básica original |
| Panel / pausa | Tab / Esc |
| Relé o salida cercana | E |
| Confirmar e iniciar / repetir | F / R |

Q y botón derecho solo disparan los canales configurados como Manual. Consultar el bastidor en combate pausa la simulación, sin permitir editarla.

## Verificación y límites

Consulta `VALIDACION_B1.md`: se efectuaron comprobaciones estáticas y del ZIP. **No se ejecutó Unity, no se compiló, no se importaron assets en el editor y no se ejecutaron las pruebas NUnit/Play.** Hay pruebas y un recorrido de aceptación para realizarlas en el proyecto.

No hay campañas, rescate, desconexión, cuarto enemigo, guardián, tienda, persistencia, arte final ni publicación. B1 no se presenta como toda la Etapa B.
