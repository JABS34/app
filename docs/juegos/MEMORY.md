# Memory

**Aprobada el 22 de diciembre de 2026 y programada.** Las cifras son provisionales. Se comprobó en simulación; falta probarlo en un teléfono.

## Reglas

- Tablero de cartas boca abajo. Se destapan dos; si forman pareja, quedan resueltas. Si no, se tapan a los 0,9 s.
- El nivel termina al resolver todas.
- El reloj empieza con la primera carta y se detiene en la pausa, que esconde el tablero.
- Si se acaba el tiempo con alguna pareja hecha, se puede [seguir](../MONETIZACION.md) con un anuncio o un billete, hasta tres veces. Se suma un 40 % del tiempo del nivel, 20 segundos como mínimo.
- Dos, cuatro, seis y ocho parejas seguidas se celebran.
- Un intento cuenta como fallo solo si la carta elegida, o la pareja de la primera, ya se había visto. Descubrir cartas nuevas no penaliza.

| Nivel | Tablero | Tiempo |
| --- | --- | --- |
| 1 a 5 | 2 × 3, 3 × 4, 4 × 4, 4 × 5 y 5 × 6 | Sin límite |
| 6 a 9 | De 3 × 4 a 5 × 6 | 7 s por pareja: 42, 56, 70 y 105 s |
| 10 en adelante | 5 × 6 | Un 8 % menos en cada nivel, hasta 60 s |

El límite se puede quitar en la portada. Los niveles y los récords de cada opción van aparte.

## Contenido

15 dibujos originales, hechos en `art/icons/build_icons.js`. Cada uno tiene una silueta distinta; el color solo ayuda.

## Progresión y datos

Nivel más alto, y mejor tiempo y menos fallos por tamaño. Se puede repetir cualquier nivel ya superado. Un nivel perdido o abandonado no cambia los récords. Todo se guarda en el dispositivo y no da COINS.

## Criterios de aceptación

| Criterio | Estado |
| --- | --- |
| Todas las parejas existen y el reparto cambia en cada partida | Con pruebas |
| Tocar una tercera carta mientras se comparan dos no hace nada | Con pruebas |
| Con movimiento reducido, las cartas cambian sin girar | Simulado |
| En 5 × 6 cada carta mide al menos 48 dp en una pantalla de 360 dp de ancho | Miden 59 dp según el diseño; falta comprobarlo en un teléfono |
