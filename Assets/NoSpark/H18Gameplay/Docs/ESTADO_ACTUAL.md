# H18 CELULAR — entrega final de implementación

**Mi parte de CELULAR H18 está terminada y lista para validación en Unity.**

Esta es la entrega final de implementación de CELULAR; sustituye a NO_SPARK_H18_REVISION 1.zip y a los candidatos anteriores. Compilación, EditMode, PlayMode, Windows y smoke siguen expresamente NOT_RUN. La entrega final de mi parte no equivale a aprobación del macrohito en Unity.
Base declarada: `0ab8b92e37c0ce8b236222fc52016f970f8a014b`. Fecha: 2026-11-08 (UTC).

## Implementación terminada

La entrega contiene las cinco operaciones de campaña, incluido Abrir el Vivero y la nueva Interrumpir Quietud. La quinta exige cuatro servicios persistidos y recorre Vivero → Fundición → cuatro salas del Corazón, con Quietud en la cuarta. Hay dos talleres, continuidad de bastidor/integridad/dinero/cesión y objetivo final real. Quietud tiene 6000 de integridad, tres parejas de ataques aprendidos y transiciones de un segundo. Tras derrotarlo, la elección circulación/conservación se guarda transaccionalmente y puede revisitarse en el refugio sin repetir la campaña ni bloquear piezas.

Los planos y fases pendientes del dictamen anterior se resolvieron bajo la delegación posterior del usuario, no por una supuesta nueva edición del GDD. Ver DECISIONES_H18_FINAL.md y EVIDENCIA_AUTORIZACIONES.md. No quedan decisiones rutinarias pendientes del usuario para esta implementación.

El código incorpora las piezas Cercanía/Satélites/Impulso, postura sin congelar estados, depósito y retorno independientes de Vivero, señales tras transiciones reales y fallbacks de texto/figuras. No hay wallet o perfil de progreso paralelos. OperationDirector sigue siendo el escritor único. El sobre 7 protege la operación final y epílogos; se mantienen los formatos anteriores y el rechazo de datos futuros.

No se modificaron escenas, prefabs heredados, ProjectSettings, Packages, URP, GDD o AlphaState. Los cambios heredados continúan limitados a los 16 scripts autorizados. No hubo commit, merge, push ni publicación. Los perfiles, objetivos, controladores, pruebas y builder nuevos están bajo H18Gameplay. H18Signals se conserva byte por byte.

## Verificaciones realizadas y pruebas pendientes

| Comprobación | Estado | Evidencia/límite |
|---|---|---|
| Base congelada | PASS estático | 2319 archivos, cero diferencias con manifiesto; base_verification.txt |
| Alcance y metadatos | PASS estático | 16 heredados; los 1237 .meta originales permanecen idénticos; audit.json/ARCHIVOS.tsv; GUID únicos |
| Sintaxis de todos los C# | PASS de parser | Tree-sitter sin errores; no resuelve tipos ni compila Unity |
| Geometría de campaña | PASS del modelo | 36 variantes de sala/rama, incluidas las cuatro del Corazón; pasos a relé, salida y objetivos |
| Fuelles | PASS del modelo | 72/72 variantes con dos aparatos; 68 claves únicas por guardianes compartidos; cero déficits o cruces de cobertura/muros; paso seguro evitando ambos corredores |
| Dependencias y referencias | PASS estático | 50 assemblies, 161 dependencias locales, tres asmref y ocho referencias serializadas resueltas; sin ciclos; references.json |
| Incorporación incremental | PASS estático | Copia limpia verificada por run_h18_qa.py; configuración conservada; qa_preflight.json |
| Importación y compilación Unity | NOT_RUN | No hay Editor 6000.5.5f1 ni conexión Pipeline accesible aquí |
| Pruebas H18 | NOT_RUN | 146 casos escritos: 136 EditMode y diez UnityTests; cero ejecutados |
| Regresión histórica | NOT_RUN | Las 499 pruebas anteriores son historial recibido, no un resultado nuevo |
| Windows build/smoke | NOT_RUN | Builder preparado, ningún .exe generado ni jugado aquí |
| Arte/audio de LAPTOP unidos | NOT_RUN | Sus bytes no están disponibles; fallback funcional en código; el tipo de presentador opcional sigue sin verificarse |

El modelo geométrico no ejecuta Physics2D. El test de 20 encuentros usa daño controlado para verificar conexiones y no demuestra balance, duración o habilidad del jugador. Las pruebas escritas y el builder no se cuentan como pruebas ejecutadas.

## Paquetes y aceptación

| Paquete | Implementación y validación pendiente |
|---|---|
| C01 | Arquitectura e inventario históricos conservados; nuevas extensiones inversas sin ciclos de assemblies |
| C02 | Perfil cuatro servicios, formatos 1–7, intento separado, rollback y respaldo; ejecución I/O en Unity pendiente |
| C03 | Operaciones Vivero y Quietud en expediciones, mapa y portada; gate real de cuatro servicios |
| C04 | Dos distritos completos para cada operación nueva, talleres y continuidad; flujo manual pendiente |
| C05 | Objetivos de rescate/desconexión/combate, geometría modelada; Physics2D real pendiente |
| C06 | Enemigos y presupuesto compartido de brotes/enemigos; comportamiento real pendiente |
| C07 | Dos fuelles por trazado, límite compartido de peligros y 72 casos de ubicación; validación Unity pendiente |
| C08 | Jardinero y avisos; combate/duración sin medir |
| C09 | Depósito, retorno y servicio separados; rollback/cues escritos y cubiertos por pruebas aún no ejecutadas |
| C10 | Tres piezas y reacciones, límites de guardianes y postura corregida; balance real pendiente |
| C11 | Solo cuatro servicios habilitan la operación final; no se usa el límite informativo H17 como gate |
| C12 | Cuatro perfiles/objetivos Corazón nuevos y operación de 20 encuentros implementados bajo delegación |
| C13 | Quietud 6000, tres parejas, transiciones, victoria y ambos epílogos persistentes implementados |
| C14 | UI con scroll, ceremonias desde commits, presentación nativa y recursos opcionales; QA visual/audio pendiente |
| C15 | SHA/GUID/diffs, preflight y ejecutor/builder disponibles; G4/G5 no acreditados sin Unity y revisión final |

## Decisiones resueltas y límites externos

Los bloqueos B-GDD-01/02 del dictamen se sustituyen por las decisiones delegadas detalladas en DECISIONES_H18_FINAL.md. No se modifica el archivo GDD ni se afirma que esos planos o umbrales estuvieran especificados antes.

La falta del paquete LAPTOP no bloquea el progreso del juego: se conservan figuras/texto y silencio como fallback. Su importación exacta, coexistencia de audio y calidad artística deben verificarse cuando se disponga del lote. No se escribieron archivos en H18Presentation/H18Audio.

La limitación de este entorno es de ejecución, no de permiso: no tiene Unity Editor. El ejecutor busca el Editor correcto y registra NOT_RUN si no lo encuentra. La autorización de control no se transforma en una conexión a la laptop. No se afirma que la implementación compile o sea jugable hasta observar esa evidencia.

## Incorporación y ejecución

Usar una copia nueva de la base declarada, nunca main. Assets es el incremental completo de CELULAR; auditoria contiene manifiestos, diffs y antecedentes. CORRECCION_POSTURA_APLICADA.patch es solo evidencia de una corrección ya incorporada: no reaplicarlo.

EJECUTAR_QA_H18.md describe run_h18_qa.py. El script verifica el ZIP/base, crea una copia nueva y ejecuta las suites con Unity 6000.5.5f1; opcionalmente integra LAPTOP por separado. Sin sus assets se validan fallbacks. Con --build-windows invoca el builder nuevo sin cambiar Build Settings ni configuración. Devuelve XML/logs/JSON y no declara cerrado H18 automáticamente. Los tests nuevos suman 146 y no se permite dar por aprobado un subconjunto u omisiones.

El único ZIP final contiene todo el incremental CELULAR para incorporarlo a la base indicada; no incluye la base heredada ni un ejecutable. El exportador original 14 permanece intacto; se usa una lista auditada de 16 excepciones porque el original rechaza cambios heredados incluso autorizados. Los permisos y el inventario completo están adjuntos.
