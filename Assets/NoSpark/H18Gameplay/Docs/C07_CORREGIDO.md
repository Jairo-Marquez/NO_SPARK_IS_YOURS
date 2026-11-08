> ANTECEDENTE C07 anterior al final delegado. Las 64 variantes de Vivero descritas aquí permanecen; la revisión actual añade ocho de Corazón: 72/72 y 68 claves únicas. Ver DECISIONES_H18_FINAL.md y el informe actual.

# C07 — ubicaciones corregidas, aceptación Unity pendiente

Fecha: 2026-11-07 (America/La_Paz). Referencia: informe de dirección recibido en esta conversación.

Antes: 24/64 variantes con menos de dos fuelles (20 con cero y cuatro con uno). Ahora: 64/64 variantes con exactamente dos; cero déficits y cero conflictos en el modelo estático. No se suprimieron filas, ramas ni guardianes. Los guardianes comparten perfil entre ramas: hay 60 claves únicas de perfil/trazado que cubren los 64 casos.

BellowsLayouts.cs contiene ubicaciones fijas para los perfiles existentes. Se ajustaron orígenes y orientación de los aparatos dentro de la geometría disponible, cerca de los conductores heredados. No hay generación aleatoria de salas ni cambios de escena, coberturas, objetivos o perfiles. El único script heredado que cambia en esta corrección C07 es StageASession.cs, que ya está autorizado.

Cada corredor conserva 40 × 110 px. El diagnóstico comprueba los datos C# que carga el juego, no vuelve a generar posiciones al verificar. Exige separación de 0,1 unidades de muros/coberturas, 1,3 de entrada/salida/relé/interacciones/depósito y separación entre los dos corredores. El modelo BFS evita AMBOS corredores completos, añade margen de jugador de 0,36 y comprueba todos los objetivos. Se conserva el barrido de colisión del empuje, sin daño ambiental, aviso 0,8 s, primer aviso tras 1,5 s, período 5 s y desfase de 2,5 s. No cambia el límite compartido de dos peligros activos.

Se añadieron 64 casos parametrizados y una comprobación de cobertura. Cada caso carga el perfil y objetivo originales, resuelve el plan real y prepara comprobaciones Physics2D contra colliders temporales basados en esas coberturas. Son pruebas ESCRITAS, todavía NOT_RUN. Total del lote: 96 casos EditMode y seis UnityTests, 102 escritos y cero ejecutados. Los 37 casos anteriores se conservan.

Las comprobaciones ejecutadas son Python/modelo y parser de sintaxis. No son una ejecución de C#, importación Unity, combate manual ni prueba Physics2D. El helper conserva la conducta basada en conductores de otras operaciones no incluidas en las 64 variantes de Abrir el Vivero; esas expediciones posteriores al desbloqueo siguen pendientes de QA.

Cues de fuelles: vivero_support_warn al entrar realmente en aviso y vivero_support_activate al activar el pulso, conectados mediante un callback del módulo nuevo para evitar dependencia Core → H18Signals. No se emiten desde OnGUI ni desde dibujo de interfaz. IDs contrastados con el catálogo; reproducción real NOT_RUN.

Bloqueos externos: Unity 6000.5.5f1/compilador/Pipeline no disponibles en este entorno; ZIP LAPTOP citado no adjunto ni localizado entre ZIP accesibles. No se integraron ni copiaron archivos LAPTOP. Corazón/Quietud siguen bloqueados por diseño. No se solicita nuevo permiso para los 16 scripts ya autorizados.
