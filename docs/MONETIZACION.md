# Seguir la partida, anuncios y billetes

Actualizado: 2026-12-23. **Todo el código está escrito y nada está conectado**: hacen falta cuentas que solo puede abrir el propietario. Hasta entonces, quien juega no ve anuncios ni tienda; los billetes que se ganan jugando sí funcionan.

## Cómo funciona

Al perder una partida que iba bien, una sola pregunta y tres respuestas:

| Respuesta | Qué pasa | Límite |
| --- | --- | --- |
| Ver un anuncio y seguir | Se ve entero y la partida continúa donde estaba. Si se cierra antes, no hay premio y se puede elegir otra cosa | 1 por partida |
| Usar 1 billete | Continúa al momento | 3 veces por partida en total, siempre 1 billete |
| No, gracias | Van los resultados | |

| Juego | Cuándo pregunta | Cómo se sigue |
| --- | --- | --- |
| Piano | Tras 12 teclas o más | Desde la tecla fallada, con los puntos. La racha empieza de cero: no se compra |
| Memory | Se acaba el tiempo con alguna pareja hecha | Con un 40 % más del tiempo del nivel, 20 segundos como mínimo |
| Zombie Survival | Tras 45 segundos o más | Se levanta con el 60 % de la vida, los zombis cercanos retroceden y hay 3 segundos sin daño |

En Ajedrez pregunta tras un jaque mate: seguir vuelve tres jugadas atrás. Los mates y la partida entre dos personas no se pierden, así que no preguntan. **Empezar otra partida es siempre gratis.**

### Billetes

Se ganan jugando: 3 de bienvenida, 1 por cada día con las tres misiones cumplidas (3 en el quinto) y 1 por cada medalla. Se recogen en el inicio. También se compran:

| Producto en Google Play | Billetes | Precio de partida |
| --- | --- | --- |
| `billetes_5` | 5 | $0,99 |
| `billetes_15` | 15 | $2,49 |
| `billetes_40` | 40 | $4,99 |

Y el pase dorado, que se paga una vez: qué da y por qué no tiene fecha de fin está en [PASE.md](PASE.md).

| Producto en Google Play | Qué da | Precio de partida |
| --- | --- | --- |
| `pase_1` | El camino dorado de «Noches de hoguera» | $3,99 |

Los precios son una propuesta. El de verdad se pone en Play Console y la app enseña el que diga Google, en la moneda de cada país.

## Qué engancha y qué no se ha usado

Lo que hace que apetezca otra: rachas con palabra, luz y sonido propios (Piano, Memory y Ajedrez), billetes que vuelan al recogerlos, una tarjeta de cinco sellos, ver lo cerca que se quedó uno y poder seguir justo ahí.

Lo que se ha dejado fuera a propósito, porque se juega desde los 13 años:

- Cuenta atrás para decidir. Las autoridades europeas de consumo señalaron [las ofertas con tiempo limitado que presionan a menores](https://www.lewissilkin.com/insights/2025/03/26/eu-bodies-act-against-gaming-companies-to-protect-children-from-in-game-purchase-102k658?page=254).
- Cajas sorpresa, precios que suben cada vez y sellos que se pierden por faltar un día.
- Esconder el «No, gracias» o el dinero real: cada paquete enseña su precio, como pide [el primero de los principios europeos sobre monedas de juego](https://www.sheppard.com/insights/blogs/eu-new-european-consumer-protection-guidelines-for-virtual-currencies-in-video-games). No son una ley, pero dicen cómo la aplicarán. También piden no mezclar varias monedas: **conviene decidir si COINS hace falta** antes de publicar.

## Ponerlo en marcha

Se puede hacer solo la parte de los anuncios y dejar la tienda para más adelante.

### 1. Anuncios

1. Crea la cuenta de [AdMob](https://admob.google.com/) y añade la app para Android. Copia el identificador de la **aplicación** (lleva `~`).
2. Crea un bloque de anuncios de tipo **bonificado**. Copia su identificador (lleva `/`).
3. En `BERNEOXGame/Assets/Resources/BERNEOX/Store/store.json`, añade a lo que ya hay:

   ```json
   {
     "adMobApplication": "ca-app-pub-0000000000000000~0000000000",
     "rewardedAd": "ca-app-pub-0000000000000000/0000000000",
     "server": ""
   }
   ```

4. Las versiones de desarrollo enseñan siempre los anuncios de prueba de Google. **No toques nunca tus anuncios reales**: puede cerrar la cuenta.

### 2. Tienda

1. Conecta antes la entrada con Google: [CUENTA.md](CUENTA.md). Sin cuenta no se puede comprar.
2. En Play Console crea el perfil de pagos, sube la app a una prueba interna y crea los cuatro productos de las tablas, todos como productos de **pago único**, con **esos mismos identificadores**.
3. En [Firebase](https://console.firebase.google.com/) usa el mismo proyecto de Google Cloud que en la entrada. Pásalo al plan Blaze, que es de pago por uso y necesita una tarjeta. Pon un aviso de presupuesto. La base de datos se crea sola en Bélgica (`europe-west1`), junto al servidor, al subirlo.
4. En Google Cloud activa **Google Play Android Developer API**, **Cloud Tasks API** (la cola de trabajo) y **Cloud Scheduler API** (el repaso de cada 6 horas).
5. En Play Console, en *Usuarios y permisos*, invita a la cuenta de servicio de la función (`NÚMERO-compute@developer.gserviceaccount.com`) con *Ver datos financieros* y *Gestionar pedidos y suscripciones*. El permiso [puede tardar horas](https://codelabs.developers.google.com/codelabs/flutter-in-app-purchases) en servir.
6. Instala y sube el servidor. Pregunta por `GOOGLE_WEB_CLIENT_ID`: es el mismo identificador web de `google.json`.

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
   npx firebase-tools deploy --only functions,firestore
   ```

7. Copia la dirección `https://…` de `tickets` que enseña al final en `"server"` de `store.json`.
8. Añade tu correo a *Prueba de licencias* en Play Console: así se compra sin pagar. Prueba una compra, una cancelada, una pendiente y una con el teléfono en modo avión justo después de pagar.

En ese mismo archivo ya están `"duels"` y `"duelsKey"`, la dirección y la clave pública de las partidas en línea. No tienen que ver con la tienda: déjalas como están. [EN_LINEA.md](EN_LINEA.md).

No hay ninguna clave que copiar. Si en `store.json` aparece un secreto de Google, o identificadores de prueba en una versión para jugadores, la compilación se detiene y dice qué pasa.

### 3. Antes de publicar

- Rellenar quién responde de BERNEOX y publicar los documentos: [PUBLICAR.md](PUBLICAR.md). Sin eso no se puede generar una versión que venda.
- En Play Console: declarar que hay anuncios y compras, edad desde 13 y seguridad de los datos. La app no usa el identificador de publicidad.
- La página web para borrar la cuenta ya está escrita. Google la exige [además de la opción dentro de la app](https://support.google.com/googleplay/android-developer/answer/13327111?hl=en), que ya está en Ajustes.
- Preguntar a una persona que sepa de leyes por los impuestos, la devolución de compras y la edad en cada país donde se publique.

## Cómo está protegido

- El teléfono nunca suma billetes comprados ni se da el pase dorado. Envía el pago al servidor, este pregunta a Google y contesta qué tiene la cuenta.
- Un pago se suma una vez aunque llegue diez. Solo sirve para la cuenta que lo hizo.
- Si se corta la conexión después de pagar, el pago queda en Google Play y se entrega al volver a abrir la tienda.
- El servidor guarda un resumen cifrado de la cuenta, cuántos billetes compró y usó, y su pase con los puntos. Ni nombre, ni correo.
- Todo el mundo recibe el trato de un adolescente en los anuncios: [tratamiento TEEN](https://developers.google.com/admob/android/next-gen/targeting), contenido para todos los públicos con supervisión como máximo y [petición de no personalizarlos](https://developers.google.com/admob/android/next-gen/migration/migrate-ad-requests).

## Lo que no hace todavía

- **Los billetes ganados jugando se guardan en el teléfono.** Quien sepa modificar la app puede darse más. No cuestan dinero y no se pueden vender ni pasar a otra persona.
- **Lo mismo pasa con el premio del anuncio**: se da en el teléfono. AdMob permite [comprobarlo desde un servidor](https://support.google.com/admob/answer/9603226?hl=en) si un día hace falta.
- **Dos teléfonos de la misma cuenta, los dos sin conexión, pueden usar los mismos billetes comprados.** Al volver la conexión cuenta el que más usó. Evitarlo obligaría a guardar un identificador de cada teléfono, y juegan menores.
- **Una compra devuelta no quita los billetes ni el pase** que ya se entregaron. Google tiene [una lista de pagos anulados](https://developers.google.com/android-publisher/voided-purchases) para hacerlo.
- No hay anuncios a pantalla completa que salgan solos. Es una decisión, no un olvido.

## Qué se ha comprobado

- El servidor: sus pruebas, también contra el emulador de la base de datos, y las tres funciones de los pagos en el emulador de Firebase, y [una prueba de carga](RENDIMIENTO.md#prueba-de-carga).
- La parte de Android: compilada con las bibliotecas reales de Google en una APK de prueba sin el juego, con el reductor de código. La conexión con el servidor se probó en un ordenador.
- Las pantallas: simuladas con el código real, en los dos temas.
- **Sin comprobar**: un anuncio real, una compra real, el servidor en la nube y todo ello en un teléfono con Unity.
