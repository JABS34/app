# Imagen: qué técnicas usa BERNEOX y cuáles no

El propietario pidió el 28 de diciembre de 2026 que esta lista se tenga presente siempre en juegos y paisajes, usando **solo lo que haga falta** y sin que el juego dé tirones. Aquí está qué se usa, dónde y por qué.

## Tres niveles, y el teléfono manda

| Nivel | Quién lo recibe | Qué lleva |
| --- | --- | --- |
| **Ligera** | Menos de 3 GB de memoria | Colores, luz, sombra, niebla y partículas |
| **Media** | De 3 a 5 GB | Además, grietas y relieve, brillo de cada material, luz que atraviesa hojas y piel, y cáusticas |
| **Completa** | 6 GB o más y ocho núcleos | Además, sombras de borde suave, reflejos y resplandor de lo que brilla |

- El nivel de partida sale de las piezas del teléfono (`Core/Device/PictureLevel.cs`). Lo que hace de verdad tiene la última palabra: si un momento va lento, la imagen se encoge un poco; si sigue lento, baja un nivel, vuelve a su tamaño y **se acuerda** para la próxima vez.
- En **Ajustes → Más opciones → Calidad de imagen** se puede elegir Automática, Ligera o Completa.
- `Shared/PictureLook.cs` es el único sitio que enciende y apaga. Lo barato es un número que leen los sombreadores (`_BerneoxFine`); lo caro es un nivel de calidad aparte, «Mobile Fine».

## La lista entera

| Técnica | ¿Se usa? | Dónde y cómo |
| --- | --- | --- |
| Ruido procedural (un plano se vuelve arena o tierra) | Sí, siempre | Suelo del bosque, terreno de Piano, cielo, niebla y todas las hojas de materiales, pintadas por fórmula en `art/blender/atlas.py`. Desde la media, también un grano muy fino en las páginas planas (Memory, Trivia, ¿Qué prefieres?, misiones, pase, tienda y retos): `Shared/UiGrain.cs`. Es un solo dibujo pequeño que se repite y no cambia la lectura: se midió el contraste |
| Mapa de normales (grietas en las rocas) | Media y completa | `Props_Surface.png` y `Road_Surface.png`, colores rojo y verde |
| Mapa de rugosidad | Media y completa | El azul de las mismas hojas: el metal, el hielo y el asfalto mojado brillan; la tela y la tierra no |
| Oclusión ambiental | Sí | Fija en cada modelo (gratis) y, desde la media, en el fondo de grietas y juntas (el canal alfa) |
| Sombras direccionales suaves | Completa | En las demás, la sombra tiene el borde nítido, que cuesta la mitad |
| Luz que rebota (iluminación global) | Aproximada | Tres colores de ambiente que cambian con la hora. La de verdad no cabe en un teléfono a 60 imágenes por segundo |
| Dispersión subsuperficial | Media y completa | Hojas, orejas y piel a contraluz |
| Luz de borde Fresnel | Sí | En personajes y zombis; desde la media, el borde toma el color del sol o de la luna |
| Reflejo planar | Completa | `Shared/PlanarMirror.cs`: una segunda cámara pequeña, solo cerca del agua: la laguna del bosque y el mar de Piano |
| Cáusticas del agua | Media y completa | En la orilla de la laguna y en el fondo del arrecife de Piano |
| Niebla volumétrica | Aproximada, siempre | Niebla con altura que se mueve con el viento y se enciende hacia el sol. La de rayos de verdad cuesta cinco veces más |
| Resplandor emisivo (bloom) | Completa | Solo lo que pasa de blanco: faroles, ojos, neones |
| Tonos ACES | Sí, siempre | La curva de cine, sin aplastar la oscuridad, que es donde vive el bosque |
| Destello al disparar | Sí | No hay armas de fuego. Lo llevan los rayos y las explosiones: alumbran el suelo y los árboles un instante, como mucho dos veces por segundo |
| Marcas de impacto | Sí | 24 que se reutilizan |
| Objetos que se rompen | Sí | Trozos que saltan, sin física cara |
| Partículas | Sí | Con un límite por escena |
| Trazadoras y estelas | Sí | El arco de luz de cada golpe, el rayo que salta y las luces que pasan por los bordes del camino de Piano |
| Retroceso y temblor de cámara | Sí | Se apagan con «Movimiento reducido» |
| Profundidad de campo | No en la partida | Emborronar el fondo escondería a los zombis que llegan, y obliga a dibujar la imagen dos veces |
| Desenfoque de movimiento | No | Marea, y a 60 imágenes por segundo no hace falta. En Piano la velocidad se ve con estelas |

## Cómo se comprueba

- `dotnet test tools/core-tests`: qué recibe cada teléfono y cómo baja de nivel.
- `tools/playtest -- imagen 1`: los tres niveles junto a la laguna, el espejo que se apaga lejos del agua y un teléfono que no puede.
- `python tools/shaders/check.py`: los sombreadores, leídos por un compilador de verdad.
- `PLAYTEST_PHONE=fine` o `plain` hace que cualquier sesión se juegue con un teléfono bueno o flojo.

**Sin comprobar:** cuánto tarda cada nivel en un teléfono real. Los límites de memoria de la tabla son una estimación.
