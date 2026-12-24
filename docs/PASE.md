# El pase de BERNEOX

**Pedido el 23 de diciembre de 2026 y programado.** Las cifras y los premios son provisionales. Comprobado en simulación; falta verlo en un teléfono.

El primero se llama **Noches de hoguera** (`pase_1`). Se abre desde la insignia del inicio, junto a los billetes.

## Cómo funciona

- 20 niveles. El primero cuesta 100 puntos y cada uno 25 más que el anterior: 6750 en total.
- Los puntos se suman solos al terminar cada partida, en cualquier juego. Los resultados dicen cuántos fueron.
- Hay un camino **para todos** y otro **dorado**, que se compra una vez con dinero real. Precio propuesto: 3,99 €.
- Los premios se recogen con un toque, o todos a la vez con el botón de abajo.
- Quien compra el dorado tarde recoge al momento los premios de los niveles que ya tiene.

| Qué se hace | Puntos |
| --- | --- |
| Cumplir una misión de hoy | 30 |
| Cumplir las tres | 120 más |
| Terminar una ronda de ¿Qué prefieres? | 40 |
| Aguantar un minuto en el bosque | 14 |
| Acertar una pregunta | 8 |
| Derrotar a un zombi | 4 |
| Cada pareja de un tablero resuelto | 3 |
| Tocar 10 teclas | 2 |

## Qué se gana

| Camino | Billetes | Estilos |
| --- | --- | --- |
| Para todos | 8 | 6 |
| Dorado | 15 | 12 |

Los estilos cambian colores que se ven al jugar: las teclas del piano, el dorso de las cartas de Memory, la chaqueta del superviviente y el fuego del inicio. **Cualquier estilo se puede probar gratis** antes de decidir nada: se ve puesto en su juego y al volver se quita solo. Cuatro estilos no se venden ni están en el pase: se ganan con el [camino de los días](INTERFAZ.md#motivos-para-volver). Los de siempre están desde el principio, y se cambian en la pestaña **Estilos**. Un estilo nuevo se pone solo al recogerlo.

## Lo que no tiene, a propósito

- **Fecha de fin ni cuenta atrás.** Quien lo deja un mes lo encuentra como estaba.
- **Azar.** Todos los premios se ven desde el primer día, también los dorados.
- **Ventaja al jugar.** Los estilos solo cambian colores. Los billetes son los mismos que se ganan jugando y siguen con su límite de tres por partida.
- **Compra de niveles.** Solo se sube jugando.

Mientras Google Play no esté conectado, la versión para jugadores no enseña el camino dorado: solo lo que de verdad se puede conseguir.

## Quién guarda qué

| Dato | Dónde | Por qué |
| --- | --- | --- |
| Puntos, premios recogidos y estilos | En el teléfono | Funciona sin conexión. Quien modifique la app puede hacer trampa, pero solo consigue colores y algún billete |
| Que el pase dorado es suyo | En el servidor | Se paga con dinero. El teléfono nunca lo decide |
| Los puntos de quien tiene el dorado | También en el servidor | Al cambiar de teléfono se recupera el nivel |

El teléfono guarda juntos el premio y que ya se ha dado, así que cerrar la app a mitad ni lo pierde ni lo repite.

Al recuperar el nivel en otro teléfono, los billetes de esos niveles cuentan como ya recogidos, para que no se repitan. Los estilos se pueden recoger otra vez.

## Dónde está

| Parte | Archivo |
| --- | --- |
| Reglas | `Scripts/Core/Pass/` |
| Puntos, estilos puestos y colores | `Scripts/Shared/BerneoxPass.cs` |
| Página | `Scripts/Hub/PassPage.cs` |
| Pruebas | `Assets/Tests/EditMode/PassTests.cs` y la sesión `pase` del simulador |

Para hacer una segunda temporada hace falta un identificador nuevo en `SeasonPass.cs`, en `server/src/tickets.js` y en Play Console.
