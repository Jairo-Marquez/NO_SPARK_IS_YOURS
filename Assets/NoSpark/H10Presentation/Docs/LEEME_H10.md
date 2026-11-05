# Hito 10 LAPTOP · Presentación

Base: `40a22454d2f13893d29cf39d80eaedb45105d3de`, identificada en el ZIP fuente adjunto. SHA-256 fuente: `2153843dc8fdc8f906a45e71f10431aa3687228dff08076a133ff70a0c9d0e1f`. No se afirma verificación autenticada del remoto.

Solo añade H10Presentation y su `.meta`. No contiene gameplay, C#, escenas, prefabs, cámaras, UI global, guardado o ensamblados nuevos. No cambia H08/H09/Core/Operation, Packages, ProjectSettings o URP. Sin commits, ramas o push.

## Importar

1. Cierra Unity y conserva una copia del proyecto. Extrae el ZIP exterior en una carpeta auxiliar.
2. Comprueba el SHA-256 del ZIP incremental contra su `.sha256`.
3. Con Python 3, desde esa carpeta:

```text
python Instalar_H10.py --project "RUTA/PROYECTO" --package "H10Presentation_incremental.zip" --inventory "Manifest_H10.json"
```

4. Si devuelve `VERIFIED_READ_ONLY`, repite con `--install`. Se crean exclusivamente archivos nuevos. Un archivo existente diferente o un GUID ocupado detiene toda la operación. No hay opción de forzar sobrescrituras. Repetir una instalación idéntica devuelve `ALREADY_INSTALLED`.
5. Abre Unity 6000.5.5f1 y comprueba importación y consola. Conserva los `.meta` incluidos. No es necesario cambiar ninguna configuración protegida.

## Contrato exacto para celular

Los diez PNG están en `Assets/NoSpark/H10Presentation/Resources/NoSpark/H10Presentation/`. Se importan como **Texture2D**, RGBA, sRGB, sin mipmaps ni compresión destructiva, filtro bilinear y Clamp. No se han configurado como Sprite porque el contrato pide Texture2D.

| Nombre sin extensión | Significado |
|---|---|
| decision_personal | Energía conservada en el equipo; núcleo dentro del bastidor. |
| decision_cesion | Energía dirigida a las tres conexiones del entorno. |
| conduit_off | Instalación sin energía. |
| conduit_on | Instalación energizada; no acredita restauración permanente. |
| path_personal | Flecha de ruta con símbolo del núcleo conservado. |
| path_cesion | Misma flecha con símbolo de distribución al entorno. |
| furnace_cold | Horno del refugio con Fundición pendiente. |
| furnace_warm | Horno del refugio cuando el hito real de Fundición esté restaurado. |
| cup_cracked | Taza agrietada y fría. |
| cup_steam | Misma taza reparada/en uso; consecuencia ambiental de servicio recuperado. |

Ejemplo de consumo, sin extensión:

```csharp
Texture2D visual = Resources.Load<Texture2D>("NoSpark/H10Presentation/decision_personal");
```

Todos los lienzos miden 512×512, con alfa y centro/pivote de referencia (0,5; 0,5). Usa el rectángulo completo. **No recortes cada imagen por su alfa**: desplazaría la taza al aparecer vapor. Si se crea un Sprite por código, conserva el mismo Rect, pivote y PPU en las dos variantes; el tamaño en mundo lo decide celular. No añadas colliders a partir de estos iconos.

Consulta las diez claves exactas en `Data/Recursos_H10.json`. Es documentación de presentación, no un requisito de runtime adicional. Los siete microtextos en `Data/Microtextos_es.json` son sugerencias revisables; no cambian reglas ni datos de campaña.

## Estados y claridad

Conduit_on representa energía en la instalación, incluida la activación temporal por cesión. No debe encender por sí mismo el horno del refugio, reparar permanentemente la taza ni marcar Fundición restaurada. Furnace_warm y la consecuencia ambiental cup_steam deben vincularse al hito persistente real según la integración de celular.

El mensaje de regreso sin restauración se usa cuando el hito permanente sigue pendiente; no basta con que el intento actual no lo haya completado, pues un perfil anterior podría tenerlo restaurado. Ninguna taza implica curación, consumo o recompensa nueva.

Los símbolos conservan forma y posición. Las diferencias también se leen por distribución, trazo o presencia de llama/vapor; no dependen solo del color. Las flechas apuntan al este en ambas rutas: girar o espejar, si corresponde, es decisión de celular y debe aplicarse igual a ambas.

En la guía se muestran las parejas a 160 y 48 px sobre fondos oscuro y claro. Recomiendo 64 px o más para señales y 96 px para horno/taza; son tamaños de presentación sugeridos, no valores de gameplay. Verifica su lectura bajo la cámara y HUD reales antes de fijarlos.

## Procedencia artística

Diez dibujos vectoriales originales para esta entrega, extendiendo la línea nativa de SVG de H09: carbón, cobre envejecido, barro y cerámica. No se copiaron PNG de otros hitos ni se recolorearon imágenes existentes. Las fuentes SVG nuevas están en `ArtSource/` y se rasterizaron con Inkscape a PNG. No se usó generación de imágenes para estos recursos: se priorizó el dibujo vectorial para garantizar alineación exacta entre estados.

Los pares comparten literalmente el grupo SVG `object`; solo cambia la capa `state`. La guía y la comprobación de hashes del grupo común permiten revisar esa correspondencia. El vapor queda en el espacio superior reservado; la base y el asa de la taza no se mueven.

Paleta: carbón #191b1d, acero #383b3c, cobre #936443, barro #a46749, cerámica #d4c4a2 y ámbar #efb75e. El cian #62c5bb se limita a pequeños puntos de energía. No hay texto incrustado, marcas comerciales, nombres de personajes o nuevos episodios canónicos.

Los PNG están listos para importar; las fuentes SVG son solo autoría y no requieren instalar paquetes SVG. Python, Pillow e Inkscape se usaron para producir/verificar los archivos, no son dependencias del juego. El instalador solo requiere Python estándar.

## Pruebas

Los resultados ejecutados se encuentran en `Informe_pruebas.json` dentro de la entrega exterior: nombres/rutas, PNG RGBA y transparencia, dimensiones, alfa, parejas de geometría común, metadatos de carpetas, GUID, hashes y ensayos del instalador. La inspección visual se hizo sobre la guía estática, no sobre una captura de Unity.

**Pendiente:** importar en Unity, cargar las diez claves mediante Resources.Load<Texture2D>, comprobar transparencia/filtro y lectura con cámara/HUD, contrastar elecciones con el gameplay de celular y verificar la distinción temporal/permanente. No hay Unity disponible aquí, no se han ejecutado tests EditMode ni gameplay y no se certifica esa integración.
