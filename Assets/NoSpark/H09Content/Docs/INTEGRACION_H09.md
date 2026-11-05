# Hito 09 CELULAR · Fundición explorable

Este módulo es contenido de mundo para integrar con LAPTOP. No es una nueva operación ni un juego independiente. La entrega completa es un solo archivo exterior: **HITO09_CELULAR_ENTREGA.zip**.

## Base y seguridad

Base inspeccionada: `9677cbd2f908f067bb32b3b7593deb4e3afffa9d`, identificada por el comentario del ZIP fuente adjunto. SHA-256 del archivo fuente: `f1f0184248f99ca7aecd235364ab8fbf997ea27bd5fe352e50020a69681af6e8`. No se afirma una verificación autenticada del remoto GitHub.

Unity 6000.5.5f1, URP 2D. Los 724 archivos de la base permanecen idénticos. Solo se añaden `Assets/NoSpark/H09Content/**` y `Assets/NoSpark/H09Content.meta`. No se modifican H08, Core, Operation, World, escenas anteriores, Packages, ProjectSettings ni URP. No hay commits, ramas, push o migradores.

## Instalación

1. Cierra Unity y conserva una copia del proyecto. Descomprime el archivo exterior en una carpeta auxiliar, no sobre el proyecto.
2. Comprueba `H09Content_incremental.zip.sha256`. En PowerShell: `Get-FileHash .\H09Content_incremental.zip -Algorithm SHA256`.
3. Desde la carpeta auxiliar, ejecuta con Python 3:

```text
python Integracion/Instalar_H09.py --project "RUTA/PROYECTO" --package "H09Content_incremental.zip" --inventory "Inventario_H09.json"
```

4. Debe devolver `VERIFIED_READ_ONLY`. Repite con `--install` para incorporar los archivos nuevos. El resultado esperado es `INSTALLED_NEW_FILES_VERIFIED`; repetir devuelve `ALREADY_INSTALLED`. El instalador no sobrescribe archivos existentes diferentes. Ante conflicto se detiene sin escribir. Comprueba contexto de base, payload, hashes y GUID.
5. Abre Unity y espera a que importe. No cambies configuraciones protegidas para resolver un error: conserva la consola y revisa primero las referencias del módulo.
6. Ejecuta el validador de lectura:

```text
python Assets/NoSpark/H09Content/Docs/Validar_H09.py --project "RUTA/PROYECTO" --inventory "RUTA/Inventario_H09.json"
```

El resultado `STATIC_OK_UNITY_PENDING` solo certifica las comprobaciones Python descritas, no compilación ni gameplay. Para retirar este módulo antes de integrarlo, con Unity cerrado conserva una copia y mueve la carpeta H09Content y su `.meta` fuera de Assets. No retires contenido que ya tenga referencias de LAPTOP sin coordinar esa integración.

## Contrato para LAPTOP

Assembly: `NoSpark.H09Content`. Namespace y tipo: `NoSpark.H09Content.H09FoundryBuilder`.

```csharp
GameObject root = NoSpark.H09Content.H09FoundryBuilder.Build(parent, foundryRestored);
```

Se devuelve una raíz nueva activa, con posición local cero y escala uno bajo parent. Cada llamada crea una raíz independiente; la retirada o reutilización la decide LAPTOP. No se crean jugador, cámara, Canvas, AudioListener, audio, economía, operaciones ni guardado. La única dependencia de runtime es `NoSpark.Core`, para sus marcadores `SolidWall`.

JSON público exacto: **`Assets/NoSpark/H09Content/Data/Fundicion_H09.json`**. Conserva `version`, `hotspots` y `mechanisms`, sin cambiar sus formatos. Las condiciones son únicamente `always`, `firstRescue`, `foundryRestored`, `clue` y `research`. El módulo no evalúa condiciones World, ni marca lecturas: lo hace LAPTOP con el perfil real.

| ID | kind | Punto local de interacción |
|---|---|---|
| h09.fundicion.valvula | valve | (-6; -2) |
| h09.fundicion.rele | relay | (0; -0,6) |
| h09.fundicion.compuerta | gate | (7,3; -3) |

Esos puntos están despejados para el radio heredado. Los cuerpos visuales están desplazados respecto al punto para evitar obligar al jugador a entrar en una colisión. Existen anclajes de conveniencia `root/Mechanisms/<id>` y un hijo `Body` con SpriteRenderer; sus posiciones coinciden con el JSON. LAPTOP puede colocar sus indicadores temporales bajo esos anclajes. No son otro sistema interactivo obligatorio.

La compuerta aporta bastidor, guías enrasadas y hoja recogida. Su paso de base está libre. LAPTOP es responsable del bloqueo temporal, interacción y lógica del mecanismo; CELULAR no añade una barrera oculta que pueda bloquear la expedición. No hay un botón E, un HUD o un sistema de estado de aparatos propio en este paquete.

`foundryRestored` solo selecciona presentación: calor del horno, cerámica reparada y testigos de servicio. Debe proceder del hito permanente real de la operación. No se deduce del paso por Vivero, de llegar a Fundición o de manipular un aparato. Los colliders permanecen idénticos entre variantes.

## Organización y edición

- `Runtime/`: builder, DTO/validación de datos, definición ScriptableObject, asmdef y shader unlit propio.
- `Resources/NoSpark/H09Foundry/`: 32 PNG listos como Sprite, plano interno, material y definición con referencias serializadas al plano y al JSON público. No hay copia divergente del catálogo narrativo.
- `ArtSource/`: fuentes SVG editables de los módulos geométricos; no se necesita un importador SVG para jugar. El runtime utiliza los PNG.
- `Data/`: único JSON público para LAPTOP.
- `Editor/`: dos acciones de previsualización en escenas nuevas aditivas sin guardar.
- `Tests/Editor/`: suite `NoSpark.H09Content.Tests`, 18 casos declarados.
- `Docs/`: plano, vistas estáticas, informe, pruebas y verificadores.

El plano interno separa dimensiones visuales `w/h` de huellas `solidW/solidH`. `w/h` son dimensiones locales finales incluso si se gira la textura 90°. Los colliders se construyen en un grupo independiente con `SolidWall`; los sprites decorativos no llevan collider. `state: 1` es una capa visual exclusiva de la variante restaurada y no puede usarse en sólidos. Es un detalle interno de presentación, no una regla de progreso.

## Ver la composición

En Unity: menú **No Spark → Hito 09 → Previsualizar Fundición sin restaurar / restaurada**. Se abre una escena vacía aditiva con la geometría del builder, sin modificar ni guardar escenas anteriores. Usa Scene View en 2D y encuadra la raíz. El menú no inicia una expedición y no permite probar controles.

Las vistas PNG/SVG del paquete se renderizaron fuera de Unity a partir de los recursos y dimensiones reales. Son una revisión estática de composición; no se presentan como capturas del Editor.

La integración con jugador, cámara, E, operación, persistencia y estados temporales corresponde al incremental LAPTOP. Este módulo no cambia su código ni intenta simularlo.
