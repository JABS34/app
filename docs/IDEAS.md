# Ideas para mejorar BERNEOX y ganar dinero con Google

Actualizado: 2026-12-29. Son propuestas para que el propietario elija. **Hecho**: seguir la partida con un anuncio o un billete, sin conectar todavía ([MONETIZACION.md](MONETIZACION.md)), y las 52 canciones de Piano. Lo demás no está hecho. Las normas de Google salen de su ayuda oficial, leída a través de un buscador; conviene abrir cada enlace antes de aplicarlas, porque cambian.

## Dos cosas distintas que se llaman parecido

- **AdMob**: anuncios **dentro** de BERNEOX. Es de donde **entra** dinero.
- **Google Ads**: anuncios **de** BERNEOX en YouTube, Play y el buscador. Es donde **pagas** para traer jugadores.

El orden importa: primero que la app enganche, luego AdMob, y al final Google Ads. Pagar por jugadores que se van el primer día es tirar el dinero.

## Lo que dice el mercado

Leído el 24 de diciembre de 2026 a través de un buscador, sin poder abrir las páginas. Casi todas las cifras son estimaciones de empresas que miden tiendas: sirven para decidir, no para prometer.

| Qué pasa | Qué hacemos con eso |
| --- | --- |
| Block Blast! es de lo más descargado de 2026, y en medio año salieron [más de 2.000 juegos de bloques](https://appmagic.rocks/research/casual-report-H12026) | Un juego de bloques más no nos traerá gente por sí solo. Solo tendría sentido con el bosque dentro |
| Archero y Survivor.io enganchan con [elegir una habilidad entre tres](https://naavik.co/deep-dives/survivorio-archeros-footsteps/) en mitad de la partida | **Hecho**: la linterna y los dones de Zombie Survival |
| «99 Nights in the Forest», de Roblox, llegó a [14,2 millones de personas a la vez](https://www.pcgamer.com/games/survival-crafting/with-a-peak-player-count-of-14-2-million-99-nights-in-the-forest-has-an-audience-other-multiplayer-games-would-kill-for-to-find-these-behemoth-playerbases-you-need-to-be-on-a-platform-like-roblox/) | Bosque, noches y fabricar gustan mucho. Su monstruo también es un ciervo: el Acechador tiene que seguir siendo distinto |
| En Sudamérica, de cada 100 personas vuelven [unas 20 al día siguiente](https://www.gameanalytics.com/reports/2026-mobile-pc-gaming-benchmarks) | Lo primero es el primer minuto. **Hecho**: en la primera noche sale un zombi a los 25 segundos |
| Aquí [se juega acompañado](https://medium.com/googleplaydev/engaging-players-and-unlocking-spend-in-spanish-speaking-latin-america-1cfef4ac08b) (encuesta de Google en México, Colombia, Chile y Perú, hacia 2021) | **Hecho**: «¿Cuánto me conoces?», para dos en un teléfono |
| Mil anuncios con premio dejan entre [1,8](https://blog.playio.co/mobile-game-ecpm-benchmarks-2026) y [3,2 dólares](https://adsondrama.com/guides/video-ad-cpm-benchmarks) en Android en la región | Los anuncios solos no bastan: hacen falta el pase y los billetes |

## Las cinco que haría primero

1. ~~**«Te faltaron 2 zombis»**~~: hecho. El bosque dice a cuántos zombis quedó el amanecer, Memory cuántas parejas faltaron, y Piano y Trivia ya lo decían.
2. **El misterio del Acechador**: páginas de un diario escondidas en el bosque, una por noche superada, que cuentan quién es.
3. **Compartir las misiones de hoy**: ya existen y son las mismas para todos. Falta una imagen bonita con el resultado para mandarla a los amigos: es publicidad gratis.
4. ~~**Un solo anuncio con premio por partida**~~: hecho. Falta conectarlo con tu cuenta de AdMob.
5. **Medir** con Firebase Analytics antes de gastar un dólar en publicidad.

## Que enganche

| Idea | Dónde | Por qué funciona | Trabajo |
| --- | --- | --- | --- |
| ~~Lo cerca que te quedaste y repetir en un toque~~: hecho | Zombie Survival, Piano, Memory y Trivia | El «casi» es lo que más invita a otra partida | — |
| ~~Tres misiones al día, de juegos distintos~~: hecho | Inicio | Lleva a probar juegos que no se habrían abierto | — |
| ~~Racha de días~~: hecho de otra forma, como un camino que no se pierde aunque se falte un mes | Inicio | Crea costumbre sin castigar a nadie | — |
| Dormir junto a la hoguera: guardar la partida entre dos hordas y seguir otro día donde se dejó. Hoy, si se cierra la app, la partida se acaba | Zombie Survival | Una partida larga cabe en ratos cortos | Medio. **Explicada al propietario, sin aprobar** |
| ~~Retar a un amigo con un código~~: hecho, y también jugar los dos a la vez cuando el servidor esté en marcha ([EN_LINEA.md](EN_LINEA.md)) | Todos | Es publicidad gratis y aquí se juega acompañado | — |
| Dos supervivientes en el mismo bosque | Zombie Survival | Jugar juntos es lo que más piden los juegos de este tipo | Muy alto, con un servidor de pago siempre encendido |
| Diario del Acechador, 20 páginas | Zombie Survival | Una historia a medias hace volver | Medio |
| Noche especial cada fin de semana: niebla total, solo corredores, luna roja | Zombie Survival | Cambia el juego sin hacer otro mapa | Medio |
| Una canción nueva cada semana, además de las que ya se abren con estrellas | Piano | Siempre hay algo por conseguir | Poco: las canciones son datos. Solo obras de dominio público |
| ~~Tocar contra tu mejor intento~~: hecho como banderines en el camino, en el metro de tu récord | Piano | El rival perfecto es uno mismo | — |
| El claro del inicio crece: cada medalla añade un objeto alrededor de la hoguera | Inicio | El progreso se ve, no solo se lee | Medio |
| «El 62 % eligió lo mismo que tú», con datos reales | ¿Qué prefieres? | Curiosidad inmediata; necesita servidor | Alto |
| Clasificación con amigos | Todos | Compararse con conocidos motiva más que con desconocidos | Alto |
| Un aviso al día como mucho, y solo si el jugador lo pide | Todos | Recuerda sin molestar | Poco |

## Anuncios dentro de la app (AdMob)

### Dónde los pondría

| Juego | Anuncio con premio (lo elige el jugador) | Anuncio a pantalla completa |
| --- | --- | --- |
| Piano | Seguir la canción al perder la última vida, una vez por canción | Al salir de los resultados |
| Zombie Survival | Levantarse una vez por partida, o una caja de suministros entre hordas | Solo al salir de los resultados |
| Memory | 15 segundos más en los niveles con tiempo | Entre niveles, no en todos |
| Trivia | Quitar dos respuestas, una vez por partida | Al salir de los resultados |
| ¿Qué prefieres? | Abrir un tema nuevo por hoy | Al terminar un tema |

Límites que propongo (son míos, no de Google): **ningún anuncio en la primera sesión**, tres minutos como mínimo entre dos a pantalla completa, nunca dos seguidos y sin banderolas en el inicio, que estropearían la escena. Más adelante, una compra única para quitar los anuncios, que no los de premio.

### Lo que pide Google

- Los de pantalla completa van en pausas naturales, como entre niveles, y [antes del botón «Siguiente», no después](https://support.google.com/admob/answer/6201350?hl=en). No pueden salir [al abrir ni al cerrar la app, ni en mitad del juego](https://support.google.com/admob/answer/6201362?hl=en).
- Google Play prohíbe [los que aparecen por sorpresa o al empezar un nivel](https://support.google.com/googleplay/android-developer/answer/12271244?hl=en).
- Tienen que poder cerrarse pronto. La [página de anuncios](https://support.google.com/googleplay/android-developer/answer/9857753?hl=en) habla de 15 segundos y la [versión más nueva de las normas](https://support.google.com/googleplay/android-developer/answer/18977446?hl=en), de 5, también para los de premio. No he podido confirmar desde cuándo: hay que contar con 5.
- El premio [no puede ser dinero, criptomonedas ni tarjetas regalo](https://support.google.com/admob/answer/7313578?hl=en); tiene que servir solo dentro de la app y no poder pasarse a otra persona. Una vida o una pista cumplen.
- En Europa, Reino Unido y Suiza hace falta [una ventana de consentimiento certificada](https://support.google.com/admob/answer/13554116?hl=en) para mostrar anuncios personalizados. Google ofrece la suya para [Unity](https://developers.google.com/admob/unity/privacy/gdpr).
- Durante el desarrollo se usan [anuncios de prueba](https://developers.google.com/admob/android/interstitial): tocar los propios puede cerrar la cuenta.

### Dos decisiones que son tuyas

1. **Jugadores de 13 a 17 años.** Recomiendo anuncios no personalizados para ellos y contenido apto para adolescentes. La ayuda de Google Play avisa de que [los de 16 y 17 cuentan como niños en algunos países](https://support.google.com/googleplay/android-developer/answer/9867159?hl=en).
2. **COINS.** Siguen sin darse por ver anuncios hasta que un servidor lo compruebe. AdMob permite [validar cada anuncio visto desde un servidor](https://support.google.com/admob/answer/9603226?hl=en), así que es posible, pero necesita ese servidor. Los premios de la tabla no lo necesitan: se gastan en la misma partida.

Además, la versión final **no pide hoy permiso de internet**. Vuelve solo al conectar los anuncios, y todo lo demás sigue funcionando sin conexión.

## Traer jugadores (Google Ads)

Las campañas de aplicaciones reparten solas los anuncios; tú das textos, imágenes y vídeos. Hay [tres clases](https://support.google.com/google-ads/answer/15997092?hl=en):

| Clase | Cuándo |
| --- | --- |
| Registro previo | Antes de publicar. Solo Android, y hay que [lanzar en 90 días](https://support.google.com/google-ads/answer/9441180?hl=en) |
| Instalaciones | Al publicar. Es la que toca primero |
| Volver a la app | Más adelante: pide [50.000 instalaciones](https://support.google.com/google-ads/answer/9234102?hl=en) |

Google aconseja un presupuesto diario de [al menos 50 veces lo que ofreces por instalación](https://support.google.com/google-ads/answer/14104492?hl=en) y llenar los huecos de cada grupo: hasta 10 textos, 20 imágenes, 20 vídeos (subidos a YouTube) y 20 anuncios jugables.

### Anuncios que grabaría

Un grupo para cada público, porque a quien le gusta el terror no siempre le gusta el piano:

- **Terror**: 10 segundos caminando de noche, unos pasos detrás, el jugador se gira y el Acechador está ahí. Texto: «No te des la vuelta».
- **Música**: manos que tocan cada vez más rápido y fallan en la última tecla. Texto: «¿Llegas al final?».
- **Dilema**: una pregunta de ¿Qué prefieres? a pantalla completa. Quien la contesta en su cabeza ya está jugando.
- **Jugable**: 15 segundos de Piano dentro del propio anuncio.

Todos con imágenes reales del juego: enseñar algo que no existe trae malas notas y rechazos.

## Camino hasta el primer dólar

1. Abrir el proyecto en Unity, probarlo en un teléfono y corregir lo que salga.
2. Revisar las 56 preguntas de Trivia y las 150 decisiones.
3. Política de privacidad, clasificación por edades y ficha de Google Play. En la ficha, **nada que parezca para niños pequeños**: Google [puede rechazarla](https://support.google.com/googleplay/android-developer/answer/9867159?hl=en) si dices «desde 13» y parece infantil. El tono de terror ayuda.
4. Prueba cerrada. Si tu cuenta de Google Play es personal y nueva, pide [12 personas durante 14 días seguidos](https://support.google.com/googleplay/android-developer/answer/14151465?hl=en).
5. Firebase Analytics: qué juego se abre, cuánto dura una partida, dónde se pierde y quién vuelve al día siguiente.
6. AdMob, primero solo con los de premio. Los de pantalla completa, cuando se vea que la gente vuelve.
7. Lanzar en uno o dos países y mirar dos semanas de datos.
8. Google Ads con poco presupuesto. La cifra que decide: **lo que deja un jugador tiene que ser más que lo que cuesta traerlo**. Hasta entonces, no subirlo.

## Lo que no haría

- Energía que obliga a esperar o a ver un anuncio para jugar.
- Cajas sorpresa de pago.
- Rachas que se pierden enteras por faltar un día.
- Anuncios al abrir, en mitad de una horda o de una canción.
- Botones de cerrar escondidos o que engañan.

Enganchan una semana y luego dejan una estrella. Con jugadores de 13 años, además, no están bien.
