# Progreso de BERNEOX

Actualizado: 2026-12-22

## Cómo leer este documento

- **Simulado**: comprobado con `tools/playtest`, que ejecuta las escenas y los scripts reales sobre un sustituto propio del motor. No es Unity: no mide rendimiento ni reproduce sus gráficos o su física exactos.
- **Compilado**: el código compila contra las bibliotecas de Unity 6000.6.5f1 sin errores.
- **Sin comprobar**: necesita el Editor de Unity o un teléfono. Desde el 27 de octubre nada se ha abierto en Unity ni se ha instalado en Android.

## Qué hay hecho

| Parte | Estado |
| --- | --- |
| Inicio en 3D: un claro con una hoguera y un rincón para cada juego, que se recorre deslizando el dedo. Apertura, tema oscuro (noche) y claro (amanecer), movimiento reducido | Simulado; **los sombreadores no se han compilado en Unity** |
| Reto diario, cinco medallas por juego y perfil con récords | Simulado y con pruebas |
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
| Noche de miedo: niebla cerrada, ojos entre los árboles, faroles que fallan, silencio antes de la horda, susurros y latidos | Simulado |
| 3 minutos entre el final de una y el inicio de la siguiente | Simulado y con pruebas |
| Pausa, reinicio con confirmación, resultados y récords en el dispositivo | Simulado y con pruebas |
| Modelos, animaciones, iconos y texturas originales | Exportados; sin comprobar en Unity |
| COINS, cuentas, Firebase, anuncios y compras | No implementados |
| 56 efectos, 2 músicas y ambientes de día y de noche, con ajustes para quitarlos | Simulado; **nadie los ha escuchado todavía** |
| Reflex, con ritmo normal y tranquilo, récords y perfil propio | Simulado y con pruebas |
| Memory, con cinco tableros, niveles con límite de tiempo opcional y récords | Simulado y con pruebas |
| Trivia, con preguntas totalmente al azar de siete temas, reloj opcional, explicaciones y letra grande | Simulado y con pruebas; 56 preguntas de 350, **sin revisar por una persona** |
| ¿Qué prefieres?, con cinco temas, 150 decisiones y resumen | Simulado y con pruebas; decisiones **sin revisar por una persona** |

## Comprobaciones del 22 de diciembre

- Pruebas de reglas: 98 de 98.
- Compilación de los scripts del juego y del Editor: sin errores.
- Sombreadores: `tools/shaders/check.py` los lee sin errores con un sustituto propio de las bibliotecas de Unity. **No equivale a compilarlos**: un error que solo vea Unity detendría la compilación para Android.
- Recorrido simulado (sesión `tour`): se llega a los 17 lugares, pasan todas las horas del día y el jefe avisa antes de golpear.
- Visita completa simulada (inicio, partida, refugio, derrota, resultados, reinicio y vuelta): sin fallos.
- Cada clase de zombi frente al jugador (sesión `zombies`): hace lo que dice su descripción.
- Inicio simulado: apertura, cinco rincones deslizando y tocando, reto, medallas, ajustes y borrado de récords, en pantallas larga, corta y de tableta y en los dos temas: sin fallos.
- Situaciones concretas simuladas (sesión `cases`): sin fallos.
- Reflex, Memory, Trivia y ¿Qué prefieres? simulados con dos semillas cada uno, en tema oscuro y claro y en pantalla larga y corta: sin fallos.
- Preguntas de Trivia: el dato de cada una se contrastó con una búsqueda en la fuente que se cita. No sustituye a la revisión de una persona.
- Sonidos: medidos el volumen, lo que queda en un altavoz de teléfono, los cortes y las uniones de los bucles. La medida no dice si gustan.
- Partidas largas simuladas: el jugador automático, que esquiva al jefe y descansa junto a la hoguera, cayó en la horda 9 con las semillas 1, 2 y 3, tras unos 8 o 9 minutos. Orienta sobre la dificultad, no sustituye a personas jugando.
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

Conteo estático de la escena al empezar, que no equivale a una medición: 778 objetos y 6 materiales, y entre 174 y 400 objetos a la vista según hacia dónde se mire. Antes de este cambio eran 1189 objetos y 52 materiales. El bosque entero suma unos 145 000 triángulos, y unos 175 000 con una horda grande; solo se dibuja la parte que se ve.

El inicio tiene un centenar de objetos y como mucho cuatro luces encendidas a la vez, y deja de dibujarse detrás de Perfil y Ajustes.

Al medir, anotar modelo de teléfono, versión de Android, CPU, GPU, memoria, tiempo de carga y temperatura.

## Qué falta, por prioridad

1. Abrir el proyecto en Unity, dejar que importe los recursos y mirar si la consola muestra errores en los sombreadores. Comprobar también que el icono aparece en `Project Settings > Player > Icon`. Es el mayor riesgo de lo que hay hoy.
2. Generar un APK, instalarlo en un teléfono real y medir el rendimiento del bosque y del inicio.
3. Revisar las 56 preguntas de Trivia y las 150 decisiones de ¿Qué prefieres?. Sin eso, los dos juegos no aparecen en la versión final.
4. Escuchar los sonidos y ajustar los que no convenzan.
5. Ajustar dificultad, costes, espera inicial y cuánto miedo da con personas jugando, también de 13 años.
6. Escribir las 294 preguntas de Trivia que faltan para las 350 previstas.
7. Resolver países, clasificación y consentimiento antes de integrar Firebase o recoger datos.
