# Servidor de BERNEOX

Son dos cosas que no dependen una de otra:

- **Los pagos** (`src/`, para Firebase). Es el único que puede dar lo que se paga: pregunta a Google por cada pago, lo suma una vez y contesta qué tiene la cuenta. **No está desplegado en ningún sitio.** Cómo ponerlo en marcha: [docs/MONETIZACION.md](../docs/MONETIZACION.md).
- **Las salas** para jugar con un amigo (`supabase/`). Están puestas en el Supabase del propietario: [docs/EN_LINEA.md](../docs/EN_LINEA.md).

| Archivo | Qué hace |
|---|---|
| `src/tickets.js` | Las reglas: qué da cada producto y cuándo se suma |
| `src/http.js` | La puerta: solo POST y JSON, con tamaño máximo |
| `src/google.js` | Quién es el jugador y qué dice Google Play de un pago |
| `src/store.js` | Las cuentas en Firestore, sin bloquearlas |
| `supabase/migrations` | Las salas donde dos personas juegan a la vez: qué se puede decir y cuándo empieza |
| `src/jobs.js` | Lo que se hace después, en una cola con reintentos |
| `src/limit.js` | Cuántas veces puede llamar una cuenta, o una conexión, en un minuto |
| `src/traces.js` | Las peticiones lentas o fallidas, con OpenTelemetry |
| `src/index.js` | Las tres funciones de Firebase: la puerta de los pagos (`tickets`), la cola (`finish`) y el repaso cada 6 horas (`sweep`) |
| `firestore.indexes.json` | Qué datos no necesitan índice |

La app envía `POST` con el token de Google en `Authorization: Bearer …` y uno de estos cuerpos:

| `action` | Además | Para qué |
|---|---|---|
| `balance` | `account`, `spent`, `points` | Saber qué tiene la cuenta, y contar lo que ha usado el teléfono |
| `buy` | `purchase`, `account`, `spent`, `points` | Entregar un pago. Enviarlo dos veces no suma dos veces |
| `forget` | | Borrar la cuenta |

Contesta `{ "owner", "account", "bought", "spent", "passes": { "pase_1": 1200 } }`.

- `owner` es un resumen cifrado del número de la cuenta de Google. Con él se pide el pago a Google Play. No se guarda ni el número, ni el nombre, ni el correo.
- `account` es un número al azar que se crea con la primera compra. El teléfono lo devuelve junto a los billetes que ha usado (`spent`). Si no coincide con la cuenta que pregunta, esos usados no se cuentan: así, en un teléfono compartido, lo que gasta una persona no se le quita a otra.
- Los puntos son los del pase; se guarda el número más alto y solo si la cuenta lo compró.

| En Firestore | Qué guarda |
|---|---|
| `accounts/{owner}` | `id`, `bought`, `passes` y, en `said`, lo que ha contado el teléfono |
| `purchases/{resumen del pago}` | `account`, `tickets`, `order`, `product`, `test`, `at`. Mientras falte avisar a Google, también `unfinished` y `left` |

Borrar una cuenta es borrar su documento. Los pagos se quedan, por si hay que responder por uno, pero ya no dicen de quién eran.

## Las salas

Son una función de PostgreSQL, `public.duels`, y no tienen nada que ver con el dinero. La app envía `POST` a `/rest/v1/rpc/duels` sin cuenta, con una clave al azar (`key`) que solo conoce ese teléfono y que cambia en cada sala.

| `action` | Además | Para qué |
|---|---|---|
| `open` | `game`, `variant`, `seed`, `edition` | Abrir una sala. Contesta sus 6 letras |
| `join` | `room`, `editions` | Entrar. Se rechaza a un tercero, y a quien tenga otra versión de las preguntas |
| `tell` | `room`, `ready`, `step`, `mark`, `done` | Decir cómo va uno y saber cómo va el otro |
| `tell`, en una partida de ajedrez | `heard`, `say` | Decir una jugada, y oír todo lo dicho desde el lugar `heard` de la lista |
| `leave` | `room` | Irse |

Cuando los dos están listos, la sala da 4 segundos para empezar a la vez. Vive media hora desde la última novedad y una tarea la borra cada hora. Lo que se dice solo se apunta si quien habla ya ha oído todo lo anterior: así, repetir un envío no hace daño y los dos tienen la misma lista.

Las tablas están en el esquema `berneox`, cerradas a todos. Desde fuera solo se puede llamar a la función.

Se cree lo que dice cada teléfono, porque no se gana nada. Si un día hubiera premios, esto habría que cambiarlo antes.

## Pruebas

```bash
npm ci
npm test
```

Las de las salas usan una base de datos que va dentro del programa. Contra un PostgreSQL de verdad, que comprueba además lo que pasa cuando dos llaman a la vez: `DATABASE_URL=postgres://… npm test`, solo en este ordenador.

Las de `firestore.test.js` se saltan si no está el emulador. Con Java 21 o posterior:

```bash
npx firebase-tools emulators:exec --only firestore --project demo-berneox "npm test"
```

## Prueba de carga

Un público simulado que sube hasta que algo se rompe y, al final, cuenta los billetes de cada cuenta. Todo ocurre en este ordenador; **no llama nunca al servidor de verdad**. Dura menos de un minuto.

```bash
npm run load
```

Así prueba solo el programa, con las cuentas en memoria. Con la base de datos y varias instancias:

```bash
npx firebase-tools emulators:exec --only firestore --project demo-berneox "npm run load"
```

Las salas tienen la suya, con parejas que juegan al ajedrez a la vez. Con `DATABASE_URL` usa un PostgreSQL de este ordenador, y con `ROOMS_ADDRESS`, uno que ya esté detrás de su puerta. **Nunca contra las de los jugadores.**

```bash
npm run load:rooms
```

Los últimos resultados están en [docs/RENDIMIENTO.md](../docs/RENDIMIENTO.md#prueba-de-carga).

## Copias de seguridad

**Todavía no hay ninguna: se activan al poner el servidor en marcha, y estos pasos no se han ensayado.** Se escriben en Cloud Shell, la terminal que se abre desde la web de Google Cloud, con el proyecto ya elegido. Google cobra el espacio que ocupan.

Una sola vez, al crear la base de datos:

```bash
# Impide borrarla por error y guarda cada cambio de los últimos 7 días, minuto a minuto
gcloud firestore databases update --database='(default)' --delete-protection --enable-pitr
# Una copia entera cada día, que se guarda 14 días y se borra sola
gcloud firestore backups schedules create --database='(default)' --recurrence=daily --retention=14d
```

Cada mes, mira que sigan haciéndose: `gcloud firestore backups list --location=europe-west1`.

Para recuperar los datos, siempre en una base de datos nueva, sin tocar la que hay:

1. Si el error fue hace menos de 7 días, copia el minuto anterior a que pasara, en hora UTC:
   ```bash
   gcloud firestore databases clone --source-database='projects/PROYECTO/databases/(default)' --snapshot-time=2027-01-31T10:20:00.00Z --destination-database=recuperada
   ```
   Si fue antes, usa una copia diaria, con el nombre que da la lista:
   ```bash
   gcloud firestore databases restore --source-backup=projects/PROYECTO/locations/europe-west1/backups/COPIA --destination-database=recuperada
   ```
2. Ábrela en la consola de Firebase y comprueba que las cuentas y los pagos están.
3. Cambia `(default)` por `recuperada` en `firebase.json`, para que tenga **las mismas reglas que la cierran a todo el mundo**, y `getFirestore()` por `getFirestore('recuperada')` en `src/index.js`. Despliega.
4. Actívale las copias con los dos primeros comandos, cambiando el nombre.

Al volver atrás también vuelven las cuentas que alguien borró después de esa copia, y se pierden los pagos posteriores, que hay que buscar en los pedidos de Play Console. Por eso se empieza siempre por la copia más reciente que esté bien, y las copias duran solo 14 días.

## Ver las peticiones lentas

En Google Cloud, en *Logging*, con este filtro. Cada línea dice qué paso tardó:

```text
resource.type="cloud_run_revision" jsonPayload.message="slow request"
```
