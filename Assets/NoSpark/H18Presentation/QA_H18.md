# H18 · QA audiovisual local

BASE: 2319 archivos comprobados con verificador suministrado, 0 faltantes/diferentes, 1237 GUID originales sin duplicados. Commit declarado 0ab8b92e37c0ce8b236222fc52016f970f8a014b; no .git en snapshot, no verificación independiente de HEAD.

TESTED local: PNG decodificados, SVG XML sin vínculos externos ni fuentes, 48 IDs exactos + complementarios, dimensiones y rutas, bordes opuestos de dos suelos tileables idénticos, cuatro siluetas alpha distintas a 32px, cuatro parejas de estados distintas en gris, 24 WAV PCM16 mono 44100, duraciones, DC, pico y ausencia de silencio/duplicación con H17. Comprobación final de metadatos, GUID y hash en reporte/validador. Las láminas de Vivero, jardín, Corazón y epílogo se inspeccionaron como referencia estática. No se midió reconocimiento humano.

Unity importación, compilación C#, tests EditMode y PlayMode, carga Resources, enlace del bus y .exe Windows: NOT_RUN. Escucha crítica de clips y empalmes: NOT_RUN. 499/499 es antecedente del usuario, no resultado actual. Consumidor C# implementado sin compilación ni prueba runtime; no se garantiza su funcionamiento hasta ejecutar la unión con Signals.

| WAV | Segundos | Pico dBFS | RMS dBFS | DC | Salto loop | Estado |
|---|---|---|---|---|---|---|
| amb_vivero | 24.00 | -12.98 | -28.00 | -0.00000001 | 0.000977 | PCM TESTED; escucha/Unity NOT_RUN |
| amb_heart | 24.00 | -13.24 | -28.00 | 0.00000001 | 0.001495 | PCM TESTED; escucha/Unity NOT_RUN |
| combat_vivero_layer | 16.00 | -13.82 | -28.00 | -0.00000001 | 0.003662 | PCM TESTED; escucha/Unity NOT_RUN |
| combat_heart_layer | 20.00 | -12.79 | -28.00 | 0.00000001 | 0.003540 | PCM TESTED; escucha/Unity NOT_RUN |
| vivero_arrival | 1.40 | -8.54 | -22.00 | 0.00000001 | 0.000000 | PCM TESTED; escucha/Unity NOT_RUN |
| vivero_restored | 2.30 | -6.62 | -22.00 | 0.00000001 | 0.000000 | PCM TESTED; escucha/Unity NOT_RUN |
| vivero_depot_unlock | 1.10 | -8.12 | -22.00 | 0.00000003 | 0.000000 | PCM TESTED; escucha/Unity NOT_RUN |
| vivero_depot_denied | 0.55 | -11.02 | -22.00 | -0.00000011 | 0.000000 | PCM TESTED; escucha/Unity NOT_RUN |
| jardinero_cut_warn | 0.55 | -8.01 | -22.00 | -0.00000002 | 0.000000 | PCM TESTED; escucha/Unity NOT_RUN |
| jardinero_seed_warn | 0.70 | -8.80 | -22.00 | 0.00000001 | 0.000000 | PCM TESTED; escucha/Unity NOT_RUN |
| jardinero_charge_warn | 0.75 | -9.77 | -22.00 | -0.00000001 | 0.000000 | PCM TESTED; escucha/Unity NOT_RUN |
| jardinero_defeated | 1.80 | -7.28 | -22.00 | 0.00000001 | 0.000000 | PCM TESTED; escucha/Unity NOT_RUN |
| heart_locked | 0.65 | -10.25 | -22.00 | -0.00000001 | 0.000000 | PCM TESTED; escucha/Unity NOT_RUN |
| heart_ready | 1.50 | -7.26 | -22.00 | -0.00000004 | 0.000000 | PCM TESTED; escucha/Unity NOT_RUN |
| heart_chamber_enter | 1.20 | -8.73 | -22.00 | 0.00000001 | 0.000000 | PCM TESTED; escucha/Unity NOT_RUN |
| heart_pair_transition | 1.10 | -8.72 | -22.00 | -0.00000003 | 0.000000 | PCM TESTED; escucha/Unity NOT_RUN |
| quietud_attack_warn | 0.80 | -8.23 | -22.00 | 0.00000001 | 0.000000 | PCM TESTED; escucha/Unity NOT_RUN |
| quietud_defeated | 2.20 | -7.97 | -22.00 | 0.00000002 | 0.000000 | PCM TESTED; escucha/Unity NOT_RUN |
| final_choice_select | 0.90 | -8.04 | -22.00 | 0.00000002 | 0.000000 | PCM TESTED; escucha/Unity NOT_RUN |
| final_circulation | 2.50 | -8.56 | -22.00 | 0.00000000 | 0.000000 | PCM TESTED; escucha/Unity NOT_RUN |
| final_conservation | 2.50 | -9.43 | -22.00 | -0.00000001 | 0.000000 | PCM TESTED; escucha/Unity NOT_RUN |
| vivero_support_warn | 0.65 | -8.81 | -22.00 | -0.00000000 | 0.000000 | PCM TESTED; escucha/Unity NOT_RUN |
| vivero_support_activate | 0.90 | -9.25 | -22.00 | -0.00000005 | 0.000000 | PCM TESTED; escucha/Unity NOT_RUN |
| vivero_enemies_alert | 0.70 | -8.77 | -22.00 | -0.00000006 | 0.000000 | PCM TESTED; escucha/Unity NOT_RUN |

Los cuatro loops fueron concatenados tres veces en memoria y el salto de unión se comparó con percentil 99,9 de diferencias internas. Pasa umbral 1,5×p99,9 + paso PCM. Evidencia numérica, no afirmación de ausencia audible de clicks. Pico menor a -1 dBFS, DC absoluto menor a 0,0001 y ningún WAV excede 6 MiB. Ver catálogo para valores por archivo.

Riesgos: aprobación estética pendiente; cuatro composiciones Corazón y fases Quietud no son diseño aprobado; empalmes/mezcla no escuchados; C# y API conjunta sin compilar. Fuentes son editables, arte de prototipo integrable. Mockups no son escenas ni evidencia de combate real. No hay animación de sprites exportada como clip Unity ni estados guardados por arte.
