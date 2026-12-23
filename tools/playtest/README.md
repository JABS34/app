# Partidas simuladas

Carga las escenas y los scripts reales de BERNEOX sobre un sustituto pequeño de Unity y juega con dedos simulados. Sirve para encontrar fallos de lógica e interfaz sin abrir el Editor. **No sustituye a Unity ni a un teléfono**: la física es aproximada, y no comprueba sombreadores, importación ni rendimiento.

```bash
dotnet run -c Release --project tools/playtest -- run 1
```

| Sesión | Qué hace |
| --- | --- |
| `catalog` | La apertura, los cinco rincones deslizando el dedo, el reto, las medallas, los ajustes y las pantallas cortas y de tableta |
| `entries` | La entrada como invitado y la transición de cada juego |
| `damage` | Datos guardados dañados, poca memoria y una página que nadie toca |
| `run` | Una visita completa, del catálogo a la derrota y vuelta |
| `cases` | Situaciones que fallaron una vez |
| `zombies` | Se encuentra con cada clase de zombi y comprueba lo que hace |
| `limbs` | Zombis que pierden brazos, cabeza o piernas |
| `reflex` | Dos partidas de Reflex, con pausas, fallos y récords |
| `memory` | Los seis primeros niveles de Memory, con pausa y tiempo agotado, y uno sin límite |
| `trivia` | Tres partidas de Trivia y otra con los textos más largos y letra grande |
| `choices` | Siete rondas de ¿Qué prefieres?, un tema completo y los textos más largos con letra grande |
| `tour` | Visita los 17 lugares del bosque, las horas del día y al jefe, y guarda una imagen de cada uno |
| `soak` | Una partida larga, con el resultado de cada horda |
| `inspect` | Objetos en el aire y cantidad de objetos a la vista |

El número es la semilla. En `catalog`, `reflex`, `memory`, `trivia` y `choices`, las semillas pares usan una pantalla corta y el tema claro. Un tercer parámetro indica una carpeta donde guardar imágenes: `view.py` dibuja la escena con Blender y `shots.js` compone la interfaz y busca textos cortados o controles solapados.

`view.py` necesita el módulo `bpy` de Blender y repite las fórmulas de los sombreadores, así que la imagen es aproximada. Se ajusta con variables:

| Variable | Qué cambia |
| --- | --- |
| `VIEW_SCALE` | Tamaño de la imagen; 1 es el de la pantalla |
| `VIEW_SAMPLES` | Calidad de la luz |
| `VIEW_FROM` | Otra cámara: `x,y,z,giro,inclinación,ángulo` |
| `VIEW_NAME` | Nombre del archivo |

```bash
VIEW_SCALE=0.4 VIEW_SAMPLES=8 python tools/playtest/view.py carpeta tour_jefe_avisa
```

Con `PLAYTEST_GARBAGE=1` se añade cuánta memoria pide cada script por fotograma. Incluye la del motor simulado, así que sirve para comparar y no como medida.
