# Entre Patios — experiencia residencial VR

Proyecto Unity 6000.5.8f1 para Meta Quest independiente (Android ARM64 / OpenXR). Dos casas de **dos pisos**, con escaleras exteriores del prototipo, fachadas orientadas en sentidos opuestos y patios hacia una plaza compartida con fuente, vegetación y pérgola.

## Abrir y jugar

1. Abrir esta carpeta desde Unity Hub con Unity **6000.5.8f1**.
2. Abrir `Assets/CasaPatio/EntrePatios.unity`.
3. Usar Play para revisar con teclado y ratón, o instalar el APK de `Builds/Quest/EntrePatios.apk` en Quest.
4. En el visor, entrar desde Biblioteca → Orígenes desconocidos → **Entre Patios**.

También queda un ejecutable para Linux en `Builds/Linux/Jugar.sh`, que abre la misma experiencia con teclado y ratón.

La escena original `Assets/Scenes/SampleScene.unity` se conserva. La escena EntrePatios es la entrada del build.

## Controles

| Acción | Quest | PC / editor (prueba) |
|---|---|---|
| Caminar | Movimiento físico del usuario; sticks desactivados | WASD |
| Mirar | Movimiento físico del visor | Clic derecho captura ratón; Escape lo libera |
| Usar objeto o botón | Gatillo derecho | E o clic izquierdo |
| Jalar puerta o persiana | Grip derecho y mover la mano | G y mover la vista/jugador |
| Abrir/cerrar menú de clima | **A** | Tab |
| Salir de la vista dron | **B** | Escape |

No hay teletransporte, giro por stick ni desplazamiento por stick en Quest. Se eliminó el botón que saltaba entre estaciones. WASD se conserva únicamente para probar el proyecto sin visor en el escritorio. El recorrido automático del dron es un modo de presentación independiente; B devuelve al punto desde el que se activó.

Al acercarse a un objeto visible aparecen etiquetas pequeñas: **Acariciar**, **Jalar persiana**, **Abrir / Jalar**, **Cambiar intensidad**, **Reproducir TV**, etc. Las etiquetas se ocultan detrás de paredes y no se dibujan en los espejos. En Quest el rayo de selección aparece solo al apuntar a un objeto interactivo; el escritorio no dibuja un rayo desde el interior de la cámara.

## Espacios y mobiliario

La planta del prototipo se amplía **×1,7 en horizontal** (cada piso mide 12,4 × 15,6 m); la altura de entrepiso (3 m) y las contrahuellas de la escalera se mantienen. Cada nivel de ambas casas tiene:

- **Sala**: sofá de tres plazas frente al TV de pared y su mueble, mesa de centro, sillón, lámpara de arco, alfombra, planta y arte. Queda un paso libre de 1,5 m desde la entrada hasta la cocina.
- **Comedor** para seis con lámpara colgante de globos.
- **Cocina en L con isla**: columna de refrigeradora integrada (abre), placa de inducción con campana y horno, fregadero bajo la ventana, alacenas, isla de cuarzo con tres banquetas y licuadora. Pasillos de trabajo de 1,1 m.
- **Baño de 2,2 × 3,65 m**: mueble de lavamanos con lavamanos sobre cubierta y grifo, espejo con reflejo, inodoro, ducha de obra con mampara de vidrio, regadera y desagüe lineal, toallero.
- **Dormitorio principal**: cama queen contra el muro sin ventana, mesitas y lámparas, banca al pie, clóset de 3,7 m empotrado, escritorio junto a la ventana, TV frente a la cama, sillón de lectura. La ventana queda libre.
- **Dormitorio secundario**: cama, mesitas, ropero corredizo, escritorio con silla y TV; la ventana hacia la terraza queda libre.
- **Lavandería** con lavadora y secadora bajo encimera y repisas (en planta baja es un patio techado abierto, como en el prototipo).
- **Terraza** con mesa y sillas de exterior y plantas; en la planta alta, también un sillón lounge.

Los muebles son modelos reales de catálogo a tamaño real (camas de 2,11 m, mesas y escritorios de 76 cm, encimeras de 90 cm). La planta baja añade patio privado, tendedero y mascota; cada fachada tiene dos plazas de parqueo y un vehículo. El jardín central tiene fuente con partículas y sonido grabado, jardineras, banca, pérgola con dos sillones lounge, mesa y planta, faroles y una cámara exterior con monitor.

## Interacciones

- Menú inmersivo con A: amanecer, día, anochecer y noche; lluvia, música y vista dron. El reloj continúa avanzando.
- Puertas de entrada, dormitorios, baño, lavandería y refrigeradora con pivote animado. Grip permite jalarlas; gatillo alterna apertura.
- Persianas plegables: gatillo alterna; grip permite tirar del control. Los controles están dentro del vano, también en la lavandería superior.
- Interruptores: intensidad 100, 75, 50, 25 y 0 %.
- Televisores: reproducir o pausar `Contexto/Musica/tvVideo.mp4`, con audio espacial. Quest utiliza una copia idéntica del MP4 y Linux una conversión WebM del mismo video. Un solo decodificador alimenta las pantallas.
- Licuadora y lavadora: animación de funcionamiento.
- Mochi, Rukia, Max y Canela: caricias y animación; volumen de los sonidos al 30 %.
- Fuente con sonido grabado y audible solo cerca de la plaza; música por ambiente; lluvia exterior que inicia apagada, entra y sale con fundido y suena amortiguada bajo techo.
- Espejos con cámaras a textura de resolución reducida, excluyendo punteros, menús y etiquetas.
- Botones **aura farming** en los autos: música, cielo morado y una ráfaga de confeti. Pulsar cualquiera otra vez detiene el modo y restaura el ambiente.
- Cielo atmosférico con gradientes, nubes suaves animadas, sol, luna y estrellas. Iluminación adicional por píxel en Forward+, vidrio sin sombras opacas y sombras suaves cercanas. El estado e intensidad de cada circuito persisten al salir de la habitación; la luz interior sigue visible desde fuera. Flores separadas, plantadas y escaladas por su altura.

## Compilar de nuevo

Menú de Unity **Entre Patios → 3. Compilar APK Quest**. Requiere los módulos Android Build Support, SDK/NDK y OpenJDK instalados con Unity Hub. Se configura ARM64, IL2CPP, OpenXR, Vulkan y paquete `com.proyectovr.entrepatios`.

Comando desde la raíz del proyecto (ajustar la ruta del editor en otro equipo):

```bash
/home/taqui/Unity/Hub/Editor/6000.5.8f1/Editor/Unity -batchmode -nographics -quit -projectPath "$PWD" -buildTarget Android -executeMethod BuildCasaPatio.BuildAndroid -logFile Logs/android-build.log
```

Para instalar con depuración USB ya habilitada y autorizada en el visor:

```bash
adb install -r Builds/Quest/EntrePatios.apk
```

El APK se firma para desarrollo local. No se ha publicado en ninguna tienda.

## Edición y reproducción del escenario

Todos los objetos quedan guardados en la escena y se pueden editar con las herramientas normales de Unity. `BuildCasaPatio.cs` contiene la construcción reproducible y los métodos de compilación. **Generar experiencia** reconstruye la escena EntrePatios y reemplaza sus modificaciones manuales: guardar una copia de la escena antes de regenerar si se ha editado a mano.

`Tools/export_two_storeys.py` extrae la geometría completa del prototipo de Blender: muros, ambos pisos, cielos, cubierta inclinada, escalera y barandas. `BuildCasaPatio.cs` la amplía ×1,7 en planta (constante `S`). Los vanos agrandados de las puertas se completan con muro para dejar hojas de 0,85–1,0 m; el muro entre lavandería y terraza se reconstruye con una puerta en cada piso; el descanso inferior de la escalera se eleva 13 cm porque la primera contrahuella del prototipo mide 29 cm. Los archivos originales en `Contexto` permanecen intactos.

### Muebles y audio

Los muebles se regeneran con Blender 4.x desde la raíz del proyecto:

```bash
python3 Tools/fetch_furniture.py                         # descarga el catálogo Tools/modern_furniture.json a Downloads/
blender -b --python Tools/convert_furniture.py           # une, reduce polígonos y exporta FBX + manifest.json
blender -b --python Tools/model_fixtures.py              # inodoro, lavamanos, fregadero, grifos, lavadora, licuadora
python3 Tools/prepare_audio.py                           # bucles de lluvia y fuente (requiere ffmpeg y numpy)
```

Los resultados quedan en `Assets/CasaPatio/Art/Modern` y `Assets/CasaPatio/Audio`. El generador crea los materiales URP a partir de `manifest.json`.

## Verificación

- `Documentation/scene-validation.txt`: referencias, componentes y suelo en estaciones.
- `Documentation/navigation-audit.txt`: circulación desde la entrada hasta las estaciones de ambas plantas, con puertas abiertas y cápsula de radio 23 cm.
- `Documentation/RuntimeQA/smoke-test.txt`: prueba automatizada del ejecutable de PC, incluidas subida y bajada de ambas escaleras con el controlador físico del jugador.
- `Documentation/human-scale.txt`: alturas y largos de muebles, hojas de puerta y medidas del baño.
- `Documentation/Previews`: capturas de Unity de cada ambiente y plantas cenitales (`15-planta-baja`, `16-planta-alta`).
- `Documentation/interaction-audit.txt`: controles, ayudas, cámaras, iluminación, video, volumen y flores.
- `Documentation/android-build.txt`: resultado del build Android.

La validación de confort, seguimiento, controles físicos, reflejos estereoscópicos y rendimiento sostenido debe completarse en un Quest real. El objetivo de 72 Hz es una configuración, no una medición en hardware.

## Créditos

Ver `Documentation/ASSETS.md`. Se utilizan recursos gratuitos y recursos aportados en `Contexto`; no se efectuaron compras.
