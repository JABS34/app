# Retos y partidas en línea

Actualizado: 2026-12-29. Pedido por el propietario: retar a un amigo con un código y también jugar los dos a la vez.

| | Reto con código | Jugar los dos a la vez |
| --- | --- | --- |
| Cómo es | Juegas, sale un código de 12 letras y se lo mandas. Tu amigo juega lo mismo cuando quiera | Uno crea una sala, el otro escribe sus 6 letras y empiezan a la vez, cada uno en su teléfono |
| Conexión | **No necesita internet ni servidor**: todo va dentro del código | Necesita el servidor de BERNEOX |
| Estado | **Funciona ya** | **Está hecho y probado en un ordenador, pero sin conectar**: falta poner el servidor en marcha, y eso solo puede hacerlo el propietario |

Está en el botón «Retos», al lado de «Jugar», y en «Retar a un amigo» al acabar una partida.

## Qué se compara en cada juego

| Juego | Lo que los dos tienen igual | Quién gana |
| --- | --- | --- |
| Zombie Survival | Los dones salen de la misma baraja. El bosque y los zombis no son idénticos | Más puntos |
| Piano | La misma canción, con las mismas teclas y las mismas doradas | Más puntos |
| Memory | El mismo tablero, con las cartas en el mismo sitio | Menos tiempo |
| Trivia | Las mismas preguntas y los mismos libros para elegir | Más puntos |
| ¿Qué prefieres? | Las mismas diez decisiones | Nadie: se ve en cuántas coinciden |

Mientras se juega, arriba corren un gato (tú) y un pez (tu rival).

## Reglas que se han seguido

- **Sin desconocidos.** No hay lista de gente ni partidas al azar: solo entra quien tiene el código. Se juega desde los 13 años.
- **Sin nombres, mensajes ni cuentas.** El otro es siempre «Tu rival».
- **Sin premios ni entradas de pago.** Ganar un reto no da billetes, y en un reto no se puede seguir con billetes ni anuncios: los dos juegan en las mismas condiciones.
- Un reto repetido se puede jugar las veces que se quiera, pero solo la primera cuenta para los récords.
- Si se corta la conexión, la partida sigue. Lo que hiciste llega cuando vuelva.
- Mientras el servidor no está conectado, quien juega **no ve** la opción de jugar a la vez. En una versión de desarrollo sale apagada y dice qué falta.

## Lo que no hace

- **Dos supervivientes en el mismo bosque.** Ahora cada uno pelea en el suyo y se ven los puntos del otro. Verse, ayudarse y pegar a los mismos zombis pide otra clase de servidor, encendido todo el tiempo y de pago, y rehacer cómo se mueve todo en Zombie Survival. Es un trabajo mucho más grande que este; antes conviene ver si la gente juega los retos.
- **Impedir trampas del todo.** El código lleva una comprobación para que un error al escribirlo no cuele, pero alguien con conocimientos podría fabricar una marca falsa. Por eso no se gana nada.
- Si una versión nueva cambia las preguntas o las canciones, un código de otra versión no entra y se explica por qué: así nadie juega algo distinto sin saberlo.

## Ponerlo en marcha

Es independiente de la tienda y de los anuncios. Hace falta una cuenta de Google y una tarjeta: Google no deja usar esta clase de servidor sin ella, aunque no gastes.

1. En [Firebase](https://console.firebase.google.com/) crea el proyecto y pásalo al plan Blaze, que es de pago por uso. **Pon un aviso de presupuesto** el mismo día.
2. Desde la carpeta del servidor:

   ```bash
   cd server
   ```

   ```bash
   npm ci && npm test
   ```

   ```bash
   npx firebase-tools login
   ```

   ```bash
   npx firebase-tools use --add
   ```

   ```bash
   npx firebase-tools deploy --only functions:duels,firestore
   ```

   Si pregunta por `GOOGLE_WEB_CLIENT_ID` y todavía no tienes la entrada con Google, escribe `pendiente`: las salas no lo usan.

3. Copia la dirección `https://…` que enseña al final en `BERNEOXGame/Assets/Resources/BERNEOX/Store/store.json`. Si el archivo no existe, créalo así:

   ```json
   { "duels": "https://…" }
   ```

4. Rellena quién responde de BERNEOX ([PUBLICAR.md](PUBLICAR.md)). Sin eso no se puede generar una versión para jugadores con partidas en línea. La privacidad y las condiciones ya cambian solas para contarlo.
5. Genera la aplicación y prueba con **dos teléfonos**: uno con wifi y otro con datos, y quitando la conexión a uno a media partida.

## Cuánto cuesta

Cada teléfono avisa una vez cada 3 segundos, y solo se guarda algo cuando hay una novedad. Una partida de dos minutos son unas 80 escrituras entre los dos. [La parte gratis de cada día](https://firebase.google.com/docs/firestore/quotas) es de 20.000 escrituras: **unas 250 partidas al día sin pagar la base de datos**. Los retos con código no gastan nada, jueguen los que jueguen.

Para que un abuso no dispare la factura, hay un máximo de 10 servidores a la vez y un límite de llamadas por conexión.

## Cómo está hecho

| Parte | Dónde |
| --- | --- |
| Reglas, código de 12 letras y lado del teléfono en una sala, sin Unity y con pruebas | `BERNEOXGame/Assets/Scripts/Core/Duels` |
| La página «Retos» y el teclado | `Scripts/Hub/DuelPage.cs`, `CodePad.cs` |
| La conexión, la carrera de arriba y la tarjeta para enviar | `Scripts/Shared/DuelLink.cs`, `DuelTrack.cs`, `DuelCard.cs` |
| Los juegos rápidos y el bosque | `Scripts/Casual/CasualGameScreen.Duels.cs`, `Scripts/Prototype/HudDuel.cs` |
| Las salas | `server/src/duels.js`, `server/src/rooms.js` |

La sala no sabe jugar: solo lleva a cada teléfono lo que ha hecho el otro. Se cierra a la media hora de no usarse y la base de datos la borra sola.

## Qué se ha comprobado

- Las reglas y los códigos: pruebas automáticas, también con 20.000 códigos al azar mal escritos.
- El servidor: 57 pruebas, con la base de datos simulada incluida.
- [Prueba de carga](RENDIMIENTO.md#las-salas-de-las-partidas-en-línea): mil parejas a la vez con la base de datos simulada.
- Los cinco juegos con código, y Piano, Memory y Zombie Survival a la vez contra las salas de verdad en este ordenador: cortar la conexión a media partida, equivocarse de sala y que el amigo se vaya. Es la sesión simulada `retos`.
- **Sin comprobar**: el servidor en la nube, dos teléfonos de verdad y la lista de aplicaciones que abre Android al pulsar «Enviar a un amigo».
