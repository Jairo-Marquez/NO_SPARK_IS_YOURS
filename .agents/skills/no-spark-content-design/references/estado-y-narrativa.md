# Estado, narrativa y aceptación

Usar cuatro columnas independientes: implementación comprobada (ruta/fecha), diseño candidato (GDD/hipótesis), aprobación explícita (orden y límites), validación pendiente (método/persona). Un diseño aprobado puede seguir sin implementar; una implementación puede seguir sin aprobación artística.

Restauración: condición previa → trabajo temporal/cancelable → confirmación por autoridad → persistencia → presentación reconstruible. GameSession/ISnapshotRepository conservan escritura/commit; no crear otro almacén de hitos. Modelar IDs estables y repetición idempotente: confirmar dos veces no paga/desbloquea dos veces. Falla de escritura no debe mostrarse como servicio confirmado. Ensayos documentales no prueban persistencia real.

Narrativa por consecuencia visible del estado: servicio, ruta, reacción textual o material coherente al regresar/cargar. No multiplicar campaña/ramas ni convertir opciones del GDD en sistema obligatorio. Separar texto visible de ID técnico; evitar fixture/rutas/flags de depuración en interfaz normal.

Objetivo aceptable: jugador identifica qué puede hacer, qué cambió y por dónde volver. Evaluar sin audio, sin distinción de color y con movimiento reducido; legibilidad de texto y controles requiere revisión humana. No afirmar accesibilidad certificada por una lista documental.

Entrega: ficha, grafo de dependencias, tabla antes/después, casos cancelar/repetir/reingresar y límites. Python/JSON bastan para consistencia de referencias; Ink/Yarn, localización o editores de niveles son candidatos solo si aparece una carencia concreta.
