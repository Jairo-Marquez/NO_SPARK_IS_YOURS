# QA y evidencia

Una afirmación necesita candidata o build, método, condición inicial y resultado observable. «Pasó» sirve de poco sin saber si se ejercitó la ruta que el usuario describe. Si solo recibiste la conclusión de Codex, atribúyesela. Un enlace a un XML local permite localizarlo, pero no equivale a haberlo leído en ChatGPT.

| Tipo | Qué puede acreditar | Qué debe quedar en el informe |
|---|---|---|
| Ejecución nueva | Un contrato o recorrido en la versión ejercitada | Fecha, revisión, filtro o entradas, caso, resultado, contadores y XML, log, captura o recibo identificable. Incluye errores, avisos pertinentes e interrupciones. |
| Evidencia anterior reutilizada | La propiedad cubierta en su ejecución original que sigue siendo aplicable | Fuente y revisión anteriores, diferencias relevantes y motivo para transferir esa cobertura. |
| Interacción automatizada | El comportamiento ejercitado por un conductor, bot o entradas ordinarias automatizadas | Quién controló, si era Player de entrega o instrumentado, ayudas usadas, estado inicial y tramo recorrido. |
| Observación humana | Qué percibió la persona que jugó, con qué contexto y en qué momento | Sus palabras, candidata si se conoce, situación y condiciones de uso. Anota una aprobación solo si Dirección la expresa y con su alcance. |
| Inferencia | Una explicación compatible con lo anterior | Hechos que la sostienen, alternativa plausible y comprobación que permitiría distinguirlas. |

Reutiliza una prueba previa cuando el contrato, las dependencias, los recursos relevantes y las condiciones de aceptación sigan cubiertos. Si cambia la señal de un mapa, comprueba su lectura en los estados afectados. El combate puede conservar la evidencia previa si se acredita su aplicabilidad. La identidad de un ensamblado por sí sola deja abiertas las cuestiones de recursos, configuración o experiencia que dependan de otros factores. Consulta `Documentation/Development/VALIDACION_Y_EVIDENCIAS.md` para la selección real y para el historial visible de `RuntimeTests.NewCompositionGate`.

**Ejemplo documentado.** En Fundición C08 · Mapa de zonas, el informe del 23/11/2026 registra en el Player la lectura del mapa al abrirlo y el cambio de estado de una válvula. Atribuye el combate y las ramas a evidencia de entregas previas. El informe de la Compuerta distingue el recorrido automatizado de la valoración humana pendiente del ritmo. Los dos se localizan por su título en la cabecera de `Documentation/Development/ESTADO_ACTUAL.md`. Reutiliza el criterio de atribución y vuelve a identificar la candidata de cada nuevo encargo.

Si una evidencia falta, especifica qué conclusión queda abierta. Una opción reversible puede tener poco riesgo y seguir teniendo poca evidencia a favor. En el cierre declara por separado riesgo, confianza y límites.
