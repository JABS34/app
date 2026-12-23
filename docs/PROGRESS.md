# Progreso de BERNEOX

Actualizado: 2026-12-23

## Cómo leer este documento

- **Simulado**: comprobado con `tools/playtest`, que ejecuta las escenas y los scripts reales sobre un sustituto propio del motor. No es Unity: no mide rendimiento ni reproduce sus gráficos o su física exactos.
- **Compilado**: el código compila contra las bibliotecas de Unity 6000.6.5f1 sin errores.
- **Sin comprobar**: necesita el Editor de Unity o un teléfono. Desde el 27 de octubre nada se ha abierto en Unity ni se ha instalado en Android.

## Qué hay hecho

| Parte | Estado |
| --- | --- |
| Inicio en 3D: un claro con una hoguera y un rincón para cada juego, que se recorre deslizando el dedo. Apertura, tema oscuro (noche) y claro (amanecer), movimiento reducido | Simulado; **los sombreadores no se han compilado en Unity** |
| Reto diario, cinco medallas por juego y perfil con récords | Simulado y con pruebas |
| Apertura con el logo del propietario, que se arma desde los bordes, y entrada como invitado | Simulado |
| Entrada con Google | Código completo; **falta conectarla**: pasos en [CUENTA.md](CUENTA.md). Nunca se ha probado con Google |
| Transición propia al entrar en cada juego, iconos con transparencia que se mueven al tocarlos y dibujos a color | Simulado |
| Icono de la aplicación y color de arranque | Puestos en el proyecto; sin comprobar en un teléfono |
| Permiso de internet quitado de la versión final | Probado con manifiestos de ejemplo; sin comprobar en un APK |
| Jugar abre cada juego, y se vuelve al inicio con confirmación | Simulado |
| Bosque con 17 estructuras distintas para registrar, senderos, lago, árboles que se mecen y cinco clases de animales | Simulado; **los sombreadores no se han compilado en Unity** |
| Día, atardecer, noche y amanecer según la ronda; hoguera que cura entre hordas | Simulado |
| Mapa pequeño, avisos de horda, números de daño y barra de vida del jefe | Simulado |
| Recolectar madera, piedra, fibra, chatarra y comida; los recursos vuelven a crecer | Simulado |
| Mochila de 12 espacios, barra rápida, soltar objetos, desgaste y reparación de armas | Simulado y con pruebas |
| Seis recetas; hacha, martillo y arco necesitan el banco | Simulado y con pruebas |
| Pared, pared con hueco, puerta, techo y barricada, con vista previa, giro y ajuste a la cuadrícula | Simulado y con pruebas |
| Hordas con ocho clases de zombi (caminante, arrastrado, corredor, hinchado, armado, caído, gritón y bruto) y un jefe cada cinco, golpes en tres tiempos y esquiva | Simulado y con pruebas |
| Caminante, bruto y armado pierden brazos, piernas o la cabeza, sin sangre, y eso cambia cómo pelean | Simulado y con pruebas |
| Noche de miedo: niebla cerrada, ojos entre los árboles, faroles que fallan, silencio antes de la horda, susurros y latidos | Simulado |
| 3 minutos entre el final de una y el inicio de la siguiente | Simulado y con pruebas |
| Pausa, reinicio con confirmación, resultados y récords en el dispositivo | Simulado y con pruebas |
| Modelos, animaciones, iconos y texturas originales | Exportados; sin comprobar en Unity |
| COINS, Firebase, anuncios y compras | No implementados |
| 56 efectos, 2 músicas y ambientes de día y de noche, con ajustes para quitarlos | Simulado; **nadie los ha escuchado todavía** |
| Reflex, con ritmo normal y tranquilo, récords y perfil propio | Simulado y con pruebas |
| Memory, con cinco tableros, niveles con límite de tiempo opcional y récords | Simulado y con pruebas |
| Trivia, con preguntas totalmente al azar de siete temas, reloj opcional, explicaciones y letra grande | Simulado y con pruebas; 56 preguntas de 350, **sin revisar por una persona** |
| ¿Qué prefieres?, con cinco temas, 150 decisiones y resumen | Simulado y con pruebas; decisiones **sin revisar por una persona** |

## Comprobaciones del 23 de diciembre

- Pruebas de reglas: 130 de 130.
- Compilación de los scripts del juego y del Editor: sin errores.
- Sombreadores: `tools/shaders/check.py` los lee sin errores con un sustituto propio de las bibliotecas de Unity. **No equivale a compilarlos**: un error que solo vea Unity detendría la compilación para Android.
- Recorrido simulado (sesión `tour`): se llega a los 17 lugares, pasan todas las horas del día y el jefe avisa antes de golpear.
- Visita completa simulada (inicio, partida, refugio, derrota, resultados, reinicio y vuelta): sin fallos.
- Cada clase de zombi frente al jugador (sesión `zombies`): hace lo que dice su descripción.
- Inicio simulado: apertura, cinco rincones deslizando y tocando, reto, medallas, ajustes y borrado de récords, en pantallas larga, corta y de tableta y en los dos temas: sin fallos.
- Situaciones concretas simuladas (sesión `cases`): sin fallos.
- Entrada y transición de los cinco juegos (sesión `entries`) y zombis que se desarman (sesión `limbs`): sin fallos.
- Datos guardados cortados, vacíos o con cifras imposibles en todos los juegos, y aviso de poca memoria (sesión `damage`): todo se abre y nada enseña cifras imposibles.
- Reflex, Memory, Trivia y ¿Qué prefieres? simulados con dos semillas cada uno, en tema oscuro y claro y en pantalla larga y corta: sin fallos.
- Preguntas de Trivia: el dato de cada una se contrastó con una búsqueda en la fuente que se cita. No sustituye a la revisión de una persona.
- Sonidos: medidos el volumen, lo que queda en un altavoz de teléfono, los cortes y las uniones de los bucles. La medida no dice si gustan.
- Partidas largas simuladas: el jugador automático, que esquiva al jefe y descansa junto a la hoguera, cayó en la horda 9 con la semilla 1 y en la 10 con la 2, tras 9 y 13 minutos. Orienta sobre la dificultad, no sustituye a personas jugando.
- Interfaz a 2400 × 1080, 1080 × 2340, 1080 × 1920, 720 × 1280 y 1200 × 1920: ningún texto cortado ni control solapado en las pantallas revisadas.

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
| Descanso en las páginas quietas | Tras 4 s sin tocar nada se dibuja la mitad de veces. No se aplica en Reflex ni en Zombie Survival | [Unity, dibujar bajo demanda](https://unity.com/en/blog/technology/how-on-demand-rendering-can-improve-mobile-performance) |
| Temperatura | Se consulta a Android cada 15 s y se baja el ritmo antes de que lo baje el sistema | [Google, ADPF en Unity](https://developer.android.com/games/engines/unity/unity-adpf) |
| Memoria | Al cambiar de juego y cuando Android avisa, se suelta lo que ya no se usa | [Google, memoria en Unity](https://developer.android.com/games/engines/unity/unity-reduce-memory) |
| Zombis preparados | Los cuerpos se comparten y se montan entre hordas. En dos partidas simuladas de 9 y 10 hordas no se montó ninguno durante la pelea | Medido en `soak` |
| Ajustes del proyecto | Ritmo de imágenes de Android activado, sombras hasta 40 m y sin las funciones de URP que no se usan | [Unity, guía para móviles](https://unity.com/en/resources/mobile-game-optimization-in-unity-6) |

Todo está en `Scripts/Shared/FramePace.cs` y `Scripts/Prototype/ZombieBodies.cs`. **Falta medirlo en un teléfono**: la simulación comprueba que funciona, no cuánto gana.

Conteo estático de la escena al empezar, que no equivale a una medición: 778 objetos y 6 materiales, y entre 174 y 400 objetos a la vista según hacia dónde se mire. Antes de este cambio eran 1189 objetos y 52 materiales. El bosque entero suma unos 145 000 triángulos, y unos 175 000 con una horda grande; solo se dibuja la parte que se ve.

El inicio tiene un centenar de objetos y como mucho cuatro luces encendidas a la vez, y deja de dibujarse detrás de Perfil y Ajustes.

Al medir, anotar modelo de teléfono, versión de Android, CPU, GPU, memoria, tiempo de carga y temperatura.

## Qué falta, por prioridad

1. Abrir en Unity la rama `claude/gifted-goldberg-6wjvsr`, no `main`, que está más de 30 cambios por detrás. Dejar que importe los recursos y mirar si la consola muestra errores en los sombreadores. Comprobar también que el icono aparece en `Project Settings > Player > Icon`. Es el mayor riesgo de lo que hay hoy.
2. Generar un APK, instalarlo en un teléfono real y medir el rendimiento del bosque y del inicio.
3. Conectar la entrada con Google ([pasos](CUENTA.md)).
4. Revisar las 56 preguntas de Trivia y las 150 decisiones de ¿Qué prefieres?. Sin eso, los dos juegos no aparecen en la versión final.
5. Escuchar los sonidos y ajustar los que no convenzan.
6. Ajustar dificultad, costes, espera inicial y cuánto miedo da con personas jugando, también de 13 años.
7. Escribir las 294 preguntas de Trivia que faltan para las 350 previstas.
8. Resolver países, clasificación y consentimiento antes de integrar Firebase o recoger datos.
