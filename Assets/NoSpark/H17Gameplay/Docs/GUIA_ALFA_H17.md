# H17 — Operación alfa · guía de integración y validación

Implementación candidata sobre la base adjunta declarada `a1cf323`. No es una alfa Windows verificada: **UNITY NOT_RUN / PLAYMODE NOT_RUN / BUILD NOT_RUN / SMOKE EXE NOT_RUN**. No hay ejecutable dentro de esta entrega ni se ha medido el tiempo de una partida. La base no trae `.git`; se verificaron sus 2.112 archivos contra el manifiesto original antes de modificarla.

## Integración

1. Trabajar en copia limpia de la base H17 con Unity cerrado. Comparar el manifiesto incluido con el de la base y revisar las cuatro modificaciones del reporte. Respaldar esos cuatro archivos originales fuera del proyecto. Si alguno tiene cambios locales, detener la copia y revisar el diff.
2. Extraer el incremental en la raíz que contiene Assets/Packages/ProjectSettings. No extraer en Assets. Todos los `.meta` nuevos están incluidos; no regenerar los anteriores. No instalar sobre una versión distinta de la base declarada.
3. Abrir con Unity **6000.5.5f1** sin cambiar paquetes. Esperar importación y resolver cualquier error de compilación antes de jugar. El arte H17 es opcional y se integra por separado.
4. Usar **No Spark > Preparar alfa H17** y luego Play. El menú H14 sigue funcionando y permite entrar directamente a la campaña para regresión. El producto distribuido comienza en H17, índice 0; la campaña H13 está en el índice 1. SampleScene queda fuera del build. `m_configObjects` del Input System/UI conserva sus bytes.

## Controles y primeros minutos

- Portada: Entrar conserva perfil e intento; Primera partida solo aparece al no existir guardado. No existe reinicio destructivo del perfil. Opciones guarda texto/destellos/daño/ritmo en el mismo almacén del juego. Salir pide confirmación.
- Teclado del menú: flechas arriba/abajo o Tab seleccionan, Enter activa. Esc vuelve desde las opciones de portada; en campaña cierra el menú de producto. Ratón también disponible.
- Campaña: WASD mueve, E usa estaciones, Esc conserva la pausa existente. **F10** abre/cierra el menú de producto desde el juego. El texto del refugio indica Mapa, Expediciones y Diario y muestra los controles. Los objetivos y estados siguen siendo los de CampaignGuide/WorldFacts.
- En Expediciones elegir Fundición, Embalse o Archivo según disponibilidad real. Reanudar y la confirmación de reemplazo usan H14. Para avanzar no es obligatorio completar Embalse antes de Archivo.
- F10 permite guardar y volver al refugio desde un punto seguro; si falla, conserva la sesión y muestra el diagnóstico. Durante combate, la salida informa que se perderá el avance posterior al checkpoint y pide confirmación expresa. Cancelar vuelve al menú y permite cerrar con F10/Esc.
- Las opciones desde campaña solo se guardan en el refugio. En una operación pueden consultarse, pero se indica volver al refugio para aplicarlas. No alteran una build suspendida ni su economía.
- Tras las tres restauraciones confirmadas aparece una opción «Contenido disponible recorrido» en F10 y una explicación en Diario. La pantalla es informativa, se abre voluntariamente, no crea un final ni un flag. Permite refugio/diario/repetición/salida. Se mantiene disponible al cargar un perfil con las tres restauraciones.

## Arquitectura y seguridad

`AlphaApplication` vive en cada escena, sin DontDestroyOnLoad. La portada no crea un Director: lee el mismo OperationSaveStore mediante AlphaTitleSave. La campaña crea su Director habitual; el controlador espera su inicialización antes de enlazarse. No agrega otro Director ni duplica el refugio.

Al abrir F10, se conserva la pausa anterior y se desactiva temporalmente solo el Update/FixedUpdate de StageASession para que Esc/Tab/acciones no atraviesen el menú. Se bloquea la entrada del refugio mediante un callback transitorio. Al cerrar, se restaura el estado de pausa y se libera la entrada en el siguiente frame para evitar que la misma tecla abra otra pausa. No se usa Time.timeScale. Los demás sistemas deben comprobarse en Play para descartar acciones indirectas durante el menú.

El guardado de preferencias en campaña usa una API acotada nueva del Director con validación y rollback; en portada usa el mismo store/envelope y sus reglas de respaldo. No hay un guardado paralelo, migración, nueva marca de tutorial o reinicio de perfil. El diagnóstico de escritura/carga sigue visible. Un error irrecuperable en portada deshabilita entrar/crear/aplicar preferencias y permite volver a comprobar el archivo y salir.

Los hooks de cabecera del refugio son transitorios y se limpian al destruir el controlador. Las imágenes de misión, diario y regreso son decorativas; no conceden restauraciones ni cambian textos/estados. Los 17 IDs se almacenan en caché, incluida la ausencia; un recurso inválido devuelve fallback sin imagen. Los acentos de servicios se dibujan estáticos solo tras la restauración real. Reiniciar Play tras incorporar PNG durante una sesión.

## Build Windows reproducible

En la laptop con Windows Build Support de Unity 6000.5.5f1:

1. Ejecutar EditMode completa y el smoke de inicio/campaña antes del build.
2. **No Spark > Compilar alfa Windows H17**. Destino predeterminado: `../Builds/H17Windows/NO_SPARK_IS_YOURS.exe`, fuera de Assets. Se valida el orden de escenas y se rechaza un destino dentro de Assets.
3. Alternativa PowerShell (ajustar instalación y crear antes la carpeta de logs):

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.5.5f1\Editor\Unity.exe" -batchmode -quit -projectPath "D:\Unity\NO SPARK IS YOURS" -executeMethod NoSpark.H17Gameplay.Editor.AlphaBuild.BuildWindows -h17Output "D:\Unity\NO_SPARK_HERRAMIENTAS\Builds\H17\NO_SPARK_IS_YOURS.exe" -logFile "D:\Unity\NO_SPARK_HERRAMIENTAS\QA_H17_build.log"
```

4. El método usa Development Build Windows x86-64 y falla si no hay módulo o BuildResult no es Succeeded. No cambia PlayerSettings, versión, paquetes ni backend global.
5. Distribuir la **carpeta completa** del build: exe, `_Data`, UnityPlayer y demás dependencias que Unity produzca; nunca solamente el exe. No poner estos binarios dentro del ZIP incremental.
6. En Windows limpio y sin Editor, doble clic al exe. Verificar portada, ratón/teclado/opciones, primera entrada y guardado. Completar los casos A01–A14 del reporte, cerrar el proceso y volver a abrirlo. Anotar Player.log, duración y errores. Un build exitoso no sustituye este smoke.

## Test Runner y regresión

Window > General > Test Runner > EditMode: ejecutar `NoSpark.H17Gameplay.Tests` y después **toda** la suite. Las pruebas H17 incluyen carga de ambas escenas entrando en Play. El antecedente de 481/481 para H16 es declarado por el usuario y no se volvió a ejecutar aquí.

Ejemplo PowerShell para la suite completa (sin `-quit`, para que el runner termine):

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.5.5f1\Editor\Unity.exe" -batchmode -projectPath "D:\Unity\NO SPARK IS YOURS" -runTests -testPlatform EditMode -testResults "D:\Unity\NO_SPARK_HERRAMIENTAS\QA_H17_tests.xml" -logFile "D:\Unity\NO_SPARK_HERRAMIENTAS\QA_H17_tests.log"
```

Las pruebas de TitleSave usan directorios temporales; no corromper partidas reales. Para QA manual usar una cuenta de Windows de prueba o respaldar todo el directorio NoSpark de Application.persistentDataPath. En portada no hay borrado/reinicio. `.bak` válido recupera el perfil existente; versiones futuras o ambas copias corruptas bloquean la sustitución.

## Recorrido de aceptación obligatorio

- Perfil limpio: portada con controles → refugio → mapa/Expediciones → Fundición → guardar/retornar → Diario. Embalse/Archivo bloqueados hasta confirmar Fundición. Cerrar entre portada/refugio/preparación y comprobar recuperación.
- En cada destino: checkpoint → F10 → cerrar/reabrir exe → entrar → reanudar mismo intento, equipo, remaches, ruta/semilla y fragmentos. Preparar otra operación y cancelar reemplazo; comprobar mismo checkpoint. Confirmarlo solo en copia de prueba.
- Completar realmente Fundición, Embalse y Archivo, verificar su servicio visual y lectura por separado. Repetir una operación restaurada no debe otorgar una restauración adicional. Derrota y retirada nunca restauran un servicio.
- F10 en combate: comprobar que se detiene la simulación y que Esc/F10 no filtra disparos/interacciones. Salida desde último checkpoint exige confirmación; cancelar conserva sesión. F10 en el refugio no mueve al jugador al pulsar flechas.
- Probar 640×360, 1280×720 y 1920×1080 con texto 100/125/150 %, scroll hasta botones y navegación de teclado. Comparar sin PNG y con el paquete LAPTOP. Comprobar que cada imagen es decorativa y no oculta los estados.
- Las tres restauradas en distinto orden y al cargar un perfil antiguo: pantalla de límite voluntaria, escapar, diario/repetir. Vivero sigue pendiente y Corazón bloqueado.

## Limitaciones

No se ejecutó Unity, Test Runner, PlayMode ni build/smoke Windows; no se afirma que compile ni que la alfa esté lograda. El GDD completo no se adjuntó: no se añadió canon. Los flujos de combate/economía heredados se conservaron; las pruebas de recorrido H09–H16 necesitan regresión real. La recuperación automática usa el store existente; no hay un editor de guardados ni restauración destructiva desde portada. El menú de producto usa F10 además de la pausa Esc existente. Audio heredado: tonos sintetizados; no se añadió música ni archivos de audio.
