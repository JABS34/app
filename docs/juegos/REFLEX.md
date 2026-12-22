# Reflex

**Aprobada el 22 de diciembre de 2026 y programada.** Las cifras son provisionales. Se comprobó en simulación; falta probarlo en un teléfono.

## Reglas

- En una cuadrícula de 3 × 3 aparecen símbolos. Se toca la señal, una diana, y se dejan pasar el triángulo, la cruz y el cuadrado.
- Hay 3 vidas. Tocar un símbolo falso o llegar tarde a la señal quita una. Tocar una casilla vacía no tiene efecto.
- Los 5 primeros grupos solo traen la señal. Después pueden aparecer hasta 3 símbolos falsos, y algunos grupos no llevan señal.
- Puntos: 100 por acierto, más hasta 100 por rapidez. Con 10 aciertos seguidos los puntos valen el doble hasta el siguiente fallo.

| Ritmo | Duración de la señal |
| --- | --- |
| Normal | Empieza en 1,2 s y baja un 8 % cada 10 aciertos, hasta 0,45 s |
| Tranquilo | Siempre 1,8 s |

Entre un grupo y el siguiente pasan de 0,45 a 0,9 s.

## Progresión y datos

Mejor puntuación, reacción media, precisión y racha, separadas por ritmo. La reacción y la precisión cuentan desde 10 aciertos en una partida. Todo se guarda en el dispositivo y no da COINS.

## Criterios de aceptación

| Criterio | Estado |
| --- | --- |
| El tiempo se mide desde el primer fotograma en que la señal es visible. La precisión es de un fotograma, unos 17 ms a 60 FPS | Con pruebas; falta medirlo en un teléfono |
| Un símbolo falso nunca ocupa la casilla de la señal antes de 0,3 s | Con pruebas |
| La pausa vacía el tablero y el grupo interrumpido no cuenta | Con pruebas y simulado |
| Se puede jugar distinguiendo solo formas | Cada símbolo tiene una silueta distinta; falta probarlo con personas |
