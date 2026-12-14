# Trama · pulido de animación ambiental

Fuente visual de las exportaciones: `TramaAcabado.png` del menú C3.2 R4. Se conservan el panorama, el sello, la rueda, la ocultación del arco y los marcos aprobados.

`PulidoAmbiental.cs` se ejecuta fuera de Unity con System.Drawing. El método `Exportar` recibe la ruta del panorama de 1920 × 1080 y un directorio de salida existente. Produce tres PNG RGBA, con retícula de 4 × 4 y 2 texeles de separación por lado.

| Atlas | Celda | Uso |
| --- | ---: | --- |
| CaucePulido | 512 × 128 | 16 estados cíclicos de los reflejos pintados, con máscara de ribera fija y muestreo en perspectiva |
| CascadaPulido | 128 × 128 | 16 estados de filamentos que descienden. Los dos saltos comparten atlas y tienen desfase y cadencia propia |
| FloraPulido | 128 × 128 | 8 estados de flores del primer plano y 8 estados de flores del pretil. Las raíces quedan fijas |

`TramaMenuScenery` funde cuadros consecutivos en la GUI de Trama. El modo reducido conserva una composición fija a partir del panorama aprobado y un instante fijo de agua, humo y rueda.
