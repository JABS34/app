# Retos y partidas en línea

Actualizado: 2026-12-30. Pedido por el propietario: retar a un amigo con un código, jugar los dos a la vez y una partida de ajedrez con un amigo, en el mismo teléfono o cada uno en el suyo.

| | Reto con código | Jugar los dos a la vez |
| --- | --- | --- |
| Cómo es | Juegas, sale un código de 12 letras y se lo mandas. Tu amigo juega lo mismo cuando quiera | Uno crea una sala, el otro escribe sus 6 letras y empiezan a la vez, cada uno en su teléfono |
| Conexión | **No necesita internet**: todo va dentro del código | Necesita internet y las salas de BERNEOX |
| Estado | Funciona | **Conectado** al Supabase del propietario; sin probar todavía entre dos teléfonos |

Está en el botón «Retos», al lado de «Jugar», y en «Retar a un amigo» al acabar una partida. El ajedrez en línea está también dentro de Ajedrez, en «Con un amigo».

## Ajedrez con un amigo

- **En este teléfono**: por turnos, y el tablero gira hacia quien le toca. Se puede deshacer.
- **En línea**: una partida entera, cada uno en su teléfono. El lado sale al azar y cambia en la revancha.
- Sin reloj. Se pueden ofrecer tablas, rendirse y pedir la revancha. No hay pistas ni se deshace.
- La jugada se ve al momento. Si no hay conexión, lo dice y la envía sola al volver.
- Quien sale de la partida la pierde. Si alguien solo deja de dar señales, se avisa y se le espera: la sala vive media hora desde lo último que pasó.

## Qué se compara en los otros juegos

| Juego | Lo que los dos tienen igual | Quién gana |
| --- | --- | --- |
| Zombie Survival | Los dones salen de la misma baraja. El bosque y los zombis no son idénticos | Más puntos |
| Piano | La misma canción, con las mismas teclas y las mismas doradas | Más puntos |
| Memory | El mismo tablero, con las cartas en el mismo sitio | Menos tiempo |
| Ajedrez, con código | Los mismos cinco mates, en el mismo orden | Más puntos |

Mientras se juega, arriba corren un gato (tú) y un pez (tu rival).

## Reglas que se han seguido

- **Sin desconocidos.** No hay lista de gente ni partidas al azar: solo entra quien tiene el código. Se juega desde los 13 años.
- **Sin nombres, mensajes ni cuentas.** El otro es siempre «Tu rival» o «Tu amigo».
- **Sin premios ni entradas de pago.** Ganar no da billetes, y en un reto no se puede seguir con billetes ni anuncios: los dos juegan en las mismas condiciones.
- Un reto repetido se puede jugar las veces que se quiera, pero solo la primera cuenta para los récords.
- Si se corta la conexión, la partida sigue. Lo que hiciste llega cuando vuelva.
- Una versión que se genere sin salas **no enseña** la opción de jugar a la vez.

## Lo que no hace

- **Dos supervivientes en el mismo bosque.** Ahora cada uno pelea en el suyo y se ven los puntos del otro. Verse, ayudarse y pegar a los mismos zombis pide otra clase de servidor, encendido todo el tiempo y de pago, y rehacer cómo se mueve todo en Zombie Survival. Es un trabajo mucho más grande que este; antes conviene ver si la gente juega los retos.
- **Impedir trampas del todo.** En Ajedrez cada teléfono comprueba las jugadas del otro, así que nadie puede mover mal; pero sí mirar un programa de ajedrez. En los demás, alguien con conocimientos podría fabricar una marca falsa. Por eso no se gana nada.
- Si una versión nueva cambia las canciones o los mates, un código de otra versión no entra y se explica por qué.

## Dónde están las salas

En el proyecto **BERNEOX** del [Supabase](https://supabase.com/dashboard) del propietario, en Estados Unidos. Se pusieron el 30 de diciembre de 2026. Es el plan gratis y no hay ninguna tarjeta puesta.

- **Supabase pausa los proyectos gratis tras una semana sin uso.** Entonces crear una sala dice que no hay conexión, y lo demás de la app sigue igual. Se arregla entrando en el panel y pulsando *Restore project*. Antes de publicar conviene el plan de pago, que no se pausa.
- La dirección y la clave están en `BERNEOXGame/Assets/Resources/BERNEOX/Store/store.json`. Esa clave empieza por `sb_publishable_`: **está hecha para ir dentro de la app** y solo abre las salas. Si alguien pone una secreta, la compilación se detiene.
- Para poner las salas en otro proyecto: ejecutar en su editor de SQL los archivos de `server/supabase/migrations`, por orden, y cambiar esas dos líneas.
- Antes de generar una versión para jugadores hay que rellenar quién responde de BERNEOX ([PUBLICAR.md](PUBLICAR.md)). La privacidad y las condiciones ya cuentan lo de las salas.

## Cuánto cuesta

Ahora, nada. El [plan gratis](https://supabase.com/pricing) da 5 GB de salida al mes. Cada aviso de un teléfono ocupa menos de 1 KB y hay uno cada 1,5 a 3 segundos, así que una partida de media hora gasta alrededor de 1 MB entre los dos: **unas miles de partidas al mes**. Es una cuenta hecha a mano: el gasto real se ve en el panel, en *Usage*.

Para que un abuso no lo agote, hay un límite de llamadas por conexión, otro para todas las salas nuevas de un minuto, y un tamaño máximo por sala.

## Cómo está hecho

| Parte | Dónde |
| --- | --- |
| Reglas, código de 12 letras, lado del teléfono en una sala y partida de ajedrez entre dos, sin Unity y con pruebas | `BERNEOXGame/Assets/Scripts/Core/Duels` |
| La página «Retos» y el teclado | `Scripts/Hub/DuelPage.cs`, `CodePad.cs` |
| La conexión, la carrera de arriba y la tarjeta para enviar | `Scripts/Shared/DuelLink.cs`, `DuelTrack.cs`, `DuelCard.cs` |
| Los juegos rápidos, el ajedrez en línea y el bosque | `Scripts/Casual/CasualGameScreen.Duels.cs`, `ChessScreen.Online.cs`, `Scripts/Prototype/HudDuel.cs` |
| Las salas | `server/supabase/migrations` |

La sala no sabe jugar. Guarda una sola lista con lo que dicen los dos («juego e2e4», «ofrezco tablas») y cada teléfono la lee entera con las mismas reglas: por eso los dos tableros son siempre iguales, aunque se corte la conexión o los dos hablen a la vez.

Las tablas están cerradas: desde fuera solo se puede llamar a una función, que comprueba cada cosa. Cada teléfono tiene una clave al azar en cada sala, y nadie puede hablar por el otro.

## Qué se ha comprobado

- Las reglas y los códigos: pruebas automáticas, con 20.000 códigos mal escritos y 24 parejas que juegan, se rinden y ofrecen tablas al azar con una conexión que falla. Acaban siempre con el mismo tablero.
- Las salas: sus pruebas pasan también contra un PostgreSQL de verdad, con las dos personas llamando a la vez. [Prueba de carga](RENDIMIENTO.md#las-salas-de-las-partidas-en-línea): 250 parejas a la vez.
- **Simulado** (sesiones `linea` y `retos`), contra las mismas salas en un ordenador: cortar la conexión a media jugada, tablas, rendirse, revancha, menú abierto, salir a enviar el código y que el amigo se vaya.
- **Sin comprobar**: dos teléfonos de verdad, y la lista de aplicaciones que abre Android al pulsar «Enviar a un amigo».
