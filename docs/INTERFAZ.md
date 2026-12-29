# Interfaz de BERNEOX

Cómo se aplica a la aplicación la guía de buenas prácticas del propietario, y qué hay en cada pantalla. La guía está escrita para páginas web; aquí se explica qué se tradujo y qué no.

## La idea

Todos los juegos ocurren en el mismo claro de bosque, de noche, alrededor de una hoguera. Cada juego tiene su rincón, que ya está jugando solo, y la cámara viaja de uno a otro.

| Juego | Su rincón |
| --- | --- |
| Zombie Survival | Alguien hace guardia junto al fuego y el bosque le devuelve la mirada |
| Piano | Un piano viejo, abandonado en el bosque, que toca solo a la luz de dos velas |
| Memory | Seis piedras que enseñan su símbolo de dos en dos |
| Trivia | Un búho subido a los libros que ha leído |
| ¿Qué prefieres? | Dos puertas con luz detrás |

Con el tema oscuro es de noche. Con el claro, amanece.

## Movimiento

- **Al abrir**, el logo se arma desde los bordes hacia el centro. Después se elige entrar con Google o como invitado ([detalles](CUENTA.md)).
- **Al tocar**, cada icono hace un gesto propio: el engranaje gira, la llama se aviva, el corazón late, las puertas se abren.
- **Al entrar en un juego**, cada uno tiene su transición:

| Juego | Transición |
| --- | --- |
| Zombie Survival | Una ráfaga apaga la hoguera, y uno de ellos estaba mucho más cerca de lo que parecía |
| Piano | Una mano invisible recorre todas las teclas, y la cámara la sigue y cae entre dos de ellas |
| Memory | Las piedras giran en ola y la del centro se suelta, dando vueltas, hasta taparlo todo |
| Trivia | El búho nos mira, abre las alas y viene a picar la pantalla, que se queda negra |
| ¿Qué prefieres? | Una de las dos puertas brilla y la cámara sube los escalones y la cruza |

- **Al abrirse el juego**, el telón se retira a su manera: dos párpados en Zombie Survival y Trivia, cuatro teclas que se hunden una tras otra en Piano, una mesa de cartas en Memory y las dos hojas de una puerta en ¿Qué prefieres?

- **Lo que es adorno no se mueve solo**: los dibujos del fondo se mecen un momento al tocar algo y vuelven a quedarse quietos, y el brillo cruza el botón principal una sola vez.

Con «Movimiento reducido» todo esto se sustituye por un fundido.

## El pase

La insignia del inicio enseña el nivel y cuánto falta para el siguiente. Un número avisa de los premios que esperan. La página tiene tres pestañas (premios, estilos y cómo subir) y un solo botón principal: recoger lo que espera o, si no hay nada, ver el pase dorado. Detalles en [PASE.md](PASE.md).

## Mientras carga

Si un juego tarda más de medio segundo, el telón enseña el esqueleto de la pantalla que viene: la silueta de sus botones, en el mismo sitio, con un brillo que la recorre. Así se sabe que algo avanza y nada salta de sitio al llegar. Con «Movimiento reducido» el brillo no se mueve. Está en `Scripts/Shared/UiSkeleton.cs`; al mover un botón de sitio hay que mover también su silueta. La sesión `bones` del simulador enseña las dos imágenes.

## La partida de zombis

Los botones tienen cuerpo, borde y brillo, y al tocarlos sale una onda. El joystick enciende una luz hacia donde se camina, para que se vea aunque el pulgar lo tape. El mapa es redondo, gira con la cámara, dibuja caminos y copas de árboles sin dientes y marca lo que ve la cámara.

Arriba en el centro, una ventana redonda enseña el cielo: el sol de día y la luna de noche, por donde van de su camino. A la izquierda están el número del día y la parte del día, escritos; a la derecha, cuánto falta para la horda o cuántos zombis quedan. De día y de noche se distinguen por la forma, no solo por el color.

El botón de saltar está encima del de esquivar, al alcance del pulgar que ataca. Se apaga un poco cuando no queda energía para saltar. Junto a algo bajo o en el mástil de una tirolesa, un aviso corto explica qué se puede hacer, una sola vez y en calma. **Dos avisos nunca salen a la vez**: el segundo espera a que el primero se haya leído.

## Retos

El botón «Retos» está al lado de «Jugar», en un tono apagado para no competir con él. La página pide una sola cosa cada vez: elegir el juego o escribir un código. El código se escribe con teclas grandes propias, sin las letras que se confunden entre sí, y si hay un error se dice cuál. Mientras se juega, arriba corren un gato (tú) y un pez (tu rival); se distinguen por la forma, no solo por el color. Todo lo demás, en [EN_LINEA.md](EN_LINEA.md).

## Paleta

| Color | Uso |
| --- | --- |
| `#140F0B` | Fondo, y texto sobre el color de acento |
| `#F1E8D8` | Texto |
| `#D0683F` | **Solo** el botón de la acción principal y el de atacar. Los enlaces usan el mismo tono, aclarado u oscurecido para que se lean |
| `#FFC46B` | Récords, medallas y luz de velas y faroles |
| `#9BD48C` y `#F2555A` | Bien y peligro |

Los colores están en `Scripts/Shared/BerneoxPalette.cs` y `BerneoxTheme.cs`; ninguna pantalla escribe los suyos.

**Contraste**: los textos buscan el nivel más alto de la norma WCAG (AAA): 7 a 1 en los pequeños y 4,5 a 1 en los grandes, en los dos temas. Se mide sobre lo que de verdad hay detrás, dibujos incluidos, con `node tools/playtest/contrast.js <carpeta>`. Quedan entre 5 y 7, que es el nivel AA, los rótulos de 11 a 13 dp sobre los botones de la partida de zombis. Las palabras que destacan (`Highlight`) son más oscuras que las estrellas y las barras (`Gold`), que con el tema claro pueden ser doradas.

Los títulos usan Londrina Solid y el resto Barlow Semi Condensed. Las dos tienen licencia SIL Open Font License, incluida junto a cada archivo.

## Las reglas de la guía, en la aplicación

| Regla | Cómo se cumple |
| --- | --- |
| Una acción principal por pantalla | «Jugar» en el inicio, «Jugar otra vez» en los resultados, «Continuar» en la pausa |
| El botón principal destaca sobre todo | Es el único relleno con el color de acento |
| Opciones avanzadas ocultas | «Más opciones» en Ajustes y «Ver todos los récords» en Perfil |
| Nunca dos botones con la misma jerarquía | El segundo va siempre en un tono apagado |
| Solo lo relevante | El inicio muestra un juego cada vez, con una sola frase y tu récord |
| Respuesta inmediata | El título cambia al tocar y la cámara llega después; «Jugar» funde la pantalla antes de cargar |
| Peso de las imágenes | Texturas comprimidas en ASTC; iconos de 256 px, y dibujos a color, joystick y marco del mapa de 512 px; la escena 3D no se dibuja detrás de Perfil y Ajustes |
| Copia antes de un cambio grande | La versión anterior está en Git (`81019af`) |

La tienda de billetes enseña los tres paquetes a la vez, uno debajo de otro, con su precio en dinero en la misma línea y sin ninguno preelegido. No se aplican las etiquetas Open Graph, que son de páginas web.

## Seguridad

| Punto de la guía | Estado |
| --- | --- |
| Sin claves ni contraseñas en Git | Revisado: no hay ninguna |
| Modo de depuración fuera de la versión final | Los textos sin revisar solo aparecen en versiones de desarrollo |
| HTTPS obligatorio | Unity bloquea las conexiones sin cifrar. La dirección del servidor solo se acepta con `https`. Sin anuncios ni tienda, la versión final ni siquiera pide permiso de internet: lo quita `Assets/Editor/BerneoxAndroidPrivacy.cs` |
| Datos guardados en el teléfono | Se revisan al leerlos: si están cortados o tienen cifras imposibles, vuelven a un valor válido |
| Estadísticas y diagnósticos de Unity | Apagados |
| Precios y pagos calculados en el servidor | El precio lo pone Google Play y los billetes comprados los suma el servidor. Los que se ganan jugando viven en el teléfono. COINS no se puede ganar |
| RLS, CORS, SQL, límites de uso | Servidor escrito y sin desplegar: la base de datos no deja entrar a nadie más que a él, no abre la puerta a otras páginas, no usa SQL y admite 30 peticiones por minuto y cuenta |

El permiso de internet vuelve solo al conectar los anuncios o la tienda. Los récords se guardan en el dispositivo; la copia de seguridad de Android puede incluirlos si la persona la tiene activada.

## Motivos para volver

- **Misiones de hoy**: tres al día, de tres juegos distintos y las mismas para todos. Caben en un cuarto de hora y se cumplen jugando como siempre. Si una no apetece se cambia por otra, una vez al día.
- **El camino de los días**: cada día con las tres misiones es un paso y da un billete; el quinto da tres. Los pasos 5, 10, 15 y 20 regalan un estilo que no se vende ni está en el pase. **No tiene fechas**: quien falta un día, o un mes, sigue donde estaba. No hay rachas de días que perder ni cuenta atrás.
- **Medallas**: cinco por juego. Se calculan con los récords guardados, así que no se pueden perder.
- **Tu récord** aparece en el inicio, junto al siguiente objetivo.
- **Rachas**: en Piano, Memory y Trivia, varios aciertos seguidos traen una palabra grande, un sonido y luz en los bordes. Con movimiento reducido solo queda la palabra.
- **Jugar bien da algo especial en cada juego**: la furia y los dones en el bosque, la Fiebre en Piano, los poderes en Memory, «Vale doble» en Trivia. Todo se gana jugando y nada se vende.

Las misiones y las medallas dan billetes, que se recogen en el inicio y sirven para [seguir una partida perdida](MONETIZACION.md). No dan COINS. Las reglas están en `Scripts/Core/Progress/` y tienen pruebas.

## Accesibilidad

- «Movimiento reducido» quita los viajes de cámara y los balanceos, y deja la apertura en un instante fijo.
- El inicio se maneja deslizando el dedo o tocando los cinco botones redondos.
- La escena se encuadra sola en el hueco libre de cada pantalla: comprobado en simulación con pantallas largas, cortas y de tableta.
- Cada página cabe entera en cualquier forma de pantalla, también en un plegable abierto: si sobra ancho, sobra a los lados.
- Lo que se toca responde un poco más allá de su borde cuando su dibujo es pequeño, para llegar a los 48 dp que pide Android: `BerneoxUi.Reaching`.
