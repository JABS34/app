# Arte de BERNEOX

Los modelos, texturas, iconos y sonidos son originales y se generan con los programas de esta carpeta. El logo es del propietario: `logo/storyboard.png` es su dibujo y el resto se hizo a partir de él.

Las únicas piezas externas son tres tipografías con licencia SIL Open Font License. Barlow Semi Condensed y Londrina Solid viajan en la aplicación, y sus textos están en `BERNEOXGame/Assets/Resources/BERNEOX/Fonts/`. Nunito Black solo se usa al dibujar la palabra del logo; su licencia está en `logo/Nunito-OFL.txt`. La G de colores del botón de entrada es de Google y sigue sus normas de marca.

## Fuentes

| Archivo | Contenido |
| --- | --- |
| `blender/atlas.py` | Textura compartida, y las hojas de relieve, brillo y sombra de los rincones (`Props_Surface.png`, `Road_Surface.png`) |
| `blender/shapes.py` | Piezas básicas de modelado |
| `blender/nature.py` | Árboles, arbustos, hierba, rocas y plantas |
| `blender/structures.py` | Las 17 estructuras del bosque, los objetos del campamento y las tirolesas (`Zip_`) |
| `blender/omens.py` | Lo que da miedo: figuras de palos, cráneos, tumbas, velas, el columpio y el Acechador |
| `blender/hands.py` | Las manos, las mangas, el arco y la flecha de la primera persona (`Hands_`) |
| `blender/road.py` | El camino de Piano (`Road_`): las piezas de los ocho paisajes, las de paso entre uno y el siguiente (`Road_CityForest`…), los banderines del récord y su lámina de colores |
| `blender/hub.py` | Los rincones del inicio (`Hub_`): hoguera, piano y sus teclas, piedras, libros y puertas, y el búho con gafas |
| `blender/animals.py` | Ciervo, zorro, conejo, cuervo y búho |
| `blender/props.py` | Objetos, refugio y banco |
| `blender/characters.py` | Superviviente, las 14 clases de zombi, sus esqueletos y animaciones, y el barro del escupidor (`Mud_`) |
| `blender/moves.py` | Las 65 animaciones del superviviente. Se dice dónde van manos, pies y cadera, y el programa dobla los brazos y las piernas |
| `blender/build.py` | Exportación a Unity |
| `icons/build_icons.js` | Símbolos de la interfaz, con capas transparentes |
| `icons/build_hud.js` | Botones, joystick y mapa de Zombie Survival (`hud_`) |
| `icons/build_pictures.js` | Dibujos a color de los juegos y las tarjetas (`pic_`) |
| `logo/build_logo.js` | Logo del propietario redibujado por piezas desde `logo/storyboard.png`, su palabra, los rayos y el icono de la aplicación |
| `audio/build_audio.py` | Efectos, músicas y ambiente, sintetizados sin grabaciones |

## Exportar

Con Blender 5:

```bash
blender -b -P art/blender/build.py
```

Los símbolos necesitan Node.js y Playwright con Chromium:

```bash
node art/icons/build_icons.js
```

```bash
node art/icons/build_pictures.js
```

```bash
node art/icons/build_hud.js
```

```bash
node art/logo/build_logo.js
```

Los sonidos necesitan Python con numpy. `check` mide además volumen, cortes y uniones:

```bash
python art/audio/build_audio.py check
```

Los archivos llegan a `BERNEOXGame/Assets/Resources/BERNEOX/`, y el icono de la aplicación a `BERNEOXGame/Assets/Art/Icon/`. Al volver a Unity se importan solos con las reglas de `Assets/Editor/BerneoxAssetImport.cs`.

## Convenciones

- Una unidad es un metro y el origen está en el suelo.
- Los modelos comparten la textura del atlas y los materiales `Props`, `Leaves` (se mueve con el viento) y `Body` (personajes). El suelo del bosque, el terreno de Piano (`Land`), el agua, el cielo y las partículas tienen el suyo.
- Los sombreadores están en `Assets/Shaders/`. `tools/shaders/check.py` busca errores de escritura; solo Unity los compila de verdad.
- Los árboles llevan dos niveles de detalle, `_LOD0` y `_LOD1`.
- Los zombis llevan dos pieles sobre el mismo esqueleto, con esos mismos nombres. La sencilla sale del mismo dibujo (`Builder(low=True)`): sin las piezas más pequeñas y con menos lados.
- Los personajes comparten nombres de huesos; las armas se sujetan en `Grip`.
- Los zombis que se desarman tienen sus piezas sueltas en `Parts_`, con los mismos nombres de hueso.
- Los sonidos llevan un número al final. Con varios números, el juego elige uno al azar.
- El juego busca los modelos por nombre. Si falta uno, usa una versión sencilla.
