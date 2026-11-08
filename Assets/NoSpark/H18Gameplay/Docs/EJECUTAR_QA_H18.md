# Ejecutar H18 en una copia limpia con Unity 6000.5.5f1

Se han escrito 146 casos (136 EditMode + diez UnityTests que entran/salen de PlayMode). Aquí ninguno se ha ejecutado. El preflight estático sí se ejecuta y registra SHA/GUID/configuración; no demuestra compilación, Physics2D ni jugabilidad.

El script requiere Python 3, el Editor exacto instalado y una carpeta de trabajo nueva fuera del proyecto original. Verifica los hashes completos del ZIP y la base, rechaza modificaciones heredadas fuera de la lista de 16, crea una copia, revisa .meta/GUID y lanza todas las pruebas EditMode sin filtro. Las UnityTests de ese lote entran en PlayMode. No ejecuta Git, no instala paquetes ni cambia la versión.

```powershell
python run_h18_qa.py --base "E:/Unity/BASE_H17" --cellular "E:/Entregas/NO_SPARK_H18_ENTREGA_FINAL_CELULAR.zip" --unity "C:/Program Files/Unity/Hub/Editor/6000.5.5f1/Editor/Unity.exe" --work "E:/Unity/H18_QA_NUEVA" --build-windows
```

Añadir `--laptop "E:/Entregas/NO_SPARK_H18_25X_RESULTADO_LAPTOP(1).zip"` cuando esté disponible. Es opcional: sin ese ZIP se comprueban los fallbacks. Solo se incorporan sus carpetas propias H18Presentation/H18Audio, sin pisar CELULAR. La incorporación rechaza colisiones y cualquier intento de sobreescribir archivos heredados desde LAPTOP.

`--preflight-only` comprueba exclusivamente la copia y siempre devuelve código 3/NOT_RUN para Unity. Sin Editor, la ejecución completa también devuelve bloqueo real; no crea resultados XML falsos. Una carpeta --work existente se rechaza y no se borra. No reaplicar el parche histórico de postura.

Archivos de evidencia: H18_QA_RESULT.json, editmode-results.xml, unity-tests.log, command.json. Con build: windows-build.log, build-command.json, WindowsBuild/H18_BUILD_RESULT.json y el .exe si realmente se genera. El builder usa las escenas habilitadas existentes y garantiza portada H17 + campaña H13; no escribe EditorBuildSettings ni PlayerSettings. Verifica versión y módulo Windows, exige salida fuera del proyecto y no sobrescribe carpetas existentes.

Un timeout, XML ausente, fallo de proceso, menos casos H18 que los declarados en audit.json, omisiones o cambios de configuración impiden aprobar. El resultado registra el número observado, nunca presupone las 499 históricas. El build solo se marca PASS si Unity devuelve éxito, recibo y ejecutable. No se reintentan procesos automáticamente.

Después falta smoke real del .exe, legibilidad/control a 100–150 %, audio, combate manual y balance de las tres parejas de Quietud. El recorrido acelerado de pruebas no demuestra dificultad. El JSON mantiene h18_closed=false: la aprobación del hito requiere esos resultados reales y aceptación de dirección; no basta recibir el ZIP.

Los diseños finales ya fueron resueltos bajo la delegación del usuario; ver DECISIONES_H18_FINAL.md. No se solicitan de nuevo esos permisos. Referencia primaria de las opciones: https://docs.unity.cn/Packages/com.unity.test-framework@1.4/manual/reference-command-line.html. -runTests se usa sin -quit; -executeMethod del build sí termina después del trabajo síncrono.
