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
| Sonido y música | No implementados |
| Reflex, Memory, Trivia y ¿Qué prefieres? | Solo especificación propuesta; el catálogo los marca «En planes» |

## Comprobaciones del 22 de diciembre

- Pruebas de reglas: 35 de 35.
- Compilación de los scripts del juego y del Editor: sin errores.
- Visita completa simulada (catálogo, partida, refugio, derrota, resultados, reinicio y vuelta): sin fallos.
- Situaciones concretas simuladas (sesión `cases`): sin fallos.
- Partidas largas simuladas: el jugador automático cayó en la horda 10 con la semilla 1 y en la 11 con la semilla 2. Orienta sobre la dificultad, no sustituye a personas jugando.
- Interfaz a 2400 × 1080 y 1080 × 2340: ningún texto cortado ni control solapado en las pantallas revisadas.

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
2. Cambiar el nombre de empresa (`DefaultCompany`) y el identificador de Android, que siguen siendo los de la plantilla. Ver `DECISIONES_PENDIENTES.md`.
3. Generar un APK, instalarlo en un teléfono real y medir el rendimiento.
4. Ajustar dificultad, costes y espera inicial con personas jugando.
5. Añadir sonido y música.
6. Resolver público, clasificación y consentimiento antes de integrar Firebase, anuncios o compras.
7. Sustituir los edificios del poblado, hechos con piezas sueltas, por modelos con el mismo estilo que el resto.
8. Aprobar la especificación de Reflex y desarrollarlo.
