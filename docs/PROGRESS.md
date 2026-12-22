# Progreso de BERNEOX

Actualizado: 2026-12-22

## Cómo leer este documento

- **Simulado**: comprobado con `tools/playtest`, que ejecuta las escenas y los scripts reales sobre un sustituto propio del motor. No es Unity: no mide rendimiento ni reproduce sus gráficos o su física exactos.
- **Compilado**: el código compila contra las bibliotecas de Unity 6000.6.5f1 sin errores.
- **Sin comprobar**: necesita el Editor de Unity o un teléfono. Desde el 27 de octubre nada se ha abierto en Unity ni se ha instalado en Android.

## Qué hay hecho

| Parte | Estado |
| --- | --- |
| Catálogo con apertura animada, tema oscuro y claro, movimiento reducido, perfil, logros y ajustes | Simulado |
| Jugar abre Zombie Survival, y se vuelve al catálogo con confirmación | Simulado |
| Recolectar madera, piedra, fibra, chatarra y comida; los recursos vuelven a crecer | Simulado |
| Mochila de 12 espacios, barra rápida, soltar objetos, desgaste y reparación de armas | Simulado y con pruebas |
| Seis recetas; hacha, martillo y arco necesitan el banco | Simulado y con pruebas |
| Pared, pared con hueco, puerta, techo y barricada, con vista previa, giro y ajuste a la cuadrícula | Simulado y con pruebas |
| Hordas con tres tipos de zombi y 3 minutos entre el final de una y el inicio de la siguiente | Simulado y con pruebas |
| Pausa, reinicio con confirmación, resultados y récords en el dispositivo | Simulado y con pruebas |
| Modelos, animaciones, iconos y texturas originales | Exportados; sin comprobar en Unity |
| COINS, cuentas, Firebase, anuncios y compras | No implementados |
| 37 efectos, 2 músicas y ambiente nocturno, con ajustes para quitarlos | Simulado; **nadie los ha escuchado todavía** |
| Reflex, con ritmo normal y tranquilo, récords y perfil propio | Simulado y con pruebas |
| Memory, con cinco tableros, niveles con límite de tiempo opcional y récords | Simulado y con pruebas |
| Trivia, con siete temas, reloj opcional, explicaciones y letra grande | Simulado y con pruebas; 35 preguntas de 350, **sin revisar por una persona** |
| ¿Qué prefieres? | Solo especificación aprobada; el catálogo lo marca «En planes» |

## Comprobaciones del 22 de diciembre

- Pruebas de reglas: 63 de 63.
- Compilación de los scripts del juego y del Editor: sin errores.
- Visita completa simulada (catálogo, partida, refugio, derrota, resultados, reinicio y vuelta): sin fallos.
- Situaciones concretas simuladas (sesión `cases`): sin fallos.
- Reflex, Memory y Trivia simulados con tres semillas cada uno, en tema oscuro y claro y en pantalla larga y corta: sin fallos.
- Preguntas de Trivia: el dato de cada una se contrastó con una búsqueda en la fuente que se cita. No sustituye a la revisión de una persona.
- Sonidos: medidos el volumen, lo que queda en un altavoz de teléfono, los cortes y las uniones de los bucles. La medida no dice si gustan.
- Partidas largas simuladas: el jugador automático cayó en la horda 10 con la semilla 1 y en la 8 con la semilla 2. Orienta sobre la dificultad, no sustituye a personas jugando.
- Interfaz a 2400 × 1080, 1080 × 2340 y 1080 × 1920: ningún texto cortado ni control solapado en las pantallas revisadas.

## Rendimiento

No hay medidas en un dispositivo. El documento maestro pide al menos 30 FPS de media durante 10 minutos en un teléfono de gama baja (AC22).

Objetivos **propuestos** para la primera medición:

| Medida | Gama baja | Gama media |
| --- | --- | --- |
| Fotogramas por segundo, media de 10 minutos | 30 | 60 |
| Memoria total | menos de 700 MB | menos de 900 MB |
| Carga de la partida desde el catálogo | menos de 8 s | menos de 4 s |
| Llamadas de dibujo por fotograma | menos de 200 | menos de 300 |

Ya aplicado: un solo material para los modelos nuevos, dos niveles de detalle en los árboles, detalles pequeños ocultos a 38 m, zombis reutilizados, consultas de física sin memoria nueva y límite de 25 zombis a la vez.

Conteo estático de la escena al empezar, que no equivale a una medición: 1189 objetos y 52 materiales. Mirando al poblado hay 503 objetos a la vista con 34 materiales. Los edificios antiguos son el primer lugar donde ahorrar. Los personajes tienen entre 1072 y 1444 triángulos, y los árboles cercanos entre 208 y 868.

Al medir, anotar modelo de teléfono, versión de Android, CPU, GPU, memoria, tiempo de carga y temperatura.

## Qué falta, por prioridad

1. Abrir el proyecto en Unity, dejar que importe los recursos, revisar la consola y jugar una partida en Play.
2. Escuchar los sonidos y ajustar los que no convenzan.
3. Generar un APK, instalarlo en un teléfono real y medir el rendimiento.
4. Ajustar dificultad, costes y espera inicial con personas jugando.
5. Resolver países, clasificación y consentimiento antes de integrar Firebase o recoger datos.
6. Sustituir los edificios del poblado, hechos con piezas sueltas, por modelos con el mismo estilo que el resto.
7. Revisar las 35 primeras preguntas de Trivia y escribir las 315 que faltan.
8. Programar ¿Qué prefieres? y reunir sus 150 decisiones.
