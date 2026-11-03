# Hito 03 · Vivero Alpha parcial

Esta entrega amplía VS1 actual; no constituye todavía un distrito completo certificado.

## Instalar y recorrer
Conservar respaldo del proyecto, salir de Play y comparar los hashes before del inventario antes de reemplazar scripts existentes. Copiar únicamente Assets del incremental a la raíz del proyecto. No copiar Entrega dentro de Assets. Los .meta existentes conservan exactamente sus bytes. No modificar paquetes ni ajustes.

Abrir Assets/NoSpark/ViveroAlpha/Scenes/NoSpark_Vivero_Alpha.unity y Play. F confirma entrada y taller, WASD mueve, ratón apunta, clic izquierdo dispara, Espacio esquiva, clic derecho/Q canales Manual, E interactúa y sale, Tab consulta y Esc pausa. R reinicia todo.

Secuencia: Umbral (combate), Tres cierres (rescate), Canal servicio (desconexión), Criadero (combate), taller, Galería rescate, Semilleros (combate), Regulador (desconexión), Jardinero (guardián), extracción. Hay siete encuentros principales y un guardián, sin duplicar escenas para aumentar el contador. Los cuatro encuentros VS1 eran principales: entrada segura, taller y resultado eran estados auxiliares. Alpha conserva esa distinción y mueve el taller al cuarto encuentro.

Sembrador anuncia dos posiciones de semillas antes del impacto. Nido genera hasta cuatro brotes por encuentro en total, condicionado al límite de ocho enemigos vivos. Los brotes reutilizan combate/vida de Podador como aproximación provisional. Jardinero tiene 3500 integridad, cortes radiales con zona interior segura, dos semillas marcadas y carga recta bloqueada por muros/jardineras. Sus tiempos/radios no especificados por el GDD son parámetros iniciales de prueba, no balance aprobado. Ralentización del guardián limitada a 10%. No se implementa postura porque el catálogo actual no contiene Impulso/Fractura.

Al resolver cada encuentro principal se acreditan 10 remaches, 30 al guardián; no se paga por enemigos ni brotes. El HUD muestra balance y total obtenido. El taller permite curar 30 por 25, una vez; no resucita ni supera integridad máxima. El saldo de expedición se descarta al terminar/reiniciar. La revisión de cesión y trazado mantiene la implementación existente.

## Limitaciones esenciales
- Faltan las ofertas de tres piezas/reliquias, inventario de reserva, tienda completa y renovación del GDD. Los remaches y la cura son funcionales pero la economía está incompleta.
- No hay hitos persistentes ni guardado en esta base. No se añadió un guardado paralelo incompatible; desbloqueo de Corredora y restauración permanente quedan pendientes.
- Las rutas son recorridos espaciales fijos con flanqueos, no bifurcaciones de mapa con selección y cierre de alternativa. Ese sistema sigue pendiente.
- Guardián y enemigos nuevos requieren comprobar legibilidad, equilibrio, navegación y concurrencia de sus avisos con la infraestructura. El presupuesto global de peligros de las semillas nuevas aún necesita validación y coordinación completa con los aparatos.
- Arte provisional reutilizado del kit existente, sin animaciones finales de los nuevos enemigos.
- No hay Unity ni compilador C# en el entorno de autoría. Las pruebas NUnit y el recorrido manual NO se han ejecutado; no se afirma duración ni ausencia de errores de compilación.

## Verificación en Unity
Ejecutar Test Runner/EditMode completo: 84 casos anteriores más 8 nuevos (92 en fuente; verificar descubrimiento real). Guardar XML y consola. La integración nueva usa impactos controlados para verificar las ocho resoluciones y no demuestra destreza ni patrones del guardián.

Jugar A/B1/VS0/VS1 primero. Después completar Alpha conservando y cediendo. Confirmar: rescates/desconexiones permiten salir con enemigos vivos; taller solo tras el cuarto; remaches una vez por objetivo y cura una vez; Nido deja de producir al morir y nunca supera cuatro brotes/ocho activos; Sembrador anuncia posiciones fijas; Jardinero alterna tres patrones, recibe daño real de agujas/canales/red y respeta muros. Probar derrota durante cada patrón, reinicio, final/extracción y recuperación de cesión. Medir duración y comprobar peligros simultáneos antes de aprobarlo.

El inventario lista rutas y hashes; el respaldo contiene todos los archivos existentes modificados y metadatos. Para revertir con Unity cerrado, restaurarlos y retirar únicamente archivos added que conserven los hashes de esta entrega; combinar manualmente si hay trabajo posterior. No ejecutar migradores históricos ni reset destructivo.
