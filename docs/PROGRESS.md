# Progreso de BERNEOX

Actualizado: 2026-12-30

## Cómo leer este documento

- **Simulado**: comprobado con `tools/playtest`, que ejecuta las escenas y los scripts reales sobre un sustituto propio del motor. No es Unity: no mide rendimiento ni reproduce sus gráficos o su física exactos.
- **Compilado**: el código compila contra las bibliotecas de Unity 6000.6.5f1 sin errores.
- **Visto en Unity**: abierto en Unity 6000.6.5f1 el 29 de diciembre, en la computadora del propietario. Dice que se abre y se ve; no dice cómo va en un teléfono.
- **Sin comprobar**: necesita un teléfono. Todavía no se ha probado esta versión en ninguno.

## Qué hay hecho

| Parte | Estado |
| --- | --- |
| Inicio en 3D: un claro con una hoguera y un rincón para cada juego, que se recorre deslizando el dedo. Apertura, tema oscuro (noche) y claro (amanecer), movimiento reducido | Simulado; compilado y visto en Unity; sin probar en un teléfono |
| Tres misiones al día, camino de los días con estilos propios que nunca castiga por faltar, cinco medallas por juego y perfil con récords | Simulado (sesión `misiones`) y con pruebas |
| Apertura con el logo del propietario, que se arma desde los bordes, y entrada como invitado | Simulado |
| Entrada con Google | Código completo; **falta conectarla**: pasos en [CUENTA.md](CUENTA.md). Nunca se ha probado con Google |
| Rincones del inicio modelados de nuevo, transición propia al entrar en cada juego y otra al abrirse, iconos que se mueven al tocarlos y dibujos a color | Simulado |
| Pantalla esqueleto mientras carga un juego: la silueta de sus botones, con un brillo que la recorre | Simulado |
| 65 animaciones del superviviente: caminar, trotar y correr según lo que lleva, tres golpes propios por arma, golpe cargado, giro, furia, talar, picar, recoger, comer, reparar | Simulado (sesión `moves`) |
| Dones: tras cada horda se elige 1 de 3, con 4 niveles de rareza y parejas secretas. Cambian la forma de jugar: cadenas de rayo, fuego al correr, luciérnagas, imán. «No, gracias» siempre a la vista. Se ganan jugando: no se venden | Simulado (sesión `boons`) y con pruebas |
| Golpe cargado al mantener el botón, embestida, esquiva perfecta que frena el tiempo, racha de bajas y furia | Simulado y con pruebas |
| La primera noche de quien nunca ha jugado llega un zombi suelto a los 25 segundos, para aprender a pelear antes de la horda | Simulado |
| Cada horda es más difícil que la anterior: más zombis, más vida, golpes más fuertes, más rápidos y más seguidos | Simulado y con pruebas hasta la horda 200 |
| Botones con relieve, joystick con luz de dirección y mapa cuadrado que se abre a pantalla completa | Simulado |
| Icono de la aplicación y color de arranque | Puestos en el proyecto; sin comprobar en un teléfono |
| Permiso de internet quitado de la versión final mientras no haya anuncios ni tienda | Probado con manifiestos de ejemplo; sin comprobar en una APK del juego |
| Jugar abre cada juego, y se vuelve al inicio con confirmación | Simulado |
| Historia de seis capítulos: de la ciudad al campo, una comunidad, tres rescates y la cura, con seis personajes que hablan y ayudan. [Cómo es](PROTOTIPO_ZOMBIE.md#la-historia) | Simulado de principio a fin (sesión `historia`) y con pruebas; **la dificultad hay que juzgarla con personas** |
| Personas de la comunidad que reparan, cambian y curan, y camas, cocinas, botiquines, sierra y bancos que se usan. En diez edificios se puede entrar | Simulado (sesión `comunidad`) y con pruebas |
| Campo de 180 m de lado con colinas y 26 lugares, y una ciudad de 144 m con nueve | Simulado y con pruebas; sin probar en un teléfono |
| Hacha al talar y pico al picar, aunque en la mano se lleve otra arma, en las dos vistas | Simulado (sesión `moves`) |
| Día y noche de 20 minutos que nada acelera, con sol, luna, sombras que giran, reloj del cielo y pájaros al amanecer. Las hordas llegan de día o de noche y traen su propia niebla. La hoguera cura entre hordas | Simulado; **la luz no se ha visto en un teléfono** |
| Más movimientos en el bosque: saltar, deslizarse, pasar por encima de vallas y coches, golpe en caída y tres tirolesas | Simulado (sesiones `saltos` y `trepar`) y con pruebas; **si se siente bien hay que juzgarlo en un teléfono** |
| Mapa pequeño, avisos de horda, números de daño y barra de vida del jefe | Simulado |
| Recolectar madera, piedra, fibra, chatarra y comida; los recursos vuelven a crecer | Simulado |
| Mochila de 12 espacios, barra rápida, soltar objetos, desgaste y reparación de armas | Simulado y con pruebas |
| Seis recetas; hacha, martillo y arco necesitan el banco | Simulado y con pruebas |
| Pared, pared con hueco, puerta, techo y barricada, con vista previa, giro y ajuste a la cuadrícula | Simulado y con pruebas |
| Hordas con trece clases de zombi (caminante, arrastrado, corredor, hinchado, armado, caído, gritón, bruto, saltador, escupidor, acorazado, excavador y sombra) y un jefe cada cinco, golpes en tres tiempos y esquiva | Simulado (sesiones `zombies` y `nuevos`) y con pruebas |
| Casi todos los zombis pierden brazos, piernas o la cabeza, sin sangre, y eso cambia cómo pelean | Simulado y con pruebas |
| Bosque de miedo: árboles muertos, colores marchitos, niebla baja, el Acechador, señales junto a los senderos, espantapájaros que se giran, pasos detrás, aullidos y caja de música | Simulado; **nadie ha oído los sonidos** |
| Noche de miedo: niebla cerrada, luna enorme, ojos entre los árboles, faroles que fallan, silencio antes de la horda, susurros y latidos | Simulado |
| Entre 40 y 60 segundos de una horda a la siguiente, y la primera ya aprieta | Simulado y con pruebas |
| Pausa, reinicio con confirmación, resultados y récords en el dispositivo | Simulado y con pruebas |
| Modelos, animaciones, iconos y texturas originales | Importados y vistos en Unity en las cinco escenas; no todos uno a uno |
| Pase «Noches de hoguera»: 20 niveles, camino para todos y camino dorado, estilos para el piano, las cartas, la chaqueta y la hoguera, que se pueden probar gratis en su juego. Detalles en [PASE.md](PASE.md) | Simulado y con pruebas |
| Dificultad que sube poco a poco: Piano empieza lento y acelera sin tope con cada metro, Memory da menos tiempo y mueve cartas, y los rivales de Ajedrez piensan cada vez más lejos | Simulado y con pruebas |
| Seguir una partida perdida con un anuncio, con un billete o no seguir, en los cuatro juegos | Simulado y con pruebas |
| Billetes: regalo de bienvenida, reto de hoy, medallas, cartera y tienda; rachas celebradas en Piano, Memory y Ajedrez | Simulado y con pruebas |
| Anuncios de AdMob y compras de Google Play | Código completo y compilado con las bibliotecas de Google; **falta conectarlos**: pasos en [MONETIZACION.md](MONETIZACION.md) |
| Servidor que confirma los pagos y el pase, con cola de trabajo, repaso cada 6 horas y aviso de peticiones lentas | Con pruebas, también en los emuladores de Firebase, y [prueba de carga](RENDIMIENTO.md#prueba-de-carga); **sin desplegar** |
| COINS | No implementadas |
| 74 efectos, 2 músicas y ambientes de día y de noche, con ajustes para quitarlos | Simulado; **nadie los ha escuchado todavía** |
| Zombie Survival en primera persona, con un botón para cambiar de vista en cualquier momento: manos con cada arma, marca en el centro y avisos de quien viene por detrás | Simulado y con pruebas; **el tamaño de las manos y el mareo hay que juzgarlos en un teléfono** |
| Piano en 3D: un solo mapa continuo, de la ciudad al bosque y más allá, donde cada uno de los ocho paisajes se convierte poco a poco en el siguiente. Cuenta los metros, unos banderines marcan el récord y el perfil recuerda hasta dónde se llegó | Simulado y con pruebas; **los colores no se han visto en un teléfono** |
| Retar a un amigo con un código de 12 letras, en los cuatro juegos y sin internet: los dos juegan lo mismo y se compara | Simulado (sesión `retos`) y con pruebas; **sin probar entre dos teléfonos** |
| Jugar los dos a la vez, cada uno en su teléfono, con las salas en el Supabase del propietario. Detalles en [EN_LINEA.md](EN_LINEA.md) | Simulado (sesiones `linea` y `retos`) y con pruebas; conectado; **sin probar entre dos teléfonos** |
| Imagen en tres niveles: grietas, brillo de cada material, luz a través de las hojas, reflejos, sombras suaves y resplandor, según lo que pueda cada teléfono. Si va lento, baja solo. Lista en [IMAGEN.md](IMAGEN.md) | Simulado y con pruebas; compilado y visto en Unity; sin probar en un teléfono |
| Página legal (condiciones, privacidad, devoluciones, licencias y uso de IA), borrado de cuenta y lista para publicar en [PUBLICAR.md](PUBLICAR.md) | Escrito; **faltan los datos del responsable y la revisión de un abogado** |
| Piano, con 52 canciones de dominio público en 7 álbumes que se tocan con los dedos, dos ritmos, estrellas, coronas y récords. La Fiebre: tocar bien enciende el teclado y todo vale el doble; teclas doradas en la nota más alta de cada trozo | Simulado y con pruebas; **nadie lo ha oído todavía** |
| Memory, con cinco tableros, niveles con límite de tiempo opcional y récords. Tres poderes que se ganan con parejas seguidas (Ojo, Rayo y Reloj) y cartas comodín. Usar un poder suma 10 segundos y un fallo al récord, para que siga siendo justo | Simulado y con pruebas |
| Ajedrez en 3D, con las maderas, la luz y los animales de la app: seis rivales de menos a más, 300 mates de una, dos y tres jugadas, una partida con un amigo en el mismo teléfono o en línea, pistas, deshacer y partidas que se guardan solas. Detalles en [AJEDREZ.md](juegos/AJEDREZ.md) | Simulado y con pruebas; **sin probar en un teléfono** |

## Ajedrez con un amigo, comprobado el 30 de diciembre

- Pruebas de reglas: 431 de 431. Pruebas del servidor: 61 de 61.
- APK de prueba nuevo, creado con el ajedrez con un amigo: 118 MB, firmado para pruebas, Android 8 o más y 64 bits. **Sin instalar todavía en un teléfono.**
- Las salas, en el Supabase de verdad: la app, abierta en Unity en la computadora del propietario, creó una sala, un segundo jugador automático entró con el código y la partida empezó. **Ahí no se llegó a ver ninguna jugada.**
- Por la misma puerta que usa la app, pero escribiendo las llamadas a mano: las jugadas de uno le llegan al otro, un tercero no puede entrar ni leer la partida, y si alguien se va, el otro lo sabe.
- **Falta**: una partida entera entre dos teléfonos.

### El video de toda la app

`BerneoxFilm` graba la app dentro de Unity, sin ventana, con un guion que toca la pantalla solo ([cómo se usa](../README.md)). El guion pasa entero en el simulador, sesión `video`: unos cinco minutos. Con ese guion se entregó el 30 de diciembre un **video simulado** de cinco minutos, con todos los juegos. **El de Unity todavía no está hecho**: en las dos primeras grabaciones se veían los juegos en 3D, pero no los menús. El arreglo está puesto y sin probar en Unity; ahora la grabación comprueba que los menús se ven antes de empezar, y si no, se detiene.

## La historia, comprobada el 29 de diciembre

Todo lo de esta lista es **simulado o con pruebas**; falta jugarlo en un teléfono.

- Pruebas de reglas: 424 de 424. Pruebas del servidor: 57 de 57, con el emulador de la base de datos. Compilado contra las bibliotecas de Unity, también para Android y el editor: sin errores.
- Los seis capítulos se juegan de principio a fin. Quien ya sabe los pasa sin caer. Alguien que está aprendiendo, que pega tarde y no esquiva, cae entre ninguna y una vez en los cinco primeros, y tres veces ante el Coloso del último antes de vencerlo.
- La comunidad: las seis personas y las cinco cosas que se usan hacen lo que dicen, y a todo se puede decir que no.
- A pie se llega a todo lo que pide la historia, en la ciudad y en el campo.
- Alguien que toca al azar (sesión `monkey`, seis visitas) y las demás sesiones: sin fallos.
- La ciudad pide menos que el campo: unos 190 objetos dibujados de media (334 como mucho) y 112 000 triángulos, contra 421 y 214 000 en la horda 8 del campo. **Cuenta trabajo, no milisegundos.**
- Fallos encontrados y arreglados: un duelo con un amigo abría la página de la historia en vez de entrar; una horda podía empezar mientras alguien hablaba; quien caía ante el Coloso volvía sin comida y con el arma gastada; el techo tapaba al que empezaba dentro de una casa.
- Abierto en **Unity 6000.6.5f1**, en el ordenador del propietario: las cinco escenas, la página de la historia y la ciudad, sin errores. Ahí se vio un fallo que el simulador no enseñaba: si el primer instante tarda, el diálogo se abría antes que el título, con la cámara baja y el botón «Horda ya» a la vista. Arreglado, y la sesión `historia 0` ya empieza con ese arranque lento.
- APK de prueba nuevo, creado con todo esto: 118 MB, firmado para pruebas, Android 8 o más y 64 bits. **Sin instalar todavía en un teléfono.**

## Trivia por Ajedrez, el 29 de diciembre

El propietario pidió quitar **Trivia** y poner un ajedrez en 3D con el estilo de la app. Ya no están ni el juego, ni sus preguntas, ni sus dibujos, misiones, medallas y puntos del pase. Si algún día hace falta, está en el historial de Git, en el cambio `6867c42`.

## Quitado el 29 de diciembre

El propietario pidió eliminar **¿Qué prefieres?**, también en su modo para dos. Ya no están ni el juego, ni su rincón del inicio, ni sus misiones, medallas, puntos del pase, retos, dibujos y textos legales. Quedan cuatro juegos y el inicio se ha repartido entre ellos. Si algún día hace falta, está en el historial de Git, en el cambio `e4ad1ba`.

También descartó **dormir junto a la hoguera** para guardar la partida. No se llegó a hacer.

Después del cambio: 403 pruebas de reglas y 57 del servidor, compilado contra las bibliotecas de Unity sin errores, y sin fallos las sesiones `catalog`, `entries`, `damage`, `retos`, `misiones`, `pase`, `billetes`, `legal`, `memory`, `trivia`, `load`, `look`, `finds` y `monkey`. **Las listas de comprobaciones de abajo son anteriores** y hablan todavía de cinco juegos.

## Primera vez en Unity, el 29 de diciembre

- Las cinco escenas se abren sin errores, y del inicio se entra a Zombie Survival con su botón (menú **BERNEOX > Comprobar las escenas**).
- Los seis sombreadores propios compilan para Android, y el APK de prueba se crea entero: 114 MB, firmado para pruebas, Android 8 o más y 64 bits.
- Unity sacó dos fallos que el simulador no podía ver, ya arreglados:
  - Todas las imágenes se importaban como cubos: no había iconos ni colores, y la apertura se quedaba en el logo. Ahora `BerneoxAssetImport` lo fija y el APK no se crea si queda alguna mal.
  - Ocho dibujos propios no pedían el componente que los pinta y no se veían: las teclas de Piano, el reloj del cielo, la pantalla de carga, las chispas y los telones, entre otros. Ahora lo avisan la comprobación de escenas y también el simulador.

## Comprobaciones del 29 de diciembre

- Pruebas de reglas: 444 de 444. Pruebas del servidor: 57 de 57, con el emulador de la base de datos.
- Compilado contra las bibliotecas de Unity, también para Android: sin errores. Sombreadores: 42 programas leídos sin errores.
- El mapa de Piano (sesión `camino`): de punta a punta sin cortes, con 36 objetos y 32 000 triángulos como mucho a la vez.
- El día del bosque (sesión `dia`): dura 20 minutos con hordas y sin ellas, y la luz nunca da saltos.
- Movimientos (sesiones `saltos` y `trepar`): todo lo bajo del bosque se puede cruzar, las tres tirolesas llegan a un sitio libre, subirse a un coche no es un refugio, y dos minutos saltando a lo loco no dejan a nadie atascado.
- Zombis nuevos (sesión `nuevos`): cada uno hace lo que dice su aviso y se le puede responder como dice.
- Partidas largas: el jugador automático cayó en las hordas 15 y 9 con dos semillas. En la horda 8 se dibujan 310 objetos y 184 000 triángulos.
- Retos (sesión `retos`): código bueno, mal escrito y de otra versión, conexión cortada, sala equivocada y un amigo que se va.
- Salas en línea con [mil parejas a la vez](RENDIMIENTO.md#las-salas-de-las-partidas-en-línea): nadie se quedó sin resultado.
- Alguien que toca al azar (sesión `monkey`, ocho visitas nuevas) y las demás sesiones: sin fallos.
- Fallos encontrados y arreglados: dos consejos que salían a la vez y uno se perdía para siempre; en el ordenador, la tecla V saltaba y cambiaba de vista a la vez; el texto de privacidad no decía que un reto de ¿Qué prefieres? lleva lo elegido.

## Comprobaciones del 28 de diciembre

- Pruebas de reglas: 393 de 393. Pruebas del servidor: 46 de 46, 9 de ellas con el emulador de la base de datos.
- Piano en 3D (sesión `camino`): los ocho paisajes, con 27 objetos y 41 000 triángulos como mucho a la vez.
- Un día entero del bosque (sesión `dia`): el cielo nunca va hacia atrás, las sombras giran despacio, la noche solo avanza cuando caen zombis y amanece con el último.
- Primera persona (sesión `primera`, también con movimiento reducido): cambiar de vista, mirar, andar, trabajar, golpear con las seis maneras de pelear, rodar, construir, caer y levantarse. Los golpes llegan cuando el arma está en el centro.
- Sesiones `legal`, `finds`, `damage`, `monkey` (800 pasos), `look` y las de cada juego: sin fallos.
- Una partida se apunta una sola vez, aunque dos dedos la terminen a la vez, y quien dice «No, gracias» ya no puede perder un billete por otro dedo.
- En Piano, seguir una partida ya no arriesga lo tocado si se cierra la app.
- Lo que se mueve en Trivia, Memory y el inicio ya no obliga a rehacer la página entera: cerca de la mitad de trabajo (simulado).
- Cinco fallos típicos de seguridad comprobados, cada uno con su prueba.
- Contraste AAA en casi todos los textos, medido con `contrast.js`; los rótulos pequeños del bosque quedan en AA.
- Copias de seguridad explicadas en `server/README.md`: sin activar ni ensayar.
- Prueba de carga con la base de datos simulada, repetida a solas: aguanta 1600 llamadas por segundo, se rompe a 3200 y ninguna cuenta queda mal.

## Comprobaciones del 23 de diciembre

- Pruebas de reglas: 226 de 226. Pruebas del servidor: 38 de 38, 8 de ellas con el emulador de la base de datos. Miles de jugadores al azar comprueban que ningún billete, punto o premio se pierde ni se repite.
- El pase entero (sesión `pase`), en los dos temas y en pantalla larga y corta: sin fallos.
- Cuatro agentes buscaron errores por su cuenta: qué encontraron está en [RENDIMIENTO.md](RENDIMIENTO.md#agentes-que-buscan-errores).
- Puentes de Android: compilados con AdMob 1.7.0, Google Play Billing 9.2.1 y la entrada con Google en una APK de prueba sin el juego, con el reductor de código. El identificador de publicidad no queda entre los permisos.
- Seguir la partida, billetes, tienda y anuncio de prueba (sesión `billetes`), en los dos temas y en pantalla larga y corta: sin fallos.
- Compilación de los scripts del juego y del Editor: sin errores.
- Sombreadores: `tools/shaders/check.py` los lee sin errores con un sustituto propio de las bibliotecas de Unity. **No equivale a compilarlos**: un error que solo vea Unity detendría la compilación para Android.
- Recorrido simulado (sesión `tour`): se llega a los 17 lugares, pasan todas las horas del día y el jefe avisa antes de golpear.
- Sustos del bosque (sesión `dread`, seis semillas): el Acechador viene, se queda lejos y se va; el columpio se para; los espantapájaros no se mueven si los miran.
- Visita completa simulada (inicio, partida, refugio, derrota, resultados, reinicio y vuelta): sin fallos.
- Cada clase de zombi frente al jugador (sesión `zombies`): hace lo que dice su descripción.
- Inicio simulado: apertura, cinco rincones deslizando y tocando, reto, medallas, ajustes y borrado de récords, en pantallas larga, corta y de tableta y en los dos temas: sin fallos.
- Situaciones concretas simuladas (sesión `cases`): sin fallos.
- Entrada y transición de los cinco juegos (sesión `entries`) y zombis que se desarman (sesión `limbs`): sin fallos.
- Animaciones del superviviente con cada arma y trabajo (sesión `moves`) y pantallas esqueleto (sesión `bones`): sin fallos.
- Datos guardados cortados, vacíos o con cifras imposibles en todos los juegos, y aviso de poca memoria (sesión `damage`): todo se abre y nada enseña cifras imposibles.
- Piano, Memory, Trivia y ¿Qué prefieres? simulados con dos semillas cada uno, en tema oscuro y claro y en pantalla larga y corta: sin fallos.
- Preguntas de Trivia: el dato de cada una se contrastó con una búsqueda en la fuente que se cita. No sustituye a la revisión de una persona.
- Sonidos: medidos el volumen, lo que queda en un altavoz de teléfono, los cortes y las uniones de los bucles. La medida no dice si gustan.
- Partidas largas simuladas: el jugador automático, que esquiva al jefe y descansa junto a la hoguera, cayó en las hordas 10, 8 y 8 con tres semillas, tras 9 a 13 minutos. Antes de optimizar, con las mismas semillas, cayó en la 9, la 11 y la 8: la diferencia es la de una partida a otra. Orienta sobre la dificultad, no sustituye a personas jugando.
- Alguien que toca al azar (sesión `monkey`) y cada fallo que encontró, repetido (sesión `finds`): sin fallos.
- Interfaz a 2400 × 1080, 1080 × 2340, 1080 × 2640, 1080 × 1920, 720 × 1280, 1200 × 1920 y un plegable abierto de 1800 × 2000: ningún texto cortado ni control solapado en las pantallas revisadas. `look` revisa también los récords de los cinco juegos con los títulos más largos.

## Rendimiento

No hay medidas en un dispositivo. El documento maestro pide al menos 30 FPS de media durante 10 minutos en un teléfono de gama baja (AC22).

Objetivos **propuestos** para la primera medición:

| Medida | Gama baja | Gama media |
| --- | --- | --- |
| Fotogramas por segundo, media de 10 minutos | 30 | 60 |
| Memoria total | menos de 700 MB | menos de 900 MB |
| Carga de la partida desde el catálogo | menos de 8 s | menos de 4 s |
| Llamadas de dibujo por fotograma | menos de 200 | menos de 300 |

Ya aplicado: casi todo el bosque comparte cuatro materiales, la vegetación se une en piezas de 16 m con una versión sencilla de lejos, los detalles pequeños se ocultan a 42 m, los zombis se reutilizan, las consultas de física no piden memoria nueva y hay 25 zombis a la vez como máximo.

Añadido el 23 de diciembre, después de buscar qué recomiendan Unity y Google:

| Medida | Qué hace | Fuente |
| --- | --- | --- |
| Resolución adaptable | Si el teléfono no llega a 60 imágenes por segundo, la escena 3D se dibuja hasta al 70 % y los textos siguen nítidos. Necesita Vulkan | [Google, rendimiento adaptable](https://developer.android.com/games/optimize/adpf/best-practices-adpf) |
| Descanso en las páginas quietas | Tras 4 s sin tocar nada se dibuja la mitad de veces. No se aplica en Piano ni en Zombie Survival | [Unity, dibujar bajo demanda](https://unity.com/en/blog/technology/how-on-demand-rendering-can-improve-mobile-performance) |
| Temperatura | Se consulta a Android cada 15 s y se baja el ritmo antes de que lo baje el sistema | [Google, ADPF en Unity](https://developer.android.com/games/engines/unity/unity-adpf) |
| Memoria | Al cambiar de juego y cuando Android avisa, se suelta lo que ya no se usa | [Google, memoria en Unity](https://developer.android.com/games/engines/unity/unity-reduce-memory) |
| Zombis preparados | Los cuerpos se comparten y se montan entre hordas. En dos partidas simuladas de 9 y 10 hordas no se montó ninguno durante la pelea | Medido en `soak` |
| Ajustes del proyecto | Ritmo de imágenes de Android activado, sombras hasta 40 m y sin las funciones de URP que no se usan | [Unity, guía para móviles](https://unity.com/en/resources/mobile-game-optimization-in-unity-6) |

Todo está en `Scripts/Shared/FramePace.cs` y `Scripts/Prototype/ZombieBodies.cs`. **Falta medirlo en un teléfono**: la simulación comprueba que funciona, no cuánto gana.

### Solo lo que se ve

| Medida | Qué hace | Dónde |
| --- | --- | --- |
| Primero los huesos y luego la carne | Al empezar se crean paredes, troncos, caminos y luces, que cuestan poco. Lo que se ve llega por pasos de pocos milisegundos, de lo que hay delante a lo que queda detrás, y la partida empieza cuando no falta nada delante. El suelo y el mapa se pintan en otro hilo | `SurvivalWorld.cs`, `StepQueue.cs` |
| Paisaje por cuadros de 16 m | Lo que queda detrás de la cámara se apaga entero. Si su sombra cae delante, se queda. Es la idea de los [grupos de Unity](https://docs.unity3d.com/Manual/CullingGroupAPI.html) | `SceneryView.cs` |
| Atención | Zombis y animales que nadie ve, o que están muy lejos, piensan cada 2 o 4 fotogramas y avanzan lo mismo. A menos de 9 m, o en medio de un golpe, siempre en todos | `Attention.cs` |
| Dos pieles sobre un esqueleto | A partir de unos 9 m se dibuja una piel del zombi con menos de la mitad de triángulos, con los mismos huesos y animaciones | `BerneoxAssetImport.cs` |
| Partículas | No se escriben las que no se ven, y solo viaja a la tarjeta gráfica lo escrito | `SurvivalParticles.cs` |
| Interfaz por partes | El mapa, el joystick, la vida, el reloj y las flechas tienen su propio lienzo: si uno cambia, los demás no se rehacen | `BerneoxUi.Apart` |
| Física | Trabaja 25 veces por segundo en vez de 50; en el juego nada depende de ella | `TimeManager.asset` |

Conteo simulado por fotograma, con la sesión `load` y la misma semilla. **Cuenta trabajo, no milisegundos**: cuánto se gana solo lo dirá un teléfono.

| | Antes | Ahora |
| --- | --- | --- |
| Objetos que el motor revisa, de día | 770 | 403 |
| Objetos que revisa en la horda 8 | 876 | 481; 673 desde que el campo es más grande |
| Piezas de la interfaz que se rehacen, de día | 103 | 28 |
| Piezas que se rehacen en la horda 8 | 115 | 54 |
| Partículas enviadas a la tarjeta gráfica | 63 KB | de 5 a 12 KB |
| Triángulos en la horda 8, con sombras | 307 000 | 266 000 |

Lo que se dibuja delante de la cámara es lo mismo que antes: Unity ya descartaba lo que queda fuera. Lo que se ahorra es revisarlo, moverlo y prepararlo.

No se ha usado el [GPU Resident Drawer](https://docs.unity3d.com/6000.3/Documentation/Manual/urp/gpu-resident-drawer.html): necesita el modo Forward+ y no funciona con OpenGL ES, y en los equipos sencillos [puede ir peor](https://docs.unity3d.com/Manual/urp/gpu-resident-drawer-performance.html).

El inicio tiene un centenar de objetos y como mucho cuatro luces encendidas a la vez, y deja de dibujarse detrás de Perfil, Ajustes, el pase y la tienda. Se monta por pasos de 7 ms mientras se ve el logo.

Se ha quitado la pantalla de «Made with Unity», que alargaba el arranque: Unity 6 [lo permite también en la licencia gratuita](https://support.unity.com/hc/en-us/articles/212165803).

Al medir, anotar modelo de teléfono, versión de Android, CPU, GPU, memoria, tiempo de carga y temperatura.

## Qué falta, por prioridad

1. Instalar el APK de prueba en un teléfono real y jugar a los cuatro juegos: si algo falla o va a tirones, es lo primero. Se crea con el menú **BERNEOX > Crear APK de prueba**.
2. Medir en ese teléfono el rendimiento del bosque y del inicio, con una versión que no sea de desarrollo. Comprobar también en Unity que cada `Zombie_` tiene un `LOD Group` con dos niveles.
3. Conectar la entrada con Google ([pasos](CUENTA.md)), los anuncios y la tienda, y subir el servidor ([pasos](MONETIZACION.md#ponerlo-en-marcha)). Después, repetir la prueba de carga contra una copia en la nube, nunca contra la que usen los jugadores.
4. Probar entre dos teléfonos un reto con código y, con el servidor en marcha, una partida a la vez. Si se conecta, el cuestionario de Google Play tiene que decir que los jugadores se relacionan en línea.
5. Escuchar los sonidos y ajustar los que no convenzan.
6. Ajustar dificultad, costes, espera inicial y cuánto miedo da con personas jugando, también de 13 años.
7. Resolver países, clasificación y consentimiento antes de integrar Firebase o recoger datos.
