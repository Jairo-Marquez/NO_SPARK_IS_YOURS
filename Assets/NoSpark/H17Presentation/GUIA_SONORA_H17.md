# H17 · Atmósfera viva

Biblioteca opcional de 25 WAV originales: ocho ambientes cíclicos y diecisiete señales. No incluye música narrativa, voz, muestras ni sonidos extraídos. La identidad usa aire filtrado, cerámica inarmónica, cobre, agua y fricción de papel. Recetas y semillas en AudioSource/sintetizar_h17.py. Python 3 y numpy son herramientas de generación fuera de Unity; no son dependencias del juego. Ejecutar la receta con --out hacia una carpeta temporal; comparar SHA-256 con catálogo usando la misma versión de numpy. La generación fue ejecutada y validada, no escuchada en este entorno.

## Materialidad

Portada: aire medio-grave con resonancias espaciadas, incertidumbre sin melodía. Refugio: roce amortiguado y aire más íntimo, sin pulsos de amenaza. Fundición: parciales inarmónicos espaciados, evocando piezas cerámicas y conductos térmicos. Embalse: banda acuosa amplia, modulación de flujo y resonancias de presión. Archivo: fricción más seca y pequeños mecanismos de cola breve. Las capas de refugio son variaciones materiales discretas con fuentes espectrales y patrones propios, no copias renombradas de las cinco bases. Ningún ambiente implica restauración del sector.

Las señales usan ritmo y materiales diferentes. Confirmar asciende en dos contactos claros; error desciende con rugosidad. Guardar correctamente combina cierre seco y resonancia; fallo de guardado usa tres contactos graves interrumpidos. Foco es un único contacto corto de bajo nivel. Retorno seguro es doméstico, restauración tiene una secuencia material más amplia y retorno sin restaurar desciende amortiguado. El límite de alfa usa cierre abierto sin fanfarria. Estas intenciones requieren escucha y ajuste perceptual por el integrador; el QA mide diferencias de señal, no reconocimiento humano.

## Mezcla propuesta, aún no implementada

Buses master, ambience y ui, con silencio total disponible y controles independientes. Valores de catálogo son punto de partida en dB adicionales respecto al WAV ya nivelado. Master a 0 dB, base de ambiente -6 dB, cada capa -9 dB, señales -3 dB. Conservar al menos 6 dB de margen en la mezcla final. Tres capas simultáneas deben sumar con moderación; no normalizar cada clip al máximo al importarlo. PCM sin compresión para evitar alteraciones del empalme. Mezcla y loudness percibido siguen pendientes en altavoces y auriculares reales.

Crossfade de ambientes 1,5–3 s, capas 2–4 s, ataque de UI ya contenido en WAV. Una sola base de distrito a la vez, amb_refuge solo en refugio. Al pausar bajar ambiente 6 dB en 0,25 s, manteniendo señales de navegación si se desea. Al salir liberar fuentes. Usar relojes de audio estables para loops; no reiniciar cada frame. AudioImporter no contiene loop: la futura AudioSource debe repetir solo los ocho clips catalogados loop=true. No se han creado AudioSources, mixers ni cambios de escena.

Prioridad: error de guardado → aviso importante → resultado confirmado → navegación. Evitar que eventos secundarios tapen alertas de combate. No utilizar sonidos ambientales como nuevas alertas de daño. Como propuesta, un foco cada 80 ms como máximo y una sola instancia de foco; no encolar ráfagas. Confirmación/error no se pisan; dar prioridad al error. Agrupar múltiples guardados por una acción de usuario para no sonar repetidamente. UI 2D; mono evita sumar espacialidad artificial en interfaz.

## Silencio y estímulos

Todos los eventos mantienen texto y símbolo visual. Fallar Resources.Load<AudioClip> equivale a silencio; no bloquea acción ni guardado. Mute completo debe silenciar también capas y señales, conservando feedback visual. Reducción de estímulos puede omitir capas y bajar ambiente, sin eliminar mensajes críticos. No hay parpadeos ni nuevos estímulos visuales en esta fase.

## Instalación acumulada

Esta entrega sustituye la primera entrega LAPTOP en la futura integración: incluye Fase A intacta y Fase B nueva. No instalar ambos incrementales por separado. Auditar con Unity cerrado, en copia del proyecto. Verificar manifiestos, base y GUID. Copiar solo recursos H17 autorizados; ante archivo diferente detener copia. Si Fase A ya fue copiada, comprobar identidad byte por byte y conservarla; añadir únicamente archivos B. El reporte raíz actualizado es la única sustitución autorizada. Los documentos H17_ENCARGO del exportador son evidencia y deben coincidir con los existentes.

El manifiesto antiguo MANIFEST_H17_SHA256.tsv se conserva intacto como registro histórico de A. Su hash del reporte raíz corresponde al reporte A, que esta fase actualiza expresamente. MANIFEST_AUDIO_H17.tsv identifica el delta B y el reporte acumulado actuales; no reinterpretar el histórico como manifiesto acumulado. No se modifica el catálogo visual ni sus rutas.

Importar Unity 6000.5.5f1 y probar las 25 cargas Resources.Load<AudioClip>("NoSpark/H17Presentation/Audio/"+id). Confirmar AudioImporter PCM 16 bit, preserve sample rate, mono, normalize=false, preload. Crear integración opcional solo tras auditar CELULAR. No implementarla por scripts de generación. Revisar eventos reales con guardado fallido, carga desde backup, checkpoint repetido, restauración nueva y retorno vacío. Hacer escucha de cada clip, loops tres veces, mute y mezcla en equipo real antes de dar por aceptada la capa sonora.
