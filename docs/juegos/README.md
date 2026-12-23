# Especificaciones de los otros juegos

Aprobadas el 22 de diciembre de 2026, con cifras provisionales. Orden: Piano, Memory, Trivia y ¿Qué prefieres? Piano ocupa desde el 23 de diciembre el sitio de Reflex, que se retiró. Los cuatro están programados. Trivia y ¿Qué prefieres? esperan la revisión de su contenido.

## Lo que comparten

- Se abren desde el catálogo, en vertical, y vuelven a él con la misma confirmación que Zombie Survival.
- Pantallas: inicio con reglas y récord, partida, pausa y resultados.
- Perfil, temas, movimiento reducido y récords usan los sistemas que ya existen.
- Funcionan sin conexión. No dan COINS hasta que el servidor valide los resultados.
- Nada depende solo del color o del sonido, los botones miden al menos 48 dp y no hay destellos rápidos.
- No hay chat ni textos escritos por jugadores.

El código común está en `Assets/Scripts/Casual/CasualGameScreen.cs`: inicio, pausa con confirmación, resultados y vuelta al catálogo. Un juego nuevo solo añade sus reglas y sus páginas.

Un juego se da por terminado cuando cumple sus criterios de aceptación en un teléfono real.
