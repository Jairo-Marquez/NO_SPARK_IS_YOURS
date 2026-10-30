# Validación B1

## Comprobaciones efectivamente realizadas

- Inspección de `AGENTS.md`, instrucciones unity-cli, GDD v1.1, scripts, escena, seis prefabs, datos, entrada y ensamblados de A.
- Versión en `ProjectSettings/ProjectVersion.txt`: **6000.5.5f1**. No se modificó.
- La base de A coincidía en las 77 entradas del ZIP entregado. Se creó una copia recuperable antes de editar.
- Comparación SHA-256 de los 948 archivos base no pertenecientes a `.git`: nueve scripts modificados y ningún archivo eliminado. Los otros 939 permanecen iguales, incluidos los archivos fuera de `Assets/`.
- Cero cambios en `.meta` existentes; GUID nuevos sin duplicados; cada recurso nuevo tiene metadatos.
- Revisión léxica local de 25 archivos C#: comentarios, cadenas/interpolaciones y delimitadores; correspondencia de nombres de archivo con clases Unity serializables. **No es un compilador ni valida tipos/APIs.**
- Análisis de 11 archivos YAML serializados y 34 referencias GUID; comprobación de fileIDs locales/externos, referencias de las dos escenas y perfiles. **No equivale a importación en Unity.**
- JSON y nombres de referencias de cinco ensamblados verificados contra los ensamblados existentes.
- Geometría B1 comprobada numéricamente para ambos trazados: dos válvulas o dos parejas; entrada/relé/salida fuera de los peligros; charcos dentro de muros y sin solapar cobertura; ejes eléctricos sin cortar la cobertura de la sala.
- Revisión de valores de enums, catálogo, procedencia terminal, filtros de entrada y ausencia de escritura de partidas/cambios de ProjectSettings/Packages/Build Settings.
- ZIP incremental validado por CRC, rutas exclusivamente bajo `Assets/`, contenido byte por byte igual al resultado y exclusión de archivos intactos. Inventario en `ARCHIVOS_B1.txt`.

## Comprobaciones no ejecutadas

`unity status --project-path ... --format json` devolvió **`unity: command not found`**. Tampoco se encontró editor Unity ni compilador C# disponible. No se instaló ninguna herramienta ni paquete.

Por tanto, **no se ejecutaron** importación de Unity, compilación C#, Test Runner, Play, build de jugador, medición de rendimiento ni evaluación visual/interactiva del HUD. La confirmación previa del usuario se refiere a A antes de B1; no sustituye estas verificaciones.

## Pruebas incluidas, pendientes de ejecución

Se conservan las **17 pruebas originales de A**. B1 añade **18 casos de reglas** (14 pruebas simples y cuatro casos de formas) y **dos pruebas de integración** que entran/salen de Play desde EditMode: total **37 casos preparados**, sin resultado de ejecución.

Cubren costes y recargas del catálogo, enums, suplemento y sellos, cambio atómico de ley/trazado, efecto ausente, efectos duplicados, Aguja original, deduplicación por ejecución, prioridad de ralentización, consumo de Resina, válvula y sus temporizadores, referencias y geometría. Las pruebas de integración recorren inicio/reinicio y previsualización, Resina/Puente y descarga terminal, Abanico con identidad compartida, Lanza frente a cinco objetivos y un muro, y Aguja activando ambos canales sin reentrada desde proyectiles de habilidad.

En Unity:

1. Espera a que termine de importar. Revisa la consola y resuelve cualquier error de compilación antes de continuar.
2. Ejecuta `NO SPARK IS YOURS > Etapa B1 > Validar A y B1 (solo lectura)`.
3. Guarda tu trabajo de edición. Abre **Window > General > Test Runner > EditMode** y ejecuta `NoSpark.StageA.Tests` y `NoSpark.StageB.Tests`. Las dos pruebas de integración abren las escenas y entran/salen de Play; ejecútalas fuera de una sesión jugable en curso.
4. Conserva el resultado real del Test Runner. Un archivo de pruebas incluido no es una prueba superada.

## Recorrido manual de aceptación

| Paso | Acción | Resultado esperado |
|---|---|---|
| 1. Regresión A | Abre A, Play; mueve, apunta, dispara y esquiva; completa las tres salas con revisión | Mismos canales iniciales, controles, salas y flujo. Una revisión; recuperar el efecto al final; R reinicia A |
| 2. Inicio B1 | Abre B1 y recorre los botones de piezas | Manual/Paso/Aguja; Dardo/Halo/Abanico/Lanza; Chispa/Escarcha/Resina más Neutro |
| 3. Cancelación | Cambia varias piezas, ley y trazado; Cancelar o Esc; vuelve al panel | Se conserva la selección confirmada; ningún sello ni gasto real por previsualizar |
| 4. Costes | Prueba los tres activadores con distintas formas; dispara con poca carga | Coste = base + suplemento; recarga = mayor; sin carga no hay disparo ni recarga nueva |
| 5. Abanico/Lanza | Abanico cercano a un enemigo/pareja; Lanza hacia enemigos y cobertura | Tres dardos a 30° totales; una carga por pareja/ejecución; Lanza respeta muro. Su límite de cuatro se cubre con fixture automatizada de cinco |
| 6. Conservar | A Dardo/Chispa; B Halo/Resina; conserva; agrupa enemigos y combina B seguido de A | Resina prepara Puente. Vínculo visible 1,5 s; ambos -30%; sin daño extra ni marca nueva de ese detonante |
| 7. Escarcha | Alterna un canal a Escarcha y prueba junto a Resina | No se suman 15% y 25%. Puente domina al 30%; después vuelve la mayor penalización restante |
| 8. Marca sin vecino | Marca al último enemigo; acierta sin otro vivo cercano | La marca permanece hasta caducar. Con vecino, descarga 8 una vez y no salta de nuevo |
| 9. Ceder Chispa | Repite con Cruce y Borde, manteniendo canales | Solo efecto sellado, coste -6. Tres impactos originales cargan cada pareja; aviso 0,8 s; arco 18 también al jugador; recuperación 2,5 s |
| 10. Ceder Resina | Repite con Cruce y Borde | Solo efecto sellado, coste -3. Impacta válvula: radio 45 px, 4 s activo y 4 s recuperando; jugador -25% normal, enemigos reciben Resina |
| 11. Terminalidad | Usa arcos, descargas y Puente cerca de otro soporte | Ninguno carga otra instalación ni dispara Aguja. Una descarga no consume la marca del receptor secundario |
| 12. Pausa y reinicio | Tab/Esc durante aviso, charco o Puente; reanuda; R en combate y tras ganar/perder | Temporizadores congelados durante pausa. Sin dobles HUD, referencias perdidas ni peligros del ensayo anterior. B1 conserva canales confirmados para comparar |
| 13. Seguridad | Recorre entrada, relé y salida en ambas leyes/trazados | Interacciones accesibles; vista previa y geometría efectiva coinciden; máximo dos zonas ambientales |

Comparación recomendada: conserva A Manual/Dardo/Chispa y B Paso/Halo/Resina durante cinco ensayos: conservar, Chispa Cruce, Chispa Borde, Resina Cruce, Resina Borde. Usa R tras cada resultado y modifica solo la decisión ambiental. Las métricas no prueban balance; dependen del recorrido del jugador.

## Problemas conocidos y aspectos pendientes

- No hay errores detectados por las comprobaciones estáticas realizadas; **el estado de compilación y ejecución B1 sigue sin verificar**. No se declara ausencia de errores de Unity.
- Discrepancia preexistente: el manifiesto declara URP 17.6.0 y el lock conserva 17.5.0. Se respetaron ambos archivos; no se intentó resolverla ni actualizar paquetes.
- El grosor de Lanza, la condición de contacto de Aguja, la recuperación de válvulas y el caso de Puente sin compañero están documentados en `REGLAS_Y_ARQUITECTURA_B1.md` para validación de diseño.
- El presupuesto de dos peligros se garantiza por esta sala de dos aparatos; un planificador de capacidad para futuras salas no está implementado.
- Arte, audio, animaciones y balance siguen siendo provisionales. Deben verificarse legibilidad, ajuste del HUD a la ventana y rendimiento en el editor real.
- B1 tiene una sala repetible, sin taller ni revisión dentro de ese recorrido. La revisión atómica generalizada está disponible en el sistema compartido y cubierta por pruebas preparadas; A mantiene su revisión original.
- La propuesta de esquema de guardado no incluye escritura, restauración ni migraciones ejecutables.
