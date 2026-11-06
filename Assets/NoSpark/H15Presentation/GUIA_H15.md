# H15 · El peso de la chispa

Capa visual LAPTOP para la base `c05e36a` y Unity 6000.5.5f1 URP 2D. Los 12 PNG se cargan con `Resources.Load<Sprite>("NoSpark/H15Presentation/<id>")`. El catálogo especifica los nombres, rutas, dimensiones, pivotes, 128 PPU, color y aplicación. Los tres PNG en `Guias` son láminas de referencia a 640×360.

| Piezas | Estado que decide CELULAR | Ubicación sugerida |
|---|---|---|
| Mantenimiento, reposo y confirmación | `foundryRestored` | Junto al NPC de mantenimiento |
| Compuertas, reposo y confirmación | `reservoirRestored` | Junto al NPC de compuertas |
| Registros, reposo y confirmación | `archiveRestored` | Junto al NPC de registros |
| Diario bloqueado | Entrada no disponible | A la izquierda de su etiqueta |
| Diario nuevo | Disponible y ausente de `worldSeen` | A la izquierda de su etiqueta |
| Diario leído | Disponible y presente en `worldSeen` | A la izquierda de su etiqueta |
| Resplandor | `foundryRestored` | Boca inferior del horno |
| Ondas | `reservoirRestored` | Interior de la canaleta húmeda |
| Proyección | `archiveRestored` | Pivote en lente, haz hacia la derecha |

Para una placa de residente, empezar con un ancho de mundo de 0,42 y ajustar únicamente la transformación visual. En la referencia, el lienzo de 32 px lógicos deja aproximadamente 6 px desde el borde del residente hasta el inicio de la placa. Colocar los acentos fuera de la silueta y de la indicación de interacción. Conservar los anchors y colliders existentes.

Para el diario, reservar 32 px lógicos por icono y centrar respecto al texto. La lámina usa texto de 14, 17,5 y 21 px a 100, 125 y 150 %. En runtime, permitir crecimiento de altura o ajuste de línea para etiquetas más largas. Usar disponibilidad antes que lectura y el estado de la entrada actual antes que cualquier dato de sesión.

Para el refugio, usar 0,90 unidades de ancho para el resplandor, 0,64 para las ondas y 0,74 para la proyección como puntos de partida. Ajustar según la geometría de H14. Dibujar por encima del aparato y por debajo de habitantes, jugador e indicaciones. Recortar las ondas al área húmeda. Usar el alpha del PNG con mezcla normal y tintado blanco. Los recursos son estáticos. Conservar `reduceFlashes` en el control de los demás efectos. Los detalles responden a la persistencia de su propio servicio. Vivero queda pendiente y Corazón permanece inerte.

La comprobación de fallback se hace por ID. Si falta un recurso, omitir ese acento y seguir con la presentación H14. El arte se carga desde datos del perfil al entrar o reconstruir el refugio.

## Entrega a auditoría

Conservar `H15_LAPTOP_incremental.zip` y `MANIFEST_H15_LAPTOP.json` juntos. El manifiesto registra operación `add`, ruta, motivo, SHA-256, GUID y commit corto y completo. Revisar esos datos contra el repositorio y el paquete de CELULAR antes de integrar. El procedimiento de arranque H15 prevé que el equipo ensamble el paquete unificado tras auditar ambos incrementales.

Los importadores PNG se configuraron como Sprite Single Full Rect, Point, Clamp, alpha, sin mipmaps ni física de respaldo. Para revisar en Unity, importar el paquete auditado, cargar las 12 claves, revisar el overlay a 640×360 y probar 100/125/150 %. Comprobar el perfil inicial, Fundición y las combinaciones permitidas de Embalse y Archivo después de la recarga. Probar también el fallback y la opción de reducción de destellos. El informe marca qué se verificó localmente.
