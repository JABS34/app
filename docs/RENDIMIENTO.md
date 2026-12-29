# Velocidad, caché y pruebas de carga

Actualizado: 2026-12-28. Las reglas que el propietario pidió tener siempre presentes, y cómo queda cada una en BERNEOX. **Nada se ha medido todavía en un teléfono ni en la nube.**

Al dictarlas, algunas palabras se entendieron así: «Bradley» es Brotli, «AFIP» es AVIF, «Opus Telemetry» es OpenTelemetry y «load code» es prueba de carga.

## La tecnología

**BERNEOX sigue en Unity.** Es un juego 3D ya hecho; pasarlo a React Native sería empezar de cero, y Expo Go no puede abrir Unity ni los anuncios y compras de Google. Ya tiene servidor y base de datos propios: Firebase Functions y Firestore.

Para las **apps nuevas**, React Native con Expo es la opción de partida. Está anotado en `CLAUDE.md` y en el plugin de reglas del propietario.

## Las reglas, una por una

### Lo que se ve

| Regla | Aquí | Cómo |
| --- | --- | --- |
| Esqueleto de carga | Hecho | Cada juego y el inicio tienen el suyo: `UiSkeleton.cs` |
| Imágenes WebP o AVIF | No encaja | Son formatos para la web y el procesador tendría que descomprimirlos. En un juego se usa ASTC, que la tarjeta gráfica lee comprimido. Ya está puesto |
| Listas largas virtualizadas | Hecho | De los 20 niveles del pase solo existen las filas que caben: `RecycledList.cs` |
| Sin renderizados innecesarios | Hecho | Lienzos separados, las páginas quietas se dibujan la mitad de veces y el claro en 3D se apaga cuando algo lo tapa. Detalles en [PROGRESS.md](PROGRESS.md#rendimiento) y, lo último, [abajo](#lo-nuevo-no-pesa) |
| Responder al instante y corregir si falla | Hecho donde es seguro | Lo gratis (estilos, récords, premios de los días, billetes que se usan) se guarda en el teléfono y se ve al momento, sin esperar a nadie: no hay nada que corregir. Comprar **siempre** espera al servidor |
| Nada que sobre dentro de la app | A medias | No hay dibujos ni sonidos sin usar. Sobran cuatro paquetes de Unity (navegación, control de versiones, línea de tiempo y programación visual) y el tutorial de la plantilla: se quitan con Unity abierto, para ver que todo sigue igual |
| Código dividido por página | Hecho a la manera de Unity | Cada juego es una escena que se carga al entrar y se suelta al salir |
| Scripts de terceros después | Hecho | Los anuncios de Google se preparan cuando el inicio ya se ve y no hay premios que recoger, nunca al abrir la app |
| Render en servidor o compilación | No encaja | No es una web. Lo parecido, dejar preparados modelos y texturas al compilar, ya se hace |
| Fuentes propias y pocos grosores | Hecho | Dos familias dentro de la app, tres archivos |
| Estáticos en CDN y en caché | No encaja | Todo viaja dentro de la app y se abre sin conexión. La descarga la reparte Google Play |
| Brotli | No encaja | Las respuestas del servidor ocupan unos 100 bytes: comprimidas ocuparían más |

### Peticiones

| Regla | Aquí | Cómo |
| --- | --- | --- |
| Sin llamadas duplicadas | Hecho | La tienda no vuelve a preguntar en 5 minutos. En el servidor, un mismo pago que llega varias veces a la vez se pregunta a Google una sola vez |
| Retardo en búsquedas | No encaja | No hay buscador en la app |
| Resultados por páginas | Hecho donde hace falta | La app no pide listas. El repaso de los pagos sin terminar los lee por páginas |
| En paralelo lo independiente | Hecho | |

### Servidor y datos

| Regla | Aquí | Cómo |
| --- | --- | --- |
| Consultas N+1 | Revisado | Cada petición lee una cuenta por su nombre. La app pedía un permiso a Google por cada pago sin terminar; ahora pide uno para todos |
| Índices y consultas | Revisado | Solo se busca por un dato: qué pagos están sin terminar. Ese tiene índice; a los demás se les quitó, porque cada índice que no se usa encarece cada escritura: `firestore.indexes.json` |
| Solo las columnas necesarias | Hecho | Al sumar un pago se lee solo de quién es, y en el repaso solo lo que falta por avisar |
| Pool de conexiones | Hecho | Cada instancia abre una conexión con Firestore y otra con Google y las comparte |
| Servidor cerca de los datos | Hecho | Los dos en `europe-west1`, escrito en `firebase.json` y en `src/index.js` |
| Varias instancias | Hecho | Google reparte entre 0 y 20 instancias, con 80 peticiones a la vez en cada una. El tope evita una factura sorpresa |
| Estrategia de caché | Hecho | Abajo |
| Trabajo lento en cola | Hecho | Abajo |

### Saber qué pasa

| Regla | Aquí | Cómo |
| --- | --- | --- |
| Peticiones lentas con OpenTelemetry | Hecho | Se escriben solo las que pasan de 1 segundo o fallan, con cada paso y su tiempo. Sin datos del jugador |
| Velocidad de usuarios reales | Empieza al publicar | Google Play la mide sin añadir nada a la app: [cuánto tarda en abrirse](https://developer.android.com/topic/performance/launch-time) y [cuántas partidas van a menos de 20 imágenes por segundo](https://developer.android.com/games/optimize/vitals/slow-session). Se ve en Play Console, en Android vitals. La app avisa además a Android de cuándo ya se puede usar, para medirlo en un teléfono de pruebas |
| Prueba de carga | Hecho | Abajo |

## Estrategia de caché

| Qué | Dónde | Cuánto dura | Qué lo renueva |
| --- | --- | --- | --- |
| Precios y billetes comprados | En la app | 5 minutos | Comprar, un pago pendiente, cambiar de cuenta o borrarla |
| Billetes, puntos, estilos y récords | En el teléfono | Siempre | Cada partida |
| Modelos, iconos y sonidos usados | Memoria de la app | Mientras se usan | Cambiar de juego, o el aviso de poca memoria |
| Certificados con los que Google firma quién es el jugador | Memoria del servidor | Lo que diga Google, unas horas | Al caducar. Si Google no contesta en 3 segundos, se deja de esperar |
| Llamadas de cada cuenta o conexión | Memoria del servidor | 1 minuto | El minuto siguiente |

**Lo que no se guarda en caché, a propósito:** cuántos billetes hay en una cuenta y si un pago es válido. Una copia vieja podría dar o quitar algo pagado. Se lee cada vez, y es una sola lectura.

## Lo lento, en una cola

El jugador recibe su respuesta y esto se hace después:

| Trabajo | Cuándo | Por qué |
| --- | --- | --- |
| Avisar a Google de que la compra se entregó | Al momento, con 8 intentos cada vez más separados durante una hora | Google devuelve el dinero si nadie avisa en tres días. Antes dependía de que el teléfono volviera |
| Repasar los pagos que quedaron sin avisar | Cada 6 horas | Por si la cola tampoco pudo. Lo que falta se apunta junto al pago, así que no se olvida aunque el servidor se apague |

Borrar una cuenta ya no necesita la cola: los pagos nunca dicen de quién son, solo llevan un número al azar que se borra con ella.

BERNEOX no manda correos ni genera reportes. El día que lo haga, se añade un trabajo en `server/src/jobs.js` y va a la misma cola.

## Prueba de carga

Un público simulado que sube hasta que algo se rompe. Llama como lo haría la app: consultas, compras, pagos repetidos a la vez, cuentas falsas y datos mal escritos. Los jugadores usan billetes mientras tanto. Al final se cuentan los de cada cuenta uno a uno, y solo se reenvían los pagos que nadie contestó: así, si algo se pierde, se ve. Google está imitado, con la espera que suele tener.

| Llamadas por segundo | Solo el servidor, 1 instancia | Con la base de datos simulada, 2 instancias |
| --- | --- | --- |
| 800 | Bien: 95 de cada 100 en menos de 0,17 s | Bien: menos de 0,19 s |
| 1600 | Bien | Bien: menos de 0,23 s |
| 3200 | Bien: menos de 0,17 s | **Se rompe**: atiende unas 1800 y la espera pasa de 5 s |
| 6400 | Bien: menos de 0,22 s | |
| 12 800 | **Se rompe**: atiende unas 4100, corta 293 y pide a otras 2917 que vuelvan luego | |

Ni rompiéndose se perdió nada: 17 641 pagos y 59 519 billetes usados, **0 cuentas mal**. Cada instancia llegó a usar 281 MB.

**Son cifras de un solo ordenador que hace de todo a la vez**, con el emulador de la base de datos. Sirven para encontrar fallos y comparar, no para prometer cuántos jugadores caben en la nube.

Como cada jugador llama al servidor un par de veces por visita, y solo si ha entrado con Google, 1600 llamadas por segundo son muchísimas más de las que hará falta atender al principio.

Lo que rompió, y ya está arreglado:

| Qué pasaba | Arreglo |
| --- | --- |
| Comprar billetes después del pase dorado **borraba el pase** | Se escribe solo lo que cambia. Hay una prueba para que no vuelva |
| Un servidor llegó a usar 281 MB y tenía permiso para 256: Google lo habría apagado con todos dentro | Ahora tiene 512 |
| El mismo pago enviado dos veces a la vez tardaba de 2 a 3 segundos, porque cada envío bloqueaba la cuenta | Se suma sin bloquear nada: menos de 0,3 segundos |

Cómo repetirla: [server/README.md](../server/README.md).

El 28 de diciembre se repitió. Solo el servidor aguanta lo mismo: 6400 bien y se rompe a 12 800, con 13 995 pagos y **0 cuentas mal**. Con la base de datos simulada y el ordenador libre, también lo mismo: 1600 bien y se rompe a 3200, con 3470 pagos y 5624 billetes usados, y **0 cuentas mal**. Con el ordenador ocupado en otras cosas se rompía mucho antes, así que hay que hacerla siempre a solas. El programa del servidor no ha cambiado.

### Las salas de las partidas en línea

Parejas simuladas que abren una sala, juegan a la vez y esperan a saber cómo acabó el otro, avisando cada 3 segundos como el teléfono. 29 de diciembre de 2026.

| Parejas a la vez | Solo el servidor, 1 instancia | Con la base de datos simulada, 2 instancias |
| --- | --- | --- |
| 200 | | Bien: 95 de cada 100 en menos de 0,1 s |
| 1000 | | Bien: menos de 0,25 s |
| 1500 | | **Se rompe**: la espera llega a 8 s |
| 5000 | Bien: 1 milésima | |
| 10 000 | Bien: menos de 0,15 s | |

Hasta que se rompe, **ninguna pareja se quedó sin saber el resultado**. Cada instancia usó 272 MB y tiene 512. Son cifras de este ordenador, no de la nube. Si se rompiera, la partida no se para: el teléfono nunca espera a la conexión para jugar.

Se repite con `npm run load:rooms` en `server/`.

## Lo nuevo no pesa

La primera persona dibuja algo menos que la vista desde atrás, medido con el simulador (sesión `load`): de día, 116 mil triángulos frente a 127 mil, y en el bosque 121 mil frente a 127 mil. Las manos solo se cargan si alguien entra en esa vista.

Cuando algo se mueve, Unity vuelve a montar todo lo que comparte lienzo con ello. Los poderes de Memory y los farolillos de Trivia hacían montar de nuevo páginas enteras que estaban quietas. Ahora lo que se mueve tiene su propio lienzo.

| Piezas de pantalla rehechas en cada imagen | Antes de lo nuevo | Con lo nuevo | Arreglado |
| --- | --- | --- | --- |
| Trivia | 19 | 61 | 27 |
| Memory | 45 | 73 | 38 |
| Inicio, con el pase | 28 | 35 | 22 |
| Inicio, con las misiones | | 27 | 17 |
| Piano y ¿Qué prefieres? | 12 y 26 | 12 y 23 | 12 y 22 |

En Memory, además, las parejas ya encontradas se quedan quietas en lugar de moverse sin parar. El bosque no ha cambiado: de día se revisan los mismos 402 objetos y se dibujan los mismos 128 000 triángulos. **Son cuentas del simulador**: dicen cuánto trabajo hay, no cuánto tarda un teléfono.

## Seguridad

Los cinco fallos más comunes de las apps hechas con IA, y la prueba de cada uno:

| Fallo | Aquí | Prueba |
| --- | --- | --- |
| Claves secretas en la app o en Git | No hay | Se buscó en todo el historial: solo claves de ejemplo. Si se cuela un secreto de Google, la compilación se detiene |
| Quien entra ve los datos de otros | No puede | Con la base de datos simulada, ni quien ha entrado puede leer o escribir, ni siquiera su propia cuenta: `firestore.test.js` |
| El precio o lo comprado lo decide el teléfono | No | Pagar 5 billetes y pedir 9999, el pase o la cuenta de otro da 5 billetes: `tickets.test.js` |
| Datos sin comprobar | Se comprueban | 960 mensajes raros: ninguno rompe nada ni da nada |
| Sin límite de llamadas | Hay | 30 por minuto y cuenta. A quien no tiene cuenta se le contesta que no sin tocar la base de datos ni Google Play |

Los estilos del camino de los días no se venden ni salen en el pase, y el servidor no sabe darlos. Los nombres de «¿Cuánto me conoces?» no se guardan en ningún sitio: el simulador los busca en todo lo guardado.

**Lo que queda, y por qué:** cambiar la fecha del teléfono trae misiones nuevas, aunque hay que jugarlas igual; sin cuenta obligatoria no se puede evitar, y nada de eso se paga. Quien llama sin cuenta no tiene un límite propio, solo el tope de 20 instancias: limitar por dirección dejaría fuera a gente que comparte la misma red del móvil.

Las copias de seguridad de la base de datos están escritas paso a paso en [server/README.md](../server/README.md#copias-de-seguridad). Todavía no hay ninguna, porque el servidor no está en marcha.

## Agentes que buscan errores

Cuatro agentes miraron la app desde cuatro sitios distintos. Lo importante está arreglado y tiene una prueba para que no vuelva.

| Dónde miró | Fallos | Los peores |
| --- | --- | --- |
| Servidor de pagos | 13 | En un teléfono con dos cuentas, los billetes que gastaba una se le quitaban a la otra. Quien pasaba de 100 000 puntos del pase no podía comprar. Si el servidor se apagaba justo después de un pago, nadie avisaba a Google |
| Velocidad en el teléfono | 13 | El claro en 3D se montaba de golpe al abrir la app y se seguía dibujando debajo del pase y de la tienda |
| Reglas de los juegos y del pase | 9, dos ya vistos en el servidor | Tras borrar los récords, la partida siguiente no daba puntos. Borrarlos permitía cobrar el mismo reto muchas veces. En Memory, desde el nivel 10, a veces se veía moverse la carta equivocada |
| Pantallas, tocando al azar | 11, y 3 ya vistos en las reglas | En un plegable abierto, casi todas las páginas tenían botones fuera o tapados. Un doble toque cuando fallaba un anuncio gastaba un billete. El premio no se ofrecía a quien abría el pase nada más volver. Saltando todas las decisiones se ganaban puntos del pase |

El que toca al azar se ha quedado en el proyecto: `tools/playtest -- monkey 7` juega sin leer, con dobles toques, dos dedos, pantallas que cambian de forma y la app que se cierra a medias, y tras cada paso comprueba que no se pierda nada. `finds` repite cada fallo encontrado para que no vuelva, y `look` dibuja todas las páginas en cinco tamaños de pantalla. Van 121 visitas y unos 36 000 pasos. En las 12 últimas, con todo arreglado, no se rompió nada.

También jugaron miles de partidas simuladas con personas inventadas, una principiante, una normal y una buena. De ahí salieron tres cambios: «La cucaracha», «Para Elisa» y «Claro de luna» empiezan más despacio, Memory sigue subiendo hasta el nivel 40 y, sin límite de tiempo, ya no baja de 30 cartas a 12 en el nivel 6.

En Trivia se dejó una cosa como estaba: en unas 15 de cada 100 partidas no sale ninguna pregunta difícil. Las preguntas son totalmente al azar, como pidió el propietario, y lo que sube siempre es la prisa: de 20 segundos a 12.

