# Hito 01 · Vivero Vertical Slice 0

La entrega contiene una implementación del recorrido. La importación, compilación, los tests de Unity y la comprobación manual están **pendientes en el entorno de producción**. No se ha medido todavía la duración de 10–15 minutos.

## Integrar

1. Cerrar Play y conservar un respaldo del proyecto actual. El ZIP original adjunto permanece intacto. `Entrega/Respaldo_Core_antes_VS0.zip` contiene las versiones originales de los dos scripts compartidos y sus `.meta`.
2. Antes de copiar, ejecutar opcionalmente el verificador de solo lectura: `python Entrega/Verificar_Entrega.py --project RUTA_DEL_PROYECTO --phase before`. El verificador usa el inventario de esta entrega y no escribe en el proyecto.
3. Si el verificador detecta modificaciones locales respecto a la base, detenerse y revisar el diff. La base de esta entrega es `NO_SPARK_IS_YOURS-main.zip`, SHA-256 `0436e42c196d889092004486ba7be3524f4beb13bc87ba0842bf39d8d933453b`.
4. Copiar únicamente la carpeta `Assets` del incremental a la raíz del proyecto. Se reemplazan intencionadamente `StageASession.cs` y `StageHUD.cs`, conservando sus `.meta` originales. Los demás archivos del incremental son nuevos. No copiar `Entrega` dentro de Assets y no extraer el respaldo sobre el proyecto como paso de instalación.
5. Abrir Unity **6000.5.5f1** y esperar la importación. No aceptar actualizaciones de Packages, URP o ajustes protegidos como parte de esta instalación. Revisar cualquier diff que Unity proponga.
6. Ejecutar `NO SPARK IS YOURS > Vivero VS0 > Validar referencias (solo lectura)`. Después ejecutar el verificador con `--phase after` para comprobar hashes y metadatos conservados.

No se necesitan cambios de Build Settings para abrir o probar la escena en el Editor. La carpeta `Entrega` contiene evidencia estática, manifiesto y respaldo; no añade paquetes.

## Escena y controles

Abrir `Assets/NoSpark/Vivero/Scenes/NoSpark_Vivero_VS0.unity`, o el menú `NO SPARK IS YOURS > Vivero VS0 > Abrir recorrido`, y pulsar Play.

| Acción | Control |
| --- | --- |
| Movimiento | WASD |
| Apuntar | Ratón |
| Aguja básica | Clic izquierdo mantenido |
| Esquiva / activador Paso | Espacio |
| Canal A si es Manual | Clic derecho |
| Canal B si es Manual | Q |
| Confirmar entrada/taller y comenzar combate | F o botón del panel |
| Continuar tras despejar una sala | E cerca del rombo de salida, a la derecha |
| Abrir/cerrar bastidor | Tab; E cerca del relé en zona segura |
| Pausa / cerrar consulta | Esc |
| Reiniciar todo Vivero | R o botón del resultado |

El perfil inicial conserva Manual/Dardo/Chispa y Paso/Halo/Escarcha. El panel permite conservar Chispa, cederla con Cruce/Borde e intercambiar las piezas ya equipadas. No se habilita el catálogo libre de prueba B1 como sistema de desbloqueos de campaña.

## Recorrido

Entrada segura → Semilleros (5 enemigos) → Canales de cobre (6) → Taller seguro → Jardineras (7) → Salida del Vivero (8) → salida provisional.

Son cuatro salas de combate y una estancia segura de taller. Los cambios de sala se construyen dentro de la misma escena, con el mismo protagonista. No requieren cargar escenas mediante Build Settings.

Antes de empezar se puede conservar Chispa o cederla; ninguna cesión es obligatoria. Después de la segunda sala, E lleva a un espacio seguro sin enemigos ni aparatos activos. Allí se muestran las dos salas restantes y puede cambiarse la cesión o Cruce/Borde una vez. Cancelar restaura el borrador; mantener una decisión idéntica no gasta la revisión. F confirma y sale del taller. Las salas ya resueltas no se vuelven a generar.

Cada encuentro tiene un conjunto finito de enemigos. Se restablecen cargas y recargas al resolverlo; **la integridad no se cura** al cambiar de sala o visitar el taller. La salida final exige despejar la cuarta sala y pulsar E en el rombo. Entonces se recupera el efecto cedido, aparece el resumen y R reinicia desde la entrada con integridad y configuración iniciales.

## Pruebas automatizadas

En `Window > General > Test Runner > EditMode`, ejecutar **Run All**. El código contiene 66 casos: los 37 anteriores y 29 nuevos. El número descubierto por Test Runner debe verificarse dentro de Unity; esta entrega no incluye un resultado NUnit de ejecución.

| Suite | Casos en fuente | Estado en esta entrega |
| --- | ---: | --- |
| StageARuleTests | 17 | Pendiente de regresión |
| StageB1RuleTests | 18 | Pendiente de regresión |
| StageB1IntegrationTests | 2 | Pendiente de regresión |
| JourneyProgressTests | 15 | No ejecutados en Unity |
| ViveroAssetTests | 11 | No ejecutados en Unity |
| ViveroIntegrationTests | 3 | No ejecutados en Unity |

Las cinco integraciones se ejecutan desde EditMode y entran/salen de Play explícitamente. Las de Vivero resuelven enemigos mediante impactos controlados para comprobar el flujo; no son una medición de dificultad, duración ni habilidad del jugador. Guardar el resultado XML desde Test Runner y la consola del Editor. Ante un fallo, conservar el caso, stack trace y pasos antes de corregirlo.

## Comprobación manual requerida

1. Abrir A y B1 y repetir los controles y ensayos ya aprobados antes de esta entrega.
2. En Vivero, jugar una vez conservando Chispa hasta el final, sin saltarse enemigos. Comprobar que E no avanza durante el combate ni lejos de la salida.
3. Repetir cediendo Chispa/Cruce; comprobar pérdida del efecto personal y suplemento, dos parejas, tres impactos, aviso y daño neutral existentes.
4. En el taller, previsualizar Conservar/Borde e intercambios, cancelar y verificar que la decisión confirmada no cambia. Confirmar una revisión a Borde y comprobar su geometría en las dos salas restantes.
5. Recibir daño antes del taller y verificar conservación de integridad al pasar por él. Confirmar también la opción de recuperar Chispa.
6. Abrir Tab y Esc durante un aviso; comprobar que no avanzan combate ni temporizadores y que la salida no se confirma con una consulta abierta.
7. Finalizar, revisar el resumen, reiniciar tres veces y provocar una derrota. Verificar ausencia de peligros, cámaras, HUD o protagonistas duplicados.
8. Probar 1280×720 y una ventana menor: HUD, panel, apuntado y bloqueo de disparo sobre UI. Medir tiempo real total y tiempo activo mostrado, dificultad, rutas y enemigos atascados. La lectura del panel y la pausa no suman al reloj activo.

No declarar funcional/certificado hasta completar importación, compilación, los 66 casos descubiertos y el recorrido manual. El estado 37/37 previo procede del usuario; no sustituye una ejecución de regresión sobre estos cambios.

## Limitaciones y decisiones pendientes

- Objetivo de 10–15 minutos sin verificar. El tramo puede resultar más corto; no se añadieron esperas, oleadas infinitas ni cambios de vida/daño para forzar duración. Ajustar ritmo después de medirlo con jugadores.
- Taller tras dos encuentros como compresión provisional de este slice. No sustituye la estructura completa del distrito de siete encuentros y guardián descrita por el GDD.
- Cierre provisional por salida del tramo; no se implementa ni se simula la victoria contra un guardián nuevo.
- Sin guardado, recompensas, economía, desbloqueos, campaña, rutas ramificadas ni nuevos enemigos/habilidades. Estas funcionalidades requieren sus entregas correspondientes.
- Se reutilizan únicamente Podador y Corredor del catálogo de Vivero ya implementado. Sembrador y Nido no están en esta base y quedan pendientes. Artillero permanece disponible en A/B1.
- Vivero emplea Chispa y Escarcha personales y la ley Chispa existentes. No se concede Resina ni un nuevo inventario de campaña.
- Arte, sonido, navegación local de los enemigos y escalado visual siguen siendo provisionales. La validación geométrica no reemplaza comprobar posibles atascos en Play.
- Sin build de desarrollo ni mediciones de rendimiento realizados aquí. No se modificaron configuraciones protegidas, no se ejecutaron migradores históricos y no hubo commits/push.

## Recuperación

Con Unity cerrado y sin trabajo posterior, restaurar los dos scripts originales del respaldo. Retirar exclusivamente las rutas marcadas `added` en el inventario, después de comprobar que sus hashes siguen siendo los de esta entrega. No borrar ampliamente Assets ni usar reset destructivo. Si existen cambios posteriores, combinar manualmente. Los `.meta` originales nunca se sustituyen por GUID nuevos.
