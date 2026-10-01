# Comprobación final dentro del visor

Las pruebas de escritorio y la compilación verifican código, escena e interacciones. Estas comprobaciones requieren el Quest físico:

- Instalar y abrir el APK; comprobar vista estereoscópica y altura al estar de pie.
- Verificar que ambos mandos se siguen correctamente, stick izquierdo mueve, stick derecho gira y teletransporta, gatillo activa y B abre el menú.
- Subir y bajar caminando las escaleras de ambas casas y comprobar barandas de las terrazas superiores.
- Caminar desde ambas fachadas a sala, cocina, dormitorios, baño, lavandería y patios; abrir puertas con grip.
- Cambiar amanecer/día/anochecer; activar lluvia y música de forma independiente.
- Encender un TV y probar los demás; comprobar reproducción H.264 y render a textura.
- Revisar el espejo, especialmente su representación monoscópica en cada ojo.
- Recorrer la fuente y la pérgola durante varios minutos, comprobando confort y estabilidad de frames. La escena solicita 72 FPS, pero no se ha medido esa frecuencia en Quest.
- Ajustar volumen del visor y volumen global de música si la sala de presentación lo requiere.

El proyecto incluye cámaras secundarias con resolución y frecuencia reducidas, lluvia limitada a exteriores y renderizado sin postprocesado. Si el modelo concreto de Quest no mantiene el rendimiento deseado, el primer ajuste es desactivar los componentes `LiveView` de espejos/monitor y bajar la escala de render del asset `QuestPipeline`.
