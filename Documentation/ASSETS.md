# Recursos y procedencia

| Recurso | Autor / fuente | Condiciones registradas |
|---|---|---|
| Estructura completa de dos pisos, cubierta y escaleras | `Contexto/Prototipo proyecto.blend`, aportado por el usuario | Uso académico indicado por el documento del proyecto. Original sin modificar. |
| Mobiliario de catálogo (camas, sofás, sillas, mesas, roperos, escritorios, lámparas, alfombras, arte, banquetas, espejo, bancas) | Amazon Berkeley Objects, https://amazon-berkeley-objects.s3.amazonaws.com/index.html — Crédito: **Amazon.com** | Creative Commons CC BY-NC 4.0: uso no comercial con atribución. Modelos reducidos en polígonos para Quest; lista exacta de identificadores en `Tools/modern_furniture.json`. |
| Sillones lounge y mesa de la pérgola, juego de terraza, plantas en maceta | Poly Haven, https://polyhaven.com (mid_century_lounge_chair, modern_coffee_table_01, outdoor_table_chair_set_01, potted_plant_02, potted_plant_04) | Creative Commons CC0. |
| Flores, arbustos, seto, helechos y pasto del jardín | Quaternius vía Poly Pizza, https://poly.pizza/u/Quaternius (Flower Single, Flower Group, Bush, Bush with Flowers, Bush with Berries, Hedge, Fern, Grass, Tall Grass, Plant) | Creative Commons CC0. Lista de identificadores en `Tools/modern_furniture.json`. |
| Steve (baile de aura farming) | "Minecraft - Steve" de Vincent Yanez, https://sketchfab.com/3d-models/minecraft-steve-cb228dcc137042cc9a3dc588758cc6e9 | Creative Commons CC BY 4.0, crédito al autor. Separado en partes por `Tools/convert_steve.py`. |
| Nubes estilo Minecraft y cielo | Generados por `BuildCasaPatio.cs` y `Shaders/Atmosphere.shader` | Creación propia. |
| Inodoro, lavamanos, fregadero, grifos, lavadora, licuadora, cocina e isla, ducha | Modelado propio (`Tools/model_fixtures.py` y `BuildCasaPatio.cs`) | Sin restricciones. |
| Sonido de lluvia | "Rain on leaves (Gravity Sound)", Wikimedia Commons, https://commons.wikimedia.org/wiki/File:Rain_on_leaves_(Gravity_Sound).wav | Creative Commons CC BY 4.0, autor Gravity Sound. Recortado, filtrado y convertido en bucle. |
| Sonido de fuente | "Fountain in toulouse", Wikimedia Commons, https://commons.wikimedia.org/wiki/File:Fountain_in_toulouse.ogg | Dominio público. Recortado y convertido en bucle. |
| Árboles, arbustos y flores | Kenney, https://kenney.nl/assets/nature-kit | Creative Commons CC0. Licencia incluida en `Assets/CasaPatio/Art/Nature/LICENSE.txt`. |
| Vehículos | Kenney, https://kenney.nl/assets/car-kit | Creative Commons CC0. Licencia incluida en `Assets/CasaPatio/Art/Cars/LICENSE.txt`. |
| Música amanecer, día y anochecer | `Contexto/Musica`, aportada por el usuario | El archivo de origen no adjunta licencias individuales; se conserva esa procedencia sin atribuirle CC0. |
| Madera y césped | Texturas existentes `Assets/textures/Wood095_1K-JPG` y `Assets/textures/grass` | Recursos presentes en el proyecto recibido; no se adquirieron nuevos recursos. |
| Puertas, marcos, persianas, fuente, pérgola, mascotas y UI | Modelado y código creados en esta tarea | Sin recursos de pago. |
| Video de los televisores, aura farming y sonidos de mascotas | `Contexto/Musica/tvVideo.mp4`, `auraFarmer.mp3`, `dogbark.mp3` y audios de gato, aportados por el usuario | Se conserva su procedencia. MP4 idéntico en Quest y conversión WebM del video en Linux. |
| Tipografía de escena | Fuente LegacyRuntime de Unity | Recurso integrado del motor. |


Se incorporan los FBX necesarios, con materiales adaptados a URP. Los muebles conservan sus medidas reales de catálogo. El kit de muebles de Kenney ya no se usa; los vehículos y la vegetación siguen siendo de Kenney. Las descargas originales se conservan en `Downloads`, fuera del control de versiones.

**Licencia no comercial:** por los modelos de Amazon Berkeley Objects, el proyecto solo puede distribuirse con fines académicos y no comerciales, con el crédito "Amazon.com".

El cielo atmosférico y el confeti se generan mediante shaders y partículas del proyecto, sin servicios de pago. La carpeta de recursos del contexto se llama `Contexto/assets` (corrección de `assests`).
