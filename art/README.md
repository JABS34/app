# Arte de BERNEOX

Los modelos, texturas, iconos y sonidos son originales y se generan con los programas de esta carpeta. Las únicas piezas externas son las tipografías Barlow Semi Condensed y Londrina Solid, con licencia SIL Open Font License; sus textos están en `BERNEOXGame/Assets/Resources/BERNEOX/Fonts/`.

## Fuentes

| Archivo | Contenido |
| --- | --- |
| `blender/atlas.py` | Textura compartida, brillo y grano del suelo |
| `blender/shapes.py` | Piezas básicas de modelado |
| `blender/nature.py` | Árboles, arbustos, hierba, rocas y plantas |
| `blender/structures.py` | Las 17 estructuras del bosque, los objetos del campamento y los rincones del inicio (`Hub_`) |
| `blender/animals.py` | Ciervo, zorro, conejo, cuervo y búho |
| `blender/props.py` | Objetos, refugio y banco |
| `blender/characters.py` | Superviviente, zombis, jefe, esqueletos y animaciones |
| `blender/build.py` | Exportación a Unity |
| `icons/build_icons.js` | Símbolos de la interfaz |
| `icon/build_icon.js` | Icono de la aplicación: fondo y figura para Android, y las versiones redonda y simple |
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
node art/icon/build_icon.js
```

Los sonidos necesitan Python con numpy. `check` mide además volumen, cortes y uniones:

```bash
python art/audio/build_audio.py check
```

Los archivos llegan a `BERNEOXGame/Assets/Resources/BERNEOX/`, y el icono de la aplicación a `BERNEOXGame/Assets/Art/Icon/`. Al volver a Unity se importan solos con las reglas de `Assets/Editor/BerneoxAssetImport.cs`.

## Convenciones

- Una unidad es un metro y el origen está en el suelo.
- Los modelos comparten la textura del atlas y los materiales `Props`, `Leaves` (se mueve con el viento) y `Body` (personajes). El suelo, el agua, el cielo y las partículas tienen el suyo.
- Los sombreadores están en `Assets/Shaders/`. `tools/shaders/check.py` busca errores de escritura; solo Unity los compila de verdad.
- Los árboles llevan dos niveles de detalle, `_LOD0` y `_LOD1`.
- Los personajes comparten nombres de huesos; las armas se sujetan en `Grip`.
- Los sonidos llevan un número al final. Con varios números, el juego elige uno al azar.
- El juego busca los modelos por nombre. Si falta uno, usa una versión sencilla.
