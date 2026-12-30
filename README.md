# BERNEOX

Aplicación Android con varios juegos, hecha en Unity 6 (6000.6.5f1) y C#. Todos los juegos parten de un mismo claro de bosque alrededor de una hoguera. Se pueden jugar los cuatro: Zombie Survival, Piano, Memory y Ajedrez. La referencia de producto es `docs/BERNEOX final 2.docx`.

## Dónde está cada cosa

| Ruta | Contenido |
| --- | --- |
| `BERNEOXGame/` | Proyecto de Unity. Abre primero `Assets/Scenes/BERNEOXHub.unity`. |
| `BERNEOXGame/Assets/Scripts/Core/` | Reglas del juego sin dependencias de Unity, con pruebas. |
| `art/` | Fuentes de los modelos, texturas, iconos y sonidos, y cómo exportarlos. |
| `tools/core-tests/` | Pruebas de las reglas fuera de Unity. |
| `tools/playtest/` | Partidas simuladas fuera de Unity. |
| `tools/chess/` | Busca los mates de Ajedrez y mide a los rivales entre ellos. |
| `tools/shaders/` | Lee los sombreadores del bosque fuera de Unity y busca errores de escritura. |
| `server/` | El servidor que confirma los pagos y las salas para jugar con un amigo, con sus pruebas y la prueba de carga. |
| `docs/PROGRESS.md` | Qué funciona, qué se comprobó y qué falta. |
| `docs/INTERFAZ.md` | La pantalla de inicio, la paleta y cómo se aplica la guía de buenas prácticas. |
| `docs/CUENTA.md` | La entrada con Google o como invitado, y los pasos para conectarla. |
| `docs/PUBLICAR.md` | Lo que pide Google Play, qué está hecho y qué tiene que aportar el propietario. |
| `docs/PROTOTIPO_ZOMBIE.md` | Cómo se juega Zombie Survival, su historia y sus cifras provisionales. |
| `docs/DECISIONES_PENDIENTES.md` | Decisiones aprobadas y pendientes. |
| `docs/MONETIZACION.md` | Seguir la partida con un anuncio o un billete, la tienda, y cómo conectar AdMob, Google Play y el servidor. |
| `docs/PASE.md` | El pase: niveles, premios, estilos y lo que no tiene a propósito. |
| `docs/EN_LINEA.md` | Retar a un amigo con un código y jugar los dos a la vez, y los pasos para ponerlo en marcha. |
| `docs/IMAGEN.md` | Las técnicas de imagen, los tres niveles de calidad y por qué se usa o no cada una. |
| `docs/RENDIMIENTO.md` | Las reglas de velocidad del propietario, la estrategia de caché, la cola de trabajo y la prueba de carga. |
| `docs/IDEAS.md` | Ideas propuestas para que enganche más, para los anuncios (AdMob) y para la publicidad (Google Ads). |
| `docs/juegos/` | Especificaciones de los otros juegos. |

## Comprobaciones sin Unity

Necesitan el SDK de .NET 8:

```bash
dotnet test tools/core-tests
```

```bash
dotnet run -c Release --project tools/playtest -- run 1
```

Dentro de Unity, las mismas pruebas de reglas aparecen en `Window > General > Test Runner`, pestaña EditMode.

## Probar la app en un teléfono

En Unity, con el proyecto `BERNEOXGame/` abierto: menú **BERNEOX > Crear APK de prueba**. Al terminar se abre la carpeta con `BERNEOX-prueba.apk`. Hace falta tener instalado «Android Build Support», que se añade desde Unity Hub.

Antes, **BERNEOX > Comprobar las escenas** abre cada juego unos segundos dentro de Unity y deja las imágenes y los errores en `BERNEOXGame/Builds/escenas/`.

Para grabar un video de toda la app, con su sonido y sin abrir ninguna ventana: crea `BERNEOXGame/Assets/csc.rsp` con la línea `-define:BERNEOX_FILM` y ejecuta `Unity -batchmode -projectPath BERNEOXGame -executeMethod BerneoxFilm.Run`. Sale en `BERNEOXGame/Builds/video/`, con hojas de imágenes para repasarlo de un vistazo. Con `-partes horda,piano` graba solo esas. El guion (`Assets/Editor/BerneoxFilmScript.cs`) se ensaya antes en un minuto con la sesión `video` de `tools/playtest`. Borra `csc.rsp` al terminar.

El .apk es una versión de desarrollo: trae los anuncios de prueba, y va más lenta que la de los jugadores. No sirve para Google Play.

## Decisiones confirmadas

- Android primero; Unity 6 y C#.
- Zombie Survival en 3D y horizontal, con cámara detrás del personaje o en primera persona y joystick en pantalla.
- AdMob para los anuncios, Google Play para las compras y un servidor en Firebase (`server/`) que confirma los pagos. Todo escrito y sin conectar.
- Las salas para jugar con un amigo están en el Supabase del propietario, conectadas.
- Cuatro juegos: Zombie Survival, Piano, Memory y Ajedrez. A petición del propietario se retiraron Reflex (23 de diciembre), ¿Qué prefieres? y Trivia (29 de diciembre); el sitio de Trivia lo ocupa Ajedrez.
- COINS es una moneda interna: no se retira ni se canjea por dinero, tarjetas o criptomonedas.
- Las recompensas y los resultados críticos se validan en el servidor antes de dar COINS.
