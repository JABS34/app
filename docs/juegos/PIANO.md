# Piano

**Pedido por el propietario el 23 de diciembre de 2026, en lugar de Reflex, y programado.** Las cifras son provisionales. Se comprobó en simulación; falta oírlo y probarlo en un teléfono.

## Reglas

- Cuatro carriles. Las teclas bajan con la música y se toca cada una cuando su marca llega a la línea. **La nota suena al tocarla**: si se toca a tiempo, la melodía sale entera; la mano izquierda acompaña sola.
- Tocar donde no hay ninguna tecla, o dejar que una se escape, es un fallo.
- Las teclas largas se mantienen: dan puntos mientras el dedo sigue. Soltarlas antes no es un fallo.
- La música espera al primer toque, también después de una pausa o de perder una vida. Nunca hay una cuenta atrás que pille con el dedo lejos.
- Al acabar la canción se da otra vuelta, más rápida. Desde la segunda aparecen dos teclas a la vez.

| Ritmo | Velocidad | Fallos | Teclas dobles |
| --- | --- | --- | --- |
| Normal | Empieza en la de la canción y sube un 12,5 % por vuelta, hasta 2,2 veces | Uno y se acaba | Desde la segunda vuelta |
| Tranquilo | Tres cuartos de la de la canción | Tres vidas | No |

Puntos: 10 por tecla, 10 más si se toca justo en la línea (a menos de 0,11 s) y hasta 10 por racha de teclas justas.

## Progresión

- Cada vuelta da una estrella. A partir de la tercera, en Normal, cada vuelta cambia una estrella por una corona, hasta tres.
- Las canciones se abren con estrellas de cualquiera de las anteriores. Hay tres abiertas desde el principio.
- Al terminar se dice cuánto faltó para lo siguiente y, si se abrió una canción, el botón principal lleva a ella.
- Cinco medallas propias y un reto diario. Todo se guarda en el dispositivo y no da COINS.

## Canciones

Todas son de dominio público: el último de sus autores murió en 1907. Los arreglos se escribieron para BERNEOX, en `Scripts/Core/Piano/PianoSongs.cs`. No hay grabaciones de nadie.

| Canción | Autor | Se abre con |
| --- | --- | --- |
| Himno a la alegría | Beethoven (1770-1827) | Abierta |
| Para Elisa | Beethoven | Abierta |
| Cascabeles | Pierpont (1822-1893) | Abierta |
| Minueto en sol | Petzold (1677-1733) | 2 estrellas |
| Greensleeves | Tradicional inglesa, siglo XVI | 4 |
| En la gruta del rey de la montaña | Grieg (1843-1907) | 6 |
| El lago de los cisnes | Chaikovski (1840-1893) | 9 |
| Preludio en do | Bach (1685-1750) | 12 |
| La primavera | Vivaldi (1678-1741) | 15 |
| Can-can | Offenbach (1819-1880) | 18 |
| Canon en re | Pachelbel (1653-1706) | 21 |
| Marcha turca | Mozart (1756-1791) | 24 |

Una canción actual necesita licencia del autor y, si se usa una grabación, también de la discográfica. No añadir ninguna sin ese permiso por escrito.

## Sonido

`art/audio/build_audio.py` fabrica 18 notas, una cada tres semitonos; el resto se obtiene cambiando la velocidad. El ajuste **Efectos** apaga las notas que se tocan y **Música** apaga la mano izquierda. El búfer de audio del proyecto pasó de 1024 a 512 muestras para que la nota responda antes al dedo: con 48 000 muestras por segundo son unos 11 ms por búfer en vez de 21.

## Criterios de aceptación

| Criterio | Estado |
| --- | --- |
| La melodía suena con los dedos y nunca se adelanta a ellos | Con pruebas y simulado |
| Las 12 canciones cuadran con sus compases y ninguna pide lo imposible: dos teclas seguidas nunca caen en el mismo carril ni más cerca de lo que un dedo puede seguir | Con pruebas |
| Un fotograma lento no hace perder una tecla: la música avanza 0,1 s como mucho en cada uno | Escrito así; falta verlo en un teléfono |
| La pausa detiene la música y al volver se espera al dedo | Con pruebas y simulado |
| Se distingue una tecla fallada sin ver el rojo: lleva una cruz | Simulado |
| La nota se oye menos de 100 ms después de tocar | **Falta medirlo en un teléfono** |
| Las canciones se reconocen y gustan | **Nadie las ha oído todavía** |
