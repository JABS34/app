# Servidor de BERNEOX

Confirma los pagos de billetes. Es el único que puede sumar billetes comprados: pregunta a Google por cada pago, lo suma una vez y contesta cuántos tiene la cuenta. **No está desplegado en ningún sitio.** Cómo ponerlo en marcha: [docs/MONETIZACION.md](../docs/MONETIZACION.md).

| Archivo | Qué hace |
|---|---|
| `src/tickets.js` | Las reglas: qué da cada paquete y cuándo se suma |
| `src/http.js` | La puerta: solo POST y JSON, con tamaño máximo |
| `src/google.js` | Quién es el jugador y qué dice Google Play de un pago |
| `src/store.js` | Las cuentas en Firestore, cada cambio en una transacción |
| `src/index.js` | La función de Firebase que lo une todo |

La app envía `POST` con el token de Google en `Authorization: Bearer …` y uno de estos cuerpos:

| `action` | Además | Para qué |
|---|---|---|
| `balance` | `spent` | Saber cuántos billetes compró la cuenta |
| `buy` | `purchase`, `spent` | Entregar un pago. Enviarlo dos veces no suma dos veces |
| `forget` | | Borrar la cuenta |

Contesta `{ "owner", "bought", "spent" }`. `owner` es un resumen cifrado del número de la cuenta: no se guarda ni el número, ni el nombre, ni el correo.

## Pruebas

```bash
npm ci
npm test
```

Las de `firestore.test.js` se saltan si no está el emulador. Con Java 21 o posterior:

```bash
npx firebase-tools emulators:exec --only firestore --project demo-berneox "npm test"
```
