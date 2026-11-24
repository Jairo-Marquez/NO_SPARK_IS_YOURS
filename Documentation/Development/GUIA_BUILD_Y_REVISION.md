# Build y revisión Windows identificadas

## OPERACIÓN DESPERTAR — cierre D05

Actualización final: 13/11/2026 America/La_Paz (evidencias UTC del 14/11). D00–D05 cerradas técnicamente; candidata preparada para revisión humana de dirección. No se inicia otra operación.

- Build vigente DESPERTAR: `D:/Unity/OperacionDespertar/D05/Builds/WindowsReview/NoSparkDespertar.exe`. Lanzar mediante `python 'D:/Unity/OperacionDespertar/IniciarDespertar.py' --mode Nueva --id despertar-review-direccion01 --execute` con ID nuevo.
- 98 casos dirigidos únicos aprobados, incluido NewCompositionGate. Consolidación de ejecuciones guardadas, no una suite general nueva ni validación humana. [Resultados](D:/Unity/OperacionDespertar/RESULTADOS_PRUEBAS.json).
- Build definitiva: recorrido completo, restauraciones, cinco espacios, cierre en Patio, guardado/checksum, Continuar, salidas 0 y locks liberados con entrada automatizada normal. Primera build y fallos del conductor conservados por separado. [Resultado final](D:/Unity/OperacionDespertar/D05/RESULTADOS_REVISION_WINDOWS.json).
- Rebuild incremental: 0 errores / 0 avisos nuevos; los 485 avisos originales siguen documentados. F03.1 (207 artefactos) e ID01 (119 archivos manifestados) preservados. Configuraciones temporales restauradas.
- Un solo núcleo/CombatWorld; mapa y señales son proyecciones. ReviewRoot y schema 2 preservados; campañas nuevas aisladas por edición, sin acceso a partidas humanas anteriores. Ambas agujas y pulso Original conservan parámetros; regla A del préstamo sin cambio global.
- H1–H5 pendientes de evidencia humana. Arte/mezcla provisionales; sin certificación de 60 FPS/GPU ni mando físico. Próximo paso: revisión humana integral, sin otra iteración automática.

[Informe final](D:/Unity/OperacionDespertar/INFORME_FINAL_OPERACION_DESPERTAR.md) · [Visor](D:/Unity/OperacionDespertar/REVISION_DESPERTAR.html) · [Guía](D:/Unity/OperacionDespertar/GUIA_REVISION_HUMANA.md).

## Antecedente conservado

Build vigente de revisión: `D:/Unity/OperacionForja/F03.1/Builds/WindowsReview/NoSparkReview.exe`, Unity6000.5.5f1, Windows x64 Mono, dos escenas. [Manifiesto207](D:/Unity/OperacionForja/F03.1/MANIFIESTO_BUILD.json), [fuentes382](D:/Unity/OperacionForja/F03.1/MANIFIESTO_FUENTES_BUILD.json), [ajustes exclusivos de copia](D:/Unity/OperacionForja/F03.1/AJUSTES_COPIA_BUILD.json). No fue recompilada en F04: no cambiaron entradas de Player; Tests/Editor no entra en standalone.

## Ejecutar una revisión nueva

Comprobar primero [integridad F04](D:/Unity/OperacionForja/F04/INTEGRIDAD_FINAL.json) y manifiesto. Python estándar; no usar borradores PowerShell ni cambiar ExecutionPolicy. Elegir ID nuevo ASCII alfanumérico/guiones, 1–80 caracteres. Nueva sin --execute solo muestra plan; Continuar exige ID e identidad válida y reapertura explícita.

```powershell
python -B 'D:/Unity/OperacionForja/F03.1/IniciarRevision.py' --mode Nueva --id 'direccion-revision-NUEVA'
python -B 'D:/Unity/OperacionForja/F03.1/IniciarRevision.py' --mode Nueva --id 'direccion-revision-NUEVA' --execute
# Cerrar normalmente antes de reabrir esa campaña propia:
python -B 'D:/Unity/OperacionForja/F03.1/IniciarRevision.py' --mode Continuar --id 'direccion-revision-NUEVA' --execute
```

El lanzador verifica todos los artefactos, ruta sin reparse y Company/Product aislados. ReviewRoot conserva `D:/Unity/OperacionForja/F03.1/ReviewRuns/ID` como padre autorizado; F04 no lo amplía. No reutilizar f04-review, smoke, test ni perfiles humanos anteriores. `EngineRuns` identifica logs/crash/TMP por invocación; el motor tiene identidad LocalLow propia, no una garantía de sandbox total del sistema.

Controles existentes: Enter menú/confirmar; WASD/flechas mover, ratón apuntar/clic aguja, K banco, V herramienta, 1–3 pulso en preparación, E interactuar/prestar, F ordenar, Q pulso, R recuperar, Espacio esquiva, M mapa, Esc pausa, Backspace reintentar. Cerrar con Salir o cierre normal de ventana. [Guía humana](D:/Unity/OperacionForja/F04/GUIA_REVISION_HUMANA.md).

## Reconstrucción del procedimiento, no ejecución automática

1. Con autorización de nueva generación, identificar entradas por manifiesto y crear un workspace externo NUEVO sin Library. Nunca reemplazar el proyecto oficial ni sobrescribir expedientes sellados. Las fuentes F03.1 y sus hashes están preservadas en BuildWorkspace; no abrir respaldos R00–R04/H29.1.
2. Verificar Unity6000.5.5f1, Packages/manifest y lock, escenas R04_Menu y R01_NuevoNucleo y módulo win64 Mono. Copiar únicamente entradas identificadas a ese workspace; registrar hashes antes de ajustes.
3. En la copia exclusivamente: adaptar rutas de [helper original](D:/Unity/OperacionForja/F03.1/BuildWorkspace/Assets/NoSpark/Renacimiento/Editor/ForjaWindowsBuild.cs), salida nueva, Company/Product exclusivos nuevos, Standalone Mono y DetailedBuildReport. Registrar diff de ajustes. No cambiar escenas, paquetes, calidad ni URP; los valores oficiales permanecen intactos.
4. Confirmar Editor oficial limpio y cerrado antes de batchmode; no descartar trabajo. Comando histórico reproducible como estructura: `E:/Unity/Editor/Unity.exe -batchmode -quit -projectPath WORKSPACE_NUEVO -executeMethod ForjaWindowsBuild.Run -logFile LOG_NUEVO -crash-report-folder CRASH_NUEVO`. Fijar TMP/TEMP del hijo fuera del proyecto. El helper debe usar las nuevas rutas/identidad; **no relanzar preparadores sellados hardcodeados a F03.1**.
5. Conservar BuildReport original, log, proceso/exitcode y resultado estructurado; identificar plataforma/backend/escenas/avisos y generar manifiesto SHA-256 de todos los artefactos. No prometer igualdad binaria. Los 485 avisos de la build vigente están [clasificados](D:/Unity/OperacionForja/F04/CLASIFICACION_AVISOS_BUILD.md).
6. Ejecutar solo mediante lanzador inspeccionado con raíz nueva compatible ReviewRoot; comprobar menú, recorrido pertinente, cierre, Continuar y locks. Restaurar Editor si la orden lo pide. Separar ejecución, revisión humana y límites de rendimiento.

La evidencia F03.1 incluye BuildReport Succeeded,0errores485avisos,1262,14s de build y1577,74s del proceso exitoso con importación fría. No repetir esos26min si el objetivo ya está cubierto. [Reproducibilidad y recuperación](D:/Unity/OperacionForja/F04/INFORME_REPRODUCIBILIDAD_Y_RECUPERACION.md).
