# BERNEOX

App Android con varios juegos, hecha en **Unity 6 y C#** (`BERNEOXGame/`), con un servidor pequeño en Firebase (`server/`). El propietario habla español: respóndele en español y sin tecnicismos. Dónde está cada cosa: `README.md`. Qué funciona y qué falta: `docs/PROGRESS.md`.

## Reglas permanentes del propietario

Pidió el 23 de diciembre de 2026 que se tengan presentes siempre, en este proyecto y en los demás, y que se apliquen las que hagan falta en cada uno. Cómo se aplica cada una aquí, con lo que no encaja y por qué: `docs/RENDIMIENTO.md`.

- **Tecnología de las apps nuevas**: React Native con Expo y Expo Go, con servidor y base de datos. BERNEOX sigue en Unity: es un juego 3D ya hecho y Expo Go no puede ejecutarlo.
- **Que nunca vaya lenta**: esqueletos de carga; imágenes WebP o AVIF; listas largas virtualizadas; sin renderizados innecesarios; código dividido por página; scripts de terceros después; render en servidor o compilación; fuentes propias y pocos grosores; estáticos en CDN y en caché; Brotli.
- **Peticiones**: sin llamadas duplicadas, retardo en búsquedas y autocompletado, resultados por páginas, en paralelo lo que no depende entre sí.
- **Servidor y datos**: sin consultas N+1, índices para lo más común y revisarlos, solo las columnas necesarias, pool de conexiones, servidor en la región de la base de datos, varias instancias.
- **Caché**: una estrategia escrita, para no procesar lo mismo mil veces.
- **Trabajo lento en segundo plano**: correos, reportes y avisos a terceros van a una cola con reintentos.
- **Medir**: OpenTelemetry para las peticiones lentas y velocidad de los usuarios reales.
- **Antes de lanzar**: prueba de carga con tráfico simulado hasta que algo falle, y agentes que busquen errores.

### Imagen de juegos y paisajes

Pedido el 28 de diciembre de 2026, para siempre y para cualquier juego o paisaje: repasar esta lista cada vez y usar **solo lo que haga falta**, porque el juego tiene que ir **fluido, sin tirones**. Lo caro va solo en el nivel alto de calidad y se apaga solo si el teléfono no puede. Cuáles usa BERNEOX y por qué no las demás: `docs/IMAGEN.md`.

- **Superficies**: ruido procedural (un plano liso se vuelve arena), mapa de normales (abre grietas en las rocas), mapa de rugosidad, oclusión ambiental.
- **Luz**: sombras direccionales suaves, luz que rebota (global illumination), dispersión subsuperficial, luz de borde Fresnel, reflejo planar, cáusticas del agua, niebla volumétrica, resplandor emisivo (bloom), tonos ACES.
- **Acción**: destello al disparar, marcas de impacto, objetos que se rompen, partículas, trazadoras y estelas, retroceso y temblor de cámara, profundidad de campo y desenfoque de movimiento.

## Cómo se trabaja aquí

- Se juega desde los 13 años: sin sangre, sin cajas sorpresa, sin cuentas atrás para comprar y con «No, gracias» siempre a la vista.
- Nada de compras, premios o entradas con cuenta que parezcan reales sin serlo. Lo que se paga lo confirma el servidor.
- Las reglas de los juegos van en `BERNEOXGame/Assets/Scripts/Core`, sin Unity y con pruebas en `Assets/Tests/EditMode`. La interfaz se hace desde el código con `BerneoxUi`.
- La música solo puede ser de dominio público: `PianoTests` lo comprueba.
- No marques preguntas de Trivia ni decisiones de ¿Qué prefieres? como revisadas: solo lo hace una persona.
- Tras un cambio: `dotnet test tools/core-tests`, `npm test` en `server/` y las sesiones de `tools/playtest` que toque. Lo que enseña el simulador se llama siempre «simulado»: no es Unity.
- Mantén al día `docs/PROGRESS.md`.
