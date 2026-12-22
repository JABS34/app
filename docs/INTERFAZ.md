# Interfaz de BERNEOX

Cómo se aplica a la aplicación la guía de buenas prácticas del propietario, y qué hay en cada pantalla. La guía está escrita para páginas web; aquí se explica qué se tradujo y qué no.

## La idea

Todos los juegos ocurren en el mismo claro de bosque, de noche, alrededor de una hoguera. Cada juego tiene su rincón, que ya está jugando solo, y la cámara viaja de uno a otro.

| Juego | Su rincón |
| --- | --- |
| Zombie Survival | Alguien hace guardia junto al fuego y el bosque le devuelve la mirada |
| Reflex | Cinco faroles; se enciende uno, y luego otro |
| Memory | Seis piedras que enseñan su símbolo de dos en dos |
| Trivia | Un búho subido a los libros que ha leído |
| ¿Qué prefieres? | Dos puertas con luz detrás |

Con el tema oscuro es de noche. Con el claro, amanece.

## Paleta

| Color | Uso |
| --- | --- |
| `#140F0B` | Fondo, y texto sobre el color de acento |
| `#F1E8D8` | Texto |
| `#D0683F` | **Solo** el botón de la acción principal y el de atacar. Los enlaces usan el mismo tono, aclarado u oscurecido para que se lean |
| `#FFC46B` | Récords, medallas y luz de los faroles |
| `#9BD48C` y `#F2555A` | Bien y peligro |

Los colores están en `Scripts/Shared/BerneoxPalette.cs` y `BerneoxTheme.cs`; ninguna pantalla escribe los suyos.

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
| Peso de las imágenes | Texturas comprimidas en ASTC; iconos de 256 px; la escena 3D no se dibuja detrás de Perfil y Ajustes |
| Copia antes de un cambio grande | La versión anterior está en Git (`81019af`) |

No se aplican las tablas de precios, porque no hay compras, ni las etiquetas Open Graph, que son de páginas web.

## Seguridad

| Punto de la guía | Estado |
| --- | --- |
| Sin claves ni contraseñas en Git | Revisado: no hay ninguna |
| Modo de depuración fuera de la versión final | Los textos sin revisar solo aparecen en versiones de desarrollo |
| HTTPS obligatorio | Unity bloquea las conexiones sin cifrar. Además, la versión final no pide permiso de internet: lo quita `Assets/Editor/BerneoxAndroidPrivacy.cs` |
| Estadísticas y diagnósticos de Unity | Apagados |
| Precios y premios calculados en el servidor | No hay precios. COINS no se puede ganar hasta que exista el servidor |
| RLS, CORS, SQL, límites de uso | Se aplicarán cuando haya servidor; hoy no existe |

Al integrar Firebase habrá que devolver el permiso de internet. Los récords se guardan en el dispositivo; la copia de seguridad de Android puede incluirlos si la persona la tiene activada.

## Motivos para volver

- **Reto de hoy**: uno al día, el mismo para todos, y solo de juegos que se pueden jugar. Mide lo que se hace desde que empieza el día. No hay castigo por faltar un día ni cuenta atrás.
- **Medallas**: cinco por juego. Se calculan con los récords guardados, así que no se pueden perder.
- **Tu récord** aparece en el inicio, junto al siguiente objetivo.

No dan COINS ni premios. Las reglas están en `Scripts/Core/Progress/` y tienen pruebas.

## Accesibilidad

- «Movimiento reducido» quita los viajes de cámara y los balanceos, y deja la apertura en un instante fijo.
- El inicio se maneja deslizando el dedo o tocando los cinco botones redondos.
- La escena se encuadra sola en el hueco libre de cada pantalla: comprobado en simulación con pantallas largas, cortas y de tableta.
