# Piano

**Pedido por el propietario el 23 de diciembre de 2026, en lugar de Reflex, y programado.** Las cifras son provisionales. Se comprobó en simulación; falta oírlo y probarlo en un teléfono.

## Reglas

- Cuatro carriles. Las teclas bajan con la música y se toca cada una cuando su marca llega a la línea. **La nota suena al tocarla**: si se toca a tiempo, la melodía sale entera; la mano izquierda acompaña sola.
- Tocar donde no hay ninguna tecla, o dejar que una se escape, es un fallo.
- Las teclas largas se mantienen: dan puntos mientras el dedo sigue. Soltarlas antes no es un fallo.
- Al fallar tras 12 teclas o más se puede [seguir con un anuncio o un billete](../MONETIZACION.md), hasta tres veces, desde la tecla fallada. Cuenta para el mismo récord.
- A las 10, 25, 50 y 100 teclas seguidas se celebra la racha.
- La música espera al primer toque, también después de una pausa o de perder una vida. Nunca hay una cuenta atrás que pille con el dedo lejos.
- **La canción empieza lenta y acelera con cada metro del camino**, nunca de golpe y **sin tope**: tarde o temprano es demasiado rápida para cualquiera. Lo pidió el propietario el 28 de diciembre de 2026. El rayo junto a las vidas dice a qué velocidad va.
- Lo que manda es **lo lejos que se llega**: el camino cuenta los metros, y unos banderines marcan el récord de esa canción.
- Al acabar la canción se da otra vuelta. Desde la segunda aparecen dos teclas a la vez.

| Ritmo | Velocidad | Fallos | Teclas dobles |
| --- | --- | --- | --- |
| Normal | Empieza al 60 % de la de la canción. Cada paisaje suma un 5 % y 0,27 teclas por segundo | Uno y se acaba | Desde la segunda vuelta |
| Tranquilo | Empieza al 50 %. Cada paisaje suma un 1,5 % y 0,09 teclas por segundo | Tres vidas | No |

Con una canción normal, en teclas por segundo: 1,8 al empezar, 3,5 en el quinto paisaje, 5,2 al completar el mapa y 8,5 al dar la segunda vuelta. Partidas simuladas en ritmo Normal, a media tabla:

| Quién juega | Hasta dónde llega | Cuánto dura |
| --- | --- | --- |
| Principiante | Al segundo paisaje | 22 s |
| Normal | Al cuarto | 53 s |
| Bueno | Al séptimo; 6 de cada 10 logran las tres estrellas | 86 s |
| Muy bueno | Completa el mapa y sigue | 113 s |
| Experto | Mapa y medio; 1 de cada 9 da dos vueltas | 134 s |

Son jugadores inventados: hay que confirmarlo con personas.

Puntos: 10 por tecla, 10 más si se toca justo en la línea (a menos de 0,11 s) y hasta 10 por racha de teclas justas.

### La Fiebre

- La línea se llena de luz al tocar bien. Cuando está llena, la siguiente tecla fuerte de la música **enciende el teclado**: durante unos compases todo vale el doble y cada nota suena también más aguda.
- Un fallo durante la Fiebre la apaga, pero **no acaba la canción**. Aguantarla entera da 100 puntos más.
- Cada Fiebre pide un poco más de luz que la anterior, hasta el doble.
- No hay ningún botón que buscar: las manos siguen en las teclas y el fuego entra con la música.
- **Teclas doradas**: una en cada trozo de la melodía, siempre en su nota más alta. Tocada justo en la línea da 30 puntos, mucha luz, y alarga la Fiebre un compás. Nunca salen por suerte: quien aprende una canción aprende dónde está su oro.
- Las estrellas y las coronas solo cuentan vueltas: la Fiebre da puntos, no las acerca.

### El camino

El propietario lo pidió el 28 de diciembre de 2026: el piano se toca en un camino en 3D que cruza ocho paisajes. Ese mismo día pidió que fueran **un solo mapa**, sin cortes.

| Orden | Paisaje | Qué se ve |
| --- | --- | --- |
| 1 | La ciudad | Noche de neones, toldos, árboles con luces y guirnaldas de lado a lado |
| 2 | El bosque | Pinos, helechos y setas que brillan entre la niebla |
| 3 | El puente | Un puente rojo sobre el mar al atardecer, con barcos |
| 4 | La nieve | Pinos nevados, faroles, montañas y aurora boreal |
| 5 | Los guayacanes | Un valle de árboles amarillos en flor, como los del sur de Ecuador, con globos |
| 6 | El cañón | Roca roja, arcos de piedra y cactus |
| 7 | El arrecife | El fondo del mar, con corales, peces y medusas |
| 8 | Las estrellas | Nubes, planetas, islas que flotan y arcos de luz |

- **Es un único terreno continuo.** No hay puertas ni cortes: cada paisaje se va convirtiendo en el siguiente a lo largo de un buen trecho, con piezas propias de ese paso. La última calle tiene casas con jardín y detrás los primeros árboles; los pinos se inclinan hacia la playa; la otra orilla ya tiene hielo; la nieve se derrite y se abre el primer guayacán; el valle se seca; bajo las rocas rojas hay una playa con palmeras y el camino entra derecho en el agua; el mar termina hacia arriba, en columnas de cristal con estrellas, y de las nubes asoman los primeros tejados. También cambian poco a poco la luz, la niebla y el horizonte.
- En el paso al arrecife el mar se abre en dos paredes y luego se cierra sobre el camino. Al subir a las estrellas vuelve a abrirse.
- Cada paisaje mide entre 12 y 22 segundos de música a su ritmo, y pasa más deprisa cuanto más se avanza. Después del octavo se vuelve a la ciudad y empieza otra vuelta al mapa.
- Las piezas se levantan del suelo al acercarse, como un libro desplegable, y se mueven un poco con el pulso de la canción. El siguiente paisaje ya se ve al fondo antes de llegar.
- Un letrero dice el nombre. Los paisajes vistos y el récord de metros quedan apuntados y se cuentan en el perfil. Al terminar se dice cuántas teclas faltaron para ver el siguiente si es uno nuevo.
- Los paisajes **no se compran ni cambian la dificultad**: se ven tocando.
- El dedo acierta donde ve la tecla: la perspectiva del dibujo y la del toque salen de la misma cuenta (`PianoLens`), con pruebas. La tecla más lejana que se puede tocar mide más de 48 dp de ancho.
- Con **Reducir movimiento** el camino no corre: la cámara se queda quieta y se pasa de un paisaje a otro con un cambio de niebla.
- La velocidad también se ve: las luces de los bordes dejan una estela cada vez más larga.
- El suelo tiene grano, relieve y charcos, y el fondo del arrecife, luz de agua que se mueve. Qué recibe cada teléfono: [IMAGEN.md](../IMAGEN.md).
- Solo existe el trozo de camino que se ve. Las piezas se hacen con `art/blender/road.py` y comparten un único dibujo de 1024 × 1024.

## Progresión

- Cada vuelta da una estrella. A partir de la tercera, en Normal, cada vuelta cambia una estrella por una corona, hasta tres.
- Las canciones están en siete álbumes. Se elige el álbum en una fila que se desliza y se abren con estrellas de cualquiera de las anteriores. Hay diez abiertas desde el principio y al menos una en cada álbum.
- Al terminar se dice cuánto faltó para lo siguiente y, si se abrió una canción, el botón principal lleva a ella.
- Cinco medallas propias y misiones de hoy. Todo se guarda en el dispositivo y no da COINS.

## Canciones

**Ninguna tiene derechos de autor vigentes.** Son 52 y cumplen tres condiciones:

1. **La composición es de dominio público.** O es tradicional, o su autor murió en 1925 o antes. Se usó el plazo más largo que aplica un país importante 100 años desde la muerte del autor (México), para que valga en todas partes. Una prueba automática (`NobodyCanClaimAnySong`) impide añadir una que no lo cumpla.
2. **El arreglo es propio.** Se escribió para BERNEOX en `Scripts/Core/Piano/PianoSongs.cs`. No se copió ninguna partitura moderna: una edición o un arreglo reciente sí puede tener derechos.
3. **No hay ninguna grabación.** El sonido del piano lo fabrica `art/audio/build_audio.py`. Una grabación de Beethoven hecha el año pasado tiene dueño; las notas de Beethoven, no.

| Álbum | Canción | Autor | Estrellas para abrirla | Melodía |
| --- | --- | --- | --- | --- |
| Primeras notas | Himno a la alegría | Beethoven (†1827) | Abierta | De memoria |
| Primeras notas | Estrellita | Tradicional francesa | Abierta | De memoria |
| Primeras notas | Martinillo | Tradicional francesa | Abierta | De memoria |
| Primeras notas | Sinfonía de la sorpresa | Haydn (†1809) | 1 | De memoria |
| Primeras notas | Canción de cuna | Brahms (†1897) | 3 | Nota a nota |
| Del mundo | Cuando los santos marchan | Tradicional de Estados Unidos | Abierta | De memoria |
| Del mundo | Sakura | Tradicional japonesa | 2 | De memoria |
| Del mundo | Oh, Susana | Foster (†1864) | 3 | De memoria |
| Del mundo | Greensleeves | Tradicional inglesa | 4 | De memoria |
| Del mundo | Yankee Doodle | Tradicional de Estados Unidos | 5 | Leída |
| Del mundo | Auld Lang Syne | Tradicional escocesa | 7 | De memoria |
| Del mundo | Sublime gracia | Tradicional de Estados Unidos | 9 | Nota a nota |
| Para bailar | La cucaracha | Tradicional mexicana | Abierta | De memoria |
| Para bailar | El Danubio azul | Johann Strauss hijo (†1899) | 3 | Nota a nota |
| Para bailar | La paloma | Yradier (†1865) | 6 | Leída |
| Para bailar | The Entertainer | Joplin (†1917) | 14 | Nota a nota |
| Para bailar | Can-can | Offenbach (†1880) | 18 | De memoria |
| Navidad | Cascabeles | Pierpont (†1893) | Abierta | De memoria |
| Navidad | Noche de paz | Gruber (†1863) | Abierta | Nota a nota |
| Navidad | Oh, árbol de Navidad | Tradicional alemana | 2 | Leída |
| Navidad | Adeste fideles | Wade (†1786) | 4 | Nota a nota |
| Navidad | Al mundo paz | Mason (†1872) | 6 | Nota a nota |
| Navidad | Deck the Halls | Tradicional galesa | 8 | De memoria |
| Los clásicos | Para Elisa | Beethoven (†1827) | Abierta | De memoria |
| Los clásicos | Minueto en sol | Petzold (†1733) | 2 | De memoria |
| Los clásicos | Pequeña serenata nocturna | Mozart (†1791) | 6 | Leída |
| Los clásicos | Sinfonía número 40 | Mozart (†1791) | 10 | De memoria |
| Los clásicos | Preludio en do | Bach (†1750) | 12 | De memoria |
| Los clásicos | Jesús, alegría de los hombres | Bach (†1750) | 14 | De memoria |
| Los clásicos | La primavera | Vivaldi (†1741) | 15 | De memoria |
| Los clásicos | El otoño | Vivaldi (†1741) | 19 | Leída |
| Los clásicos | Canon en re | Pachelbel (†1706) | 21 | De memoria |
| Los clásicos | Marcha turca | Mozart (†1791) | 24 | De memoria |
| Los clásicos | El invierno | Vivaldi (†1741) | 27 | Leída |
| Gran orquesta | Canción del toreador | Bizet (†1875) | Abierta | Leída |
| Gran orquesta | La donna è mobile | Verdi (†1901) | 5 | Leída |
| Gran orquesta | Marcha nupcial | Mendelssohn (†1847) | 8 | Nota a nota |
| Gran orquesta | Brindis de La traviata | Verdi (†1901) | 11 | Nota a nota |
| Gran orquesta | La mañana | Grieg (†1907) | 13 | De memoria |
| Gran orquesta | Quinta sinfonía | Beethoven (†1827) | 16 | Nota a nota |
| Gran orquesta | Sinfonía del Nuevo Mundo | Dvořák (†1904) | 20 | Leída |
| Gran orquesta | Cabalgata de las valquirias | Wagner (†1883) | 23 | De memoria |
| Gran orquesta | Guillermo Tell | Rossini (†1868) | 26 | De memoria |
| Noche y misterio | Claro de luna | Beethoven (†1827) | Abierta | Nota a nota |
| Noche y misterio | En la gruta del rey de la montaña | Grieg (†1907) | 6 | De memoria |
| Noche y misterio | Gymnopédie número 1 | Satie (†1925) | 8 | Nota a nota |
| Noche y misterio | El lago de los cisnes | Chaikovski (†1893) | 9 | De memoria |
| Noche y misterio | Nocturno | Chopin (†1849) | 12 | Nota a nota |
| Noche y misterio | El hada de azúcar | Chaikovski (†1893) | 17 | De memoria |
| Noche y misterio | Toccata en re menor | Bach (†1750) | 22 | Nota a nota |
| Noche y misterio | Capricho número 24 | Paganini (†1840) | 28 | Nota a nota |
| Noche y misterio | El vuelo del moscardón | Rimski-Kórsakov (†1908) | 32 | De memoria |

«Melodía» dice cómo se comprobó: **Nota a nota** se comparó con una partitura antigua de [Mutopia](https://www.mutopiaproject.org/) convertida a notas; **Leída** se escribió mirando la partitura; **De memoria** se escribió de memoria y nadie la ha contrastado todavía. Todas están simplificadas para cuatro carriles, así que no son la pieza entera.

### Aviso que puede llegar aunque no haya motivo

YouTube y otras plataformas confunden a veces una melodía clásica con una grabación de otro. Si un vídeo del juego recibe un aviso, se responde que la obra es de dominio público y que la grabación es propia. Esto no es asesoría legal: antes de publicar conviene que alguien con ese oficio confirme la lista.

### Las que parecen libres y no lo son

| Canción | Por qué se dejó fuera |
| --- | --- |
| Korobéiniki | La melodía es libre, pero se asocia a Tetris, que la tiene registrada como marca sonora |
| Cielito lindo | Quirino Mendoza murió en 1957 |
| La cumparsita | Matos Rodríguez murió en 1948 |
| El cóndor pasa | Daniel Alomía Robles murió en 1942 |
| 'O sole mio | Su coautor, Mazzucchi, murió en 1972 |
| Romance anónimo | Se discute quién lo escribió |
| Adagio de Albinoni | Lo escribió Giazotto, que murió en 1998 |
| Cumpleaños feliz | Patty Hill murió en 1946 |
| Barras y estrellas | Sousa murió en 1932 |
| Bolero, Carmina Burana, Pedro y el lobo | Ravel, Orff y Prokófiev murieron en 1937, 1982 y 1953 |
| Guantanamera | Sus autores son del siglo XX |

Una canción actual necesita licencia del autor y, si se usa una grabación, también de la discográfica. No añadir ninguna sin ese permiso por escrito.

## Sonido

`art/audio/build_audio.py` fabrica 18 notas, una cada tres semitonos; el resto se obtiene cambiando la velocidad. El ajuste **Efectos** apaga las notas que se tocan y **Música** apaga la mano izquierda. El búfer de audio del proyecto pasó de 1024 a 512 muestras para que la nota responda antes al dedo: con 48 000 muestras por segundo son unos 11 ms por búfer en vez de 21.

## Criterios de aceptación

| Criterio | Estado |
| --- | --- |
| La melodía suena con los dedos y nunca se adelanta a ellos | Con pruebas y simulado |
| Las 52 canciones cuadran con sus compases y ninguna pide lo imposible: dos teclas seguidas nunca caen en el mismo carril ni más cerca de lo que un dedo puede seguir | Con pruebas |
| Un fotograma lento no hace perder una tecla: la música avanza 0,1 s como mucho en cada uno | Escrito así; falta verlo en un teléfono |
| La pausa detiene la música y al volver se espera al dedo | Con pruebas y simulado |
| Se recorren los ocho paisajes en los dos temas y con menos movimiento, y el dedo toca lo que ve | Con pruebas y simulado; **falta medir la velocidad en un teléfono** |
| Se distingue una tecla fallada sin ver el rojo: lleva una cruz | Simulado |
| La nota se oye menos de 100 ms después de tocar | **Falta medirlo en un teléfono** |
| Las canciones se reconocen y gustan | **Nadie las ha oído todavía** |
