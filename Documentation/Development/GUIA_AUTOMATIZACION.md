# Automatización local FORJA

Elegir tarea y autorización desde [estado](ESTADO_ACTUAL.md). No Git ni consultas indirectas a VCS cuando se prohíben. Python estándar; no instalaciones. Herramientas mantienen errores, límites, hashes y evidencia completa.

| Herramienta | Función y límite |
|---|---|
| [audit-assets.py](../../Tools/audit/audit-assets.py) | GUID/.meta, cinco asmdefs, límites, recursos, escenas/grafo. Estático; no prueba compilación ni autoriza borrar recursos. |
| [forja.py](../../Tools/ci/forja.py) | Preflight, selección, consultas limitadas, resumen fase 1, manifiestos y verificación de build existente. No build ni suites arbitrarias. |
| [forja_common.py](../../Tools/audit/forja_common.py) | Proyecto exclusivo, salidas nuevas F04, exclusión de cachés/reparse y perfiles de entradas genéricas. |
| [Resumidor fase 1](D:/Unity/Codex-Optimizacion/fase1-20261111/README.md) | Conservado y reutilizado sin reescribir fases 1/2. |

Salidas únicamente nuevas bajo `D:/Unity/OperacionForja/F04/`; al sellar la entrega, no ejecutar estos ejemplos sobre ella sin un nuevo destino de trabajo autorizado y ajuste acotado de rutas. Las recetas no conceden autorización. No ampliar ReviewRoot ni tratar sus perfiles como entradas genéricas del resumidor.

```powershell
python -B Tools/audit/audit-assets.py --project 'D:/Unity/NO SPARK IS YOURS' --output 'D:/Unity/OperacionForja/F04/runs/consulta-assets-NUEVA.json'
python -B Tools/ci/forja.py preflight --output 'D:/Unity/OperacionForja/F04/runs/preflight-NUEVO.json'
python -B Tools/ci/forja.py select-tests --scope persistence --output 'D:/Unity/OperacionForja/F04/runs/seleccion-NUEVA.json'
python -B Tools/ci/forja.py unity-query --query status --output 'D:/Unity/OperacionForja/F04/runs/estado-NUEVO'
python -B Tools/ci/forja.py build-plan --output 'D:/Unity/OperacionForja/F04/runs/build-NUEVO.json'
python -B Tools/ci/forja.py summarize --kind nunit --input 'D:/Unity/OperacionForja/F04/synthetic/validators-f04/evidence/nunit_complete.xml' --output 'D:/Unity/OperacionForja/F04/runs/resumen-NUEVO'
# Solo para detalle completo en stdout; el archivo completo siempre se conserva:
python -B Tools/ci/forja.py --detail summarize --kind nunit --input 'D:/Unity/OperacionForja/F04/synthetic/validators-f04/evidence/nunit_complete.xml' --output 'D:/Unity/OperacionForja/F04/runs/resumen-detalle-NUEVO'
```

`--output` del auditor y selección imprime resumen breve con ruta/hash. `summarize` y `unity-query` conservan `result.json` y streams; stdout breve por defecto, `--detail` antes del subcomando amplía. NUnit exige coherencia de fechas, casos y contadores. Silencio no aprueba compilación/build. Códigos FORJA: PASS 0, FAIL 1, BLOCKED 2, NO_VERDICT 3; fase 1 tiene tabla distinta, registrada por separado.

`--reference-evidence` del auditor acepta un snapshot explícito AssetDatabase/GetDependencies con hashes vigentes del conjunto requerido, proyecto y GUID exactos. [Snapshot F04](D:/Unity/OperacionForja/F04/evidencias/reference-snapshot.json). Agrega clasificación contrastada; **conserva pendientes estáticos y NO_VERDICT**, sin aprobar GUID desconocidos automáticamente. Una entrada alterada/stale se rechaza. No se usa como sandbox ni firma de procedencia.

`build-plan` contrasta 207 artefactos y fuentes identificadas; diferencias solo en Tests no invalidan el Player, otras diferencias dejan NO_VERDICT. No implica compilación nueva ni reproducibilidad binaria. `run-pure-test` de F03 ya no ejecuta WorldTests con su harness de almacenamiento: se bloquea antes de Unity. Para pruebas autorizadas, usar filtros inspeccionados y schema vivo con [test-gate](../../.agents/skills/no-spark-unity-test-gate/SKILL.md).

[Resultados F04](D:/Unity/OperacionForja/F04/RESULTADOS_VALIDADORES.json): 34 casos reutilizados + 8 nuevos, separados de los 40 NUnit. [Medición](D:/Unity/OperacionForja/F04/MEDICION_EFICIENCIA_FINAL.json): caracteres/bytes emitidos y tiempos sobre entradas equivalentes, sin tokens efectivos, facturación ni ahorro económico declarado. El script histórico run-unity-tests.ps1 no es un atajo autorizado para lanzar suites amplias/batchmode con Editor abierto.
