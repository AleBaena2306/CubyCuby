# CubyCuby

Incremental de Kovu's Pride: un cubo hinchable con un millón de pulsadores. Unity 6000.2.6f2 (URP), vertical, base 1080×1920.

## Probarlo

1. Abra la carpeta con Unity Hub (6000.2.6f2). La primera vez crea la escena sola; si no, **CUBYCUBY > Setup (escena)**.
2. Ventana Game en vertical (1080×1920) y Play.
3. **CUBYCUBY > Partida**: versión completa, borrar partida, aire × 10 y dejar un tono o un color casi terminado.

Con ratón: clic para pulsar, clic mantenido quieto para repetir, mantener y arrastrar para moverse o girar, y rueda para el zoom. Al llegar al tope de alejar hay que soltar la rueda (o los dedos) y volver a alejar para salir al cubo entero.

## Cifras y textos

`Balanceo/CubyCuby balanceo.xlsx`. Se edita, se guarda y se pulsa Play: Unity lo lee solo. Si hay un error, la consola dice pestaña, fila y columna, y el juego sigue con las cifras anteriores.

## Tutorial y ayudas

La primera vez que hay aire para comprar algo, `Tutorial` funde a negro y explica Sellos, Habilidades y Mejoras. La primera vez que llega para el Cuadrado, lleva a comprarlo. Las frases están en la pestaña Textos (`tour.*`) y los tiempos en Ajustes (Tutorial y Ayudas). Para volver a verlo: **CUBYCUBY > Partida > Borrar partida**.

## Código

- `Assets/CubyCuby/Scripts/Core`: reglas, sin Unity. Ninguna cifra de juego está en el código.
- `Assets/CubyCuby/Scripts`: lo que se ve y se toca. `FaceView` dibuja una cara con tres texturas de un punto por pulsador; `CapsGrid` pone encima los pulsadores en 3D cuando la cámara está cerca; `CameraRig` lleva las dos vistas; `Gestures`, los dedos.
- `Assets/CubyCuby/Resources/Shaders`: `Cara`, `Pulsador` y `Lona`.
- `Tools/Bot`: juega la partida entera con las mismas reglas (`dotnet run -c Release --project Tools/Bot -- 3`, y `demo` para la demo).
- `Tools/*.py`: cifras de fábrica (`datos.py`), Excel (`excel.py`), siluetas (`formas.py`), modelos de Blender (`arte.py`).

## Efectos

`Effects` dibuja los martillos y cada habilidad con juguetes de Blender (`Models/Fx_*`, editables en `Arte/CubyCuby_efectos.blend`) y luces planas (`Shaders/Brillo`). Todo mide lo mismo que aquello que golpea, sea cual sea el zoom. Las reglas avisan de qué ha pasado y dónde (`PowerShot`, `Hammered`). Los modelos se regeneran con `python3 Tools/arte.py efectos`.

`ToneFrame` (shader `Borde`) enciende el borde del tono que toca: el mismo que nombra la barra de arriba. Al terminarlo, viaja al siguiente.

## Versiones

Demo gratuita con el primer color y versión completa de pago, como Lacre. El símbolo `CUBYCUBY_COMPLETO` compila la completa. Precio de la completa: 1,99 €. 

La compra (`Checkout`) es la misma que la de Lacre, y cada build lleva una sola tienda:

- **Portfolio:** clave de licencia de Polar. El precio, el enlace de pago y si está abierta se ponen en `CUBYCUBY_SHOP`, en `wrangler.jsonc` del portfolio; no hace falta recompilar. Con la tienda cerrada, el panel dice «Coming soon».
- **Google Play:** producto de pago único `full_game` (Unity IAP 5.4.4, símbolo `CUBYCUBY_GOOGLE`).
- **itch.io:** enlace a la descarga de pago; se abre con `itchOpen` en `Resources/Shop/shop.json`.
- **CrazyGames y GameDistribution:** sin compra.

El panel (`Offer`) sale al terminar la demo, al tocar una cara de pago, en la mejora que solo trae la completa y en Opciones. Al comprar se abre el resto del cubo sin reiniciar; si se devuelve, vuelve a la demo. Para probar: **CUBYCUBY > Partida > Probar versión completa** y **Olvidar la compra**.
