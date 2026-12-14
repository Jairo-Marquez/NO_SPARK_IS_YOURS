# Trama · último ajuste de rueda, brisa y luciérnagas

El panorama de entrada es `TramaAcabado.png` del menú aprobado. La silueta del rotor y el atlas de eje y cojinete proceden de los recursos existentes.

`CierreTramaArte.cs` exporta dos PNG RGBA a partir de ese panorama. Se ejecuta fuera de Unity con System.Drawing. El método `Exportar` recibe la ruta del maestro 1920 × 1080 y el directorio de salida.

- `JambaCierre.png` conserva píxeles del arco original. Su máscara local oculta el extremo del eje y parte del borde donde se superponen a la piedra. El recorte mide 164 × 336 y empieza en (1366, 431).
- `FloraCierre.png` contiene 8 poses de flores y hojas del primer plano y 8 del pretil. Se empaqueta en 512 × 512 con celdas de 128 y margen de 2 texeles. La deformación se reduce hacia el pie de cada tallo y se recorta antes de entrar en la mampostería.

`ComposicionAcabado.json` guarda el nuevo encuadre del rotor. El renderer aplica una perspectiva común a disco y aro y usa la proyección fija del arco para componer su profundidad. Las luciérnagas reutilizan el atlas de ambiente con rutas, halos y núcleos ajustados. En movimiento reducido, la flora descansa y las luciérnagas conservan la pose de referencia.
