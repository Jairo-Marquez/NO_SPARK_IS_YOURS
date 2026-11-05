# Verificación CELULAR H09

## Qué se ha podido comprobar

Los resultados reales del validador Python están en `Resultados_estaticos.json`, dentro del archivo exterior. Comprueba el catálogo, las tres identidades de mecanismos, recursos PNG, metadatos completos, GUID, límites del escenario, rutas y acercamientos visibles mediante un modelo geométrico conservador.

La geometría usa **radio 10/32 = 0,3125**, tomado de PlayerActor/StageRules de la base. La inundación a paso 0,125 encuentra 6506 nodos transitables. Los 18 hotspots y los tres mecanismos tienen punto despejado y aproximación visible a menos de 1,1 unidades. No hay huellas dependientes de restauración. Las medidas y el barrido analítico no sustituyen Physics2D.

La auditoría de ensamblados y sintaxis C# se entrega por separado en el reporte estático exterior. Revisa nombres, dependencias del proyecto, referencias serializadas y parseo sintáctico. **No es compilación C# ni ejecución de NUnit.**

No se encontró Unity, dotnet, mcs o csc en PATH. Las pruebas de Unity siguientes se aportan para ejecutar en el equipo de integración; no se declaran aprobadas.

## 18 casos nuevos declarados en EditMode

Suite: `NoSpark.H09Content.Tests.H09FoundryTests`.

| Cobertura | Casos declarados |
|---|---:|
| ABI pública, ensamblado y referencias de definición/material/shader | 1 |
| Diez observaciones iniciales y tres mecanismos fijos | 1 |
| Cinco condiciones World permitidas | 5 |
| Rechazo de versión futura, duplicados y tipos ajenos | 1 |
| Rechazo de sólidos condicionales y posiciones inválidas | 1 |
| Resolución de todos los sprites e importadores | 1 |
| Construcción sin servicios globales y anclajes exactos, ambos estados | 2 |
| Doble construcción sin mutar datos ni mezclar raíces | 1 |
| Variante visual con huellas físicas idénticas | 1 |
| Barridos del movimiento real por ruta y archivo, ambos estados | 2 |
| Acercamiento visible a todos los puntos y salida, ambos estados | 2 |
| **Total** | **18** |

Los tests geométricos crean el escenario desplazado respecto al origen para aislarlo de escenas abiertas; usan `SolidWall`, `StagePhysics.Move` y `StagePhysics.Visible` existentes. El test de recursos comprueba Sprite, PPU, filtro y mipmaps; el de material consulta errores del shader cuando Unity lo importe. No se modifican tests antiguos.

## Ejecución en Unity

1. Instala el módulo en una copia de la base 9677cbd. Espera importación y comprueba la consola, incluidos errores del shader.
2. Abre Test Runner → EditMode. Ejecuta `NoSpark.H09Content.Tests` y después toda la regresión existente. Exporta XML y conserva Editor.log.
3. Abre las dos vistas desde el menú No Spark/Hito 09 y compara geometría, recursos y materiales. Estas escenas de vista previa no incluyen un jugador y no equivalen al recorrido integrado.
4. Con el incremental LAPTOP, prueba los siguientes puntos con controles reales.

## Checklist jugable conjunto pendiente

- [ ] Build devuelve una raíz bajo parent sin jugador/cámara/operación/HUD/guardado adicionales.
- [ ] Entra por (-9,-3) y alcanza (9,-3) con el jugador existente; prueba esquiva, esquinas y ambos rodeos.
- [ ] Recorre el archivo lateral y encuentra el molde remendado; el desvío no es obligatorio ni concede economía.
- [ ] Distingue válvula, relé y compuerta por su silueta sin depender de un párrafo de explicación.
- [ ] LAPTOP muestra E por proximidad y títulos del JSON; no permite interactuar atravesando sólidos.
- [ ] Los anclajes y los puntos JSON coinciden; la prioridad entre lectura y mecanismo cercano es comprensible.
- [ ] Verifica las cinco condiciones World con perfiles adecuados; no aparecen observaciones de servicio restaurado antes del hito real.
- [ ] Completa la operación y pasa foundryRestored=true únicamente después de su confirmación persistida.
- [ ] Compara horno, cerámica, testigos y conductos antes/después. El paso sigue libre y no cambia ninguna colisión.
- [ ] Cierra/reanuda con LAPTOP: conserva lecturas y no duplica recompensas. CELULAR no escribe estados.
- [ ] Prueba la altura visual junto al jugador, cámara, indicadores y escalas de texto reales. Los sprites no ocultan la salida.
- [ ] Conserva A, B1, Vivero y escenas anteriores como regresión. Revisa consola limpia tras retirar y reconstruir el contenido.
- [ ] Si se crea ejecutable, prueba Resources, shader y tipo del builder con el backend y stripping de la entrega real.

Fecha/equipo/Unity: _______________________ XML: _______________________
Casos aprobados/fallidos/ignorados: ________ Recorrido manual: ___________

Hasta completar estos pasos, el estado es **contenido preparado para integración, Unity y gameplay pendientes**.
