# Ajedrez

**Pedido por el propietario el 29 de diciembre de 2026, en el sitio de Trivia, y programado.** Es ajedrez en 3D con las maderas, la luz y los animales de la app: un tablero sobre un tocón, junto a la hoguera. Se comprobó en simulación; falta probarlo en un teléfono.

## Tres maneras de jugar

| Manera | Qué es |
| --- | --- |
| Rivales | Seis, de menos a más: Conejo, Cuervo, Zorro, Ciervo, Búho y Coloso. Se sientan enfrente y reaccionan. Todos están abiertos desde el principio |
| Mates | Cinco problemas: dos de una jugada, dos de dos y uno de tres. Hay 300 preparados |
| Con un amigo, en este teléfono | Por turnos. El tablero gira hacia quien le toca |
| Con un amigo, en línea | Una partida entera, cada uno en su teléfono, con un código de 6 letras. Se pueden ofrecer tablas, rendirse y pedir la revancha. Cómo funciona: [EN_LINEA.md](../EN_LINEA.md) |

## Reglas

- Las del ajedrez, completas: enroque, comer al paso, elegir en qué se convierte el peón, ahogado, triple repetición, 50 jugadas y piezas insuficientes. No hay reloj.
- Se toca la pieza y luego la casilla, o se arrastra. Las casillas a las que puede ir se iluminan, y la última jugada queda señalada.
- Contra un rival hay 3 pistas y 3 «Deshacer» por partida. Ganar sin usarlos da una corona.
- Una partida a medias se guarda sola y se puede seguir otro día.
- Tras un jaque mate se puede volver tres jugadas atrás con un anuncio o un billete, una vez; «No, gracias» está siempre a la vista.
- En los mates hay tres intentos por problema. Se ganan 100 puntos por jugada y algo más por rapidez; un fallo quita 30 y una pista 50. Al tercer fallo se enseña cómo era.

## Los rivales

Cada uno piensa un poco más lejos que el anterior y se distrae menos. Lo que piensa se cuenta en posiciones miradas, no en segundos, así que juega igual en un teléfono lento que en uno rápido. Piensa aparte, sin parar la imagen.

`tools/chess` los enfrenta entre ellos para comprobar que cada uno es más difícil que el de antes, y busca los mates: juega partidas contra sí mismo y guarda las posiciones con una sola solución.

## Progresión y datos

Cuenta para las medallas, las misiones de hoy, el pase y los retos con código (los mismos cinco mates para los dos). Todo se guarda en el dispositivo y no da COINS.

## Criterios de aceptación

| Criterio | Estado |
| --- | --- |
| Las jugadas posibles son las correctas, contadas en posiciones conocidas | Con pruebas |
| Cada mate tiene una sola solución y la app la acepta | Con pruebas |
| Los seis rivales contestan siempre con una jugada legal | Con pruebas |
| Una partida cerrada a medias sigue igual, con las mismas pistas | Simulado |
| Se distinguen las piezas y se toca la casilla que se quiere | Simulado; falta en un teléfono |
| Los rivales piensan sin que la imagen se pare | Falta en un teléfono |
| Dos teléfonos juegan una partida entera | Simulado (sesión `linea`) contra las salas de verdad en un ordenador; falta con dos teléfonos |
