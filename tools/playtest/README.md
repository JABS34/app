# Partidas simuladas

Carga las escenas y los scripts reales de BERNEOX sobre un sustituto pequeño de Unity y juega con dedos simulados. Sirve para encontrar fallos de lógica e interfaz sin abrir el Editor. **No sustituye a Unity ni a un teléfono**: la física es aproximada, y no comprueba sombreadores, importación ni rendimiento.

```bash
dotnet run -c Release --project tools/playtest -- run 1
```

| Sesión | Qué hace |
| --- | --- |
| `catalog` | La apertura, los cuatro rincones deslizando el dedo, el reto, las medallas, los ajustes y las pantallas cortas y de tableta |
| `entries` | La entrada como invitado y la transición de cada juego |
| `damage` | Datos guardados dañados, poca memoria y una página que nadie toca |
| `run` | Una visita completa, del catálogo a la derrota y vuelta |
| `cases` | Situaciones que fallaron una vez |
| `zombies` | Se encuentra con cada clase de zombi y comprueba lo que hace |
| `nuevos` | Las cinco últimas clases: el salto que falla y marea, la bola de barro devuelta, la puerta que se rompe, el que viene bajo tierra y la sombra que solo descubre la luz |
| `historia` | Con 0, la página de la historia, el mapa, la pausa, caer y volver. De 1 a 6, ese capítulo entero jugado por alguien que ya sabe; de 11 a 16, por alguien que está aprendiendo. Falla si se cae más de cuatro veces |
| `comunidad` | Después de la historia: hablar con las seis personas y usar camas, cocinas, botiquines, sierra y bancos |
| `limbs` | Zombis que pierden brazos, cabeza o piernas |
| `moves` | Las animaciones del superviviente con cada arma y en cada trabajo, el golpe cargado y la esquiva perfecta |
| `saltos` | Saltar, deslizarse, el golpe en caída con cada arma y esquivar por el aire |
| `trepar` | Pasar por encima de cada cosa baja del bosque, las tres tirolesas, subirse a un coche, y dos minutos saltando a lo loco sin salirse, hundirse ni atascarse |
| `bones` | La pantalla esqueleto de cada juego junto a la de verdad |
| `piano` | Una canción tocada hasta sus tres estrellas, un fallo, otra a ritmo tranquilo que pierde sus vidas, con pausas y récords |
| `camino` | El mapa único de Piano de punta a punta: los ocho paisajes, el paso de cada uno al siguiente, los banderines del récord, la segunda vuelta y lo que se dibuja en cada sitio |
| `memory` | Los diez primeros niveles de Memory: los tres poderes ganados y usados con el dedo, pausa, tiempo agotado, comodines, cartas que se cruzan y uno sin límite ni movimiento |
| `billetes` | Los regalos, la tienda, seguir con un anuncio de prueba y con un billete en Piano, Memory y Zombie Survival, y la versión para jugadores sin nada conectado |
| `pase` | El pase entero: puntos de una partida, premios, compra confirmada por el servidor, estilos puestos en cada juego y las cartas de Memory que se mueven |
| `misiones` | Las tres misiones del día, cambiar una y el camino de los días |
| `retos` | Un reto con código en cada juego, los errores al escribirlo, y Piano, Memory y Zombie Survival a la vez con un amigo simulado contra las salas de verdad del servidor (`rooms.mjs`, hace falta Node): conexión cortada, sala equivocada y un amigo que se va |
| `linea` | Una partida de ajedrez entera entre dos teléfonos contra las mismas salas (`rooms.mjs`): tablas, sin conexión, menú abierto, rendirse, revancha, mate, y un amigo que se va |
| `video` | El guion del video de toda la app, entero o por partes (`PARTES=horda,piano`): que cada una llegue a su final y cuánto dura |
| `legal` | Privacidad, condiciones y borrado de datos en los ajustes |
| `ajedrez` | Los rivales, una partida que se deja a medias y sigue, y la primera victoria. Conviene darle su propia carpeta |
| `derrota` | Con las oscuras contra el Coloso: jaque mate, seguir por un billete y otra derrota |
| `mates` | Cinco mates con una pista y fallos, dos personas en un teléfono y un peón que llega al final |
| `dread` | Provoca los sustos del bosque y comprueba que ninguno hace daño |
| `dia` | Un día entero del bosque, de 20 minutos: el reloj que ninguna horda acelera, el sol y la luna, las sombras que giran despacio, la niebla de una horda de día y el sonido de cada hora |
| `imagen` | Los tres niveles de imagen junto a la laguna y en el campamento, el espejo del agua, un teléfono que no puede con el suyo y la elección en los ajustes |
| `primera` | El bosque en primera persona, del botón que cambia de vista a la partida siguiente. Con número par, con movimiento reducido |
| `manos` | Todas las posturas de las manos en un archivo, sin el bosque. `hands.py` las dibuja en una lámina |
| `boons` | Cada don hace lo que dice su carta, y elegirlos, la furia, caer y levantarse no dejan nada a medias |
| `tour` | Visita los 26 lugares del campo, las horas del día y al jefe, y guarda una imagen de cada uno |
| `monkey` | Alguien que lo toca todo sin leer: dobles toques, dos dedos, pantallas que cambian de forma, pausas y la app cerrada a medias. Tras cada paso comprueba lo que siempre debe cumplirse |
| `finds` | El camino más corto a cada fallo que encontró `monkey`, para que ninguno vuelva. Con 1, 2, 3 o 4, una de cada cuatro comprobaciones, para repartirlas; con 0, todas |
| `look` | Todas las páginas en una pantalla: 0 baja, 2 plegable abierto, 4 normal, 6 muy larga y 8 tableta; el número siguiente es la misma con el tema claro |
| `soak` | Una partida larga, con el resultado de cada horda |
| `inspect` | Objetos en el aire y cantidad de objetos a la vista |
| `load` | Cuánto trabajo pide cada fotograma de día, en el campo y en la horda 8. Con número par, en primera persona. Con 11 o 12, en cinco cruces de la ciudad |

`load` cuenta objetos revisados y dibujados, triángulos, pasos y consultas de física, piezas de la interfaz que se rehacen y kilobytes de partículas. Usa el tamaño real de cada modelo, que `measure.py` guarda en `sizes.json`; hay que repetirlo al cambiar un modelo:

```bash
python tools/playtest/measure.py Zombie_Walker
```

Cuenta trabajo, no tiempo.

El número es la semilla. En `catalog`, `billetes`, `pase`, `piano`, `memory`, `ajedrez`, `derrota` y `mates`, las semillas pares usan una pantalla corta y el tema claro. Un tercer parámetro indica una carpeta donde guardar imágenes: `view.py` dibuja la escena con Blender y `shots.js <carpeta> [imagen…]` compone la interfaz y busca textos cortados o controles solapados. `node contrast.js <carpeta>` mide el contraste de cada texto de esas imágenes.

`monkey` da 400 pasos; se cambia con `MONKEY_STEPS`. Con `MONKEY_SHOTS=40` guarda además hasta 40 pantallas distintas, y con `MONKEY_TELL=1` cuenta cada paso. `monkey-shots.js` revisa las imágenes de `look` y de `monkey` con más detalle que `shots.js`: textos que se pisan, botones encima de textos y botones de menos de 48 dp.

Con `PLAYTEST_PHONE=fine` o `plain`, el teléfono de la sesión es de los buenos o de los flojos; sin decir nada, es uno medio.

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

Con `PLAYTEST_GARBAGE=1` se añade cuánta memoria pide cada script por fotograma. Incluye la del motor simulado, así que sirve para comparar y no como medida. También se añade, de cada escena, cuántas piezas de la interfaz se rehacen por fotograma, qué lienzos las rehacen y cuántos objetos llega a hacer un solo fotograma.
