# H17 · Operación alfa · Guía visual LAPTOP

Base publicada declarada a1cf323; snapshot recibido sin Git, 2.112 archivos verificados por el validador original. Unity 6000.5.5f1 URP 2D. Este módulo aporta presentación. No implementa interfaz interactiva, arranque, guardado ni un ejecutable. El GDD completo no está adjunto; no se introducen decisiones narrativas.

## Dirección y procedencia

Ilustración vectorial original de líneas sólidas, carbón, cobre y papel cálido, extendiendo las paletas H14–H16. Motivos específicos: horno de cerámica, bomba con conductos y anaqueles de registros. Protagonista de espaldas con silueta felina carbón y bastidor cobrizo, núcleo cian, sin nombre ni biografía. Refugio representado como pequeño espacio remendado. Las ilustraciones son recursos de interfaz y no planos ni escenas transitables.

Creado mediante SVG originales, rasterizados con Inkscape. Python y Pillow componen guías y verifican imágenes. DejaVu Sans se usa en el logo y las guías, bajo licencia libre DejaVu/Bitstream Vera. El SVG del logo se convierte a contornos; no se distribuyen fuentes tipográficas. Los demás SVG runtime no contienen texto. No se emplea stock, audio ni material externo adicional. Los símbolos de estado mostrados en mockups son los PNG H16 existentes, sin duplicarlos en Resources H17. H15 conserva símbolos de diario nuevo/leído. No se necesita importador SVG para cargar los PNG.

## Importación y rutas

Todos los sprites se encuentran con `Resources.Load<Sprite>("NoSpark/H17Presentation/" + id)`. Catálogo con dimensiones, GUID, fuente, PPU y condición. PNG RGBA, Sprite Single, Full Rect, pivote central, 128 PPU, sRGB, Bilinear, Clamp, sin mipmaps ni física generada, sin compresión. Bilinear facilita el reescalado de ilustración vectorial; no se pretende pixel art. Iconos 64×64 dibujados a 32–48 px; el resto usar ajuste proporcional, sin estirar. No se incluye dependencia obligatoria a CELULAR.

Logo y cuatro iconos tienen transparencia real; los tres acentos también. title_background es completamente opaco. Las superficies restantes son opacas para ofrecer contraste constante. No usar additivo ni tintes de estado sobre tarjetas. Escala Unity en mundo = dimensiones/128, pero el uso previsto es UI, ajustado al rectángulo correspondiente.

## Composición y áreas seguras

Coordenadas de portada en referencia 640×360; multiplicar por 2 para 1280×720, por 3 para 1920×1080. Columna izquierda libre x=24..278 y=24..334; ilustración a la derecha. Logo aproximadamente x=18 y=28 ancho245 alto82. Botones x=21 y=152 ancho247 alto32, separados 6 px; permitir altura adicional para texto a 150 %. Contenido dentro del 5 % de margen exterior. El fondo no contiene botones ni marca de restauración.

Cabeceras 1280×480: reservar x=64..676 y=64..416 para texto; la ilustración ocupa la derecha. En el resumen y diario usar un panel sólido carbón debajo del texto si hace falta más anchura. Las tarjetas son arte 640×360 sin títulos: colocar nombre, estado, checkpoint y CTA en un bloque sólido independiente debajo. Motivos diferentes con cámara y escala comunes. No recortar la parte superior de bomba o anaqueles.

alpha_limit y pausa en 1280×720: margen de 64 px. En alpha_limit reservar texto x=64..764; motivo pequeño a la derecha. Pausa reserva x=64..1064. Ninguna imagen dibuja un mapa transitable, Corazón abierto, estación Vivero restaurada ni un final canónico. alpha_limit solo acompaña el texto informativo cuando los tres servicios están realmente confirmados. Mantener acceso a refugio, repeticiones y registros.

Dibujo: fondo → acento opcional → panel sólido → foco → icono → texto dinámico. Foco persistente de contorno papel de 3 px y margen de 4 px, además del texto. Selección por teclado debe conservarse visible. Deshabilitado con etiqueta y acción bloqueada; no depender de gris solamente. Error de guardado dentro de panel carbón con mensaje y acción de reintento definidos por CELULAR, sin ocultarlo detrás del arte.

## Escala, contraste y fallback

Fuentes de referencia 20/25/30 px a 100/125/150 %, encabezados crecen proporcionalmente. Los mockups usan paneles amplios y textos breves; runtime debe permitir ajuste de línea, scroll cuando proceda y alturas flexibles. No usar menor tamaño de letra para acomodar el checkpoint completo. Texto principal papel #f0d8b2 sobre #211b23 o #342b34. Sobre superficies claras usar tinta #211b23. Contrastes medidos en QA; evitar texto directamente sobre ilustración.

Si falta un PNG, conservar toda la UI existente con fondo sólido carbón, textos y controles. Omitir acentos. No condicionar progresión, compilación o confirmaciones a Resources. No hay scripts de integración en este paquete.

## Estados de verdad

Reusar H16 service_locked, service_pending, service_restored, attempt_suspended, attempt_empty, next_objective, return_safe. Reusar journal_locked/journal_new/journal_read H15. Fuente de restauración CampaignGuide.Restored y perfil persistido; lectura del registro no restaura. Retorno sin restaurar conserva return_safe. Intento suspendido depende del guardado válido y de poder reanudarlo. Vivero PendingRestoration, Corazón Blocked. El texto de CampaignGuide/WorldFacts/OperationDirector tiene prioridad sobre estas ilustraciones.

refuge_overview es neutro, sin servicios encendidos. Los tres FX son acentos estáticos que pueden omitirse. Solo sobre una representación de servicio confirmada usar esos acentos como consecuencia; para otros usos ambientales no tienen semántica de restauración. Desactivarlos con reducir destellos. No parpadear, pulsar ni hacer strobes. No contienen animación ni lógica.

## Referencias incluidas

Guias contiene Inicio, Refugio, Retorno y Alfa_Pausa, cada una a 100/125/150 % y gris. Son composiciones estáticas a 1280×720 con los PNG finales; no capturas de Unity. El ejemplo Refugio usa perfil inicial con Fundición disponible y Embalse/Archivo bloqueados. El ejemplo Retorno usa solo Fundición confirmada. Alfa_Pausa representa los tres servicios confirmados y un ejemplo de opciones. Confirmacion_Error muestra dos paneles alternativos para sustitución y error, no acciones implementadas. La copia visible es propuesta de UI, no texto canónico ni sustituto del runtime.

## Integración segura

Cerrar Unity y conservar copia recuperable. Verificar el manifiesto base compartido y auditar ambos incrementales. Este ZIP proviene del exportador oficial. Comparar archivos con MANIFEST_H17_SHA256.tsv (el manifiesto omite su propio contenido por autorreferencia). Todas las adiciones Unity están bajo H17Presentation y su meta raíz. El reporte y dos documentos base de H17_ENCARGO son auxiliares. No sobrescribir estos últimos si ya existen: deben coincidir byte por byte. Si cualquier archivo H17 existe con contenido diferente o hay GUID en conflicto, detener la copia y comparar. No instalar encima de otro proyecto sin verificar la base.

Copiar exclusivamente H17Presentation y su meta. Auditar CELULAR por separado antes de integrarlo. Abrir Unity y comprobar carga de los 17 IDs, importación, fallback, teclado, foco, textos largos, reducción de destellos y estados de guardado reales. Validar portada a 1280×720 y 1920×1080. Compilar y ejecutar Windows corresponde a la integración CELULAR/JAI; este paquete no contiene build.
