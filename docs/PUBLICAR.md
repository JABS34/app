# Lista para publicar BERNEOX

Sale de los consejos que dio el propietario el 28 de diciembre de 2026 (documentos, tiendas de aplicaciones, seguridad) y de las normas de Google Play. **Los textos legales son borradores**: los escribió un programa a partir de lo que la aplicación hace de verdad, y tiene que leerlos una persona que sepa de leyes antes de cobrar nada.

## Los documentos

| Documento | Qué contesta |
| --- | --- |
| Condiciones de uso | Quién puede jugar, qué no se puede hacer, qué son los billetes y el pase |
| Privacidad | Qué datos hay, dónde están, cuánto tiempo y cómo borrarlos |
| Compras y devoluciones | Cuándo se devuelve el dinero y cómo pedirlo |
| Licencia de la aplicación | El permiso para usarla, y las letras y obras de otros |

- Se escriben una sola vez, en `BERNEOXGame/Assets/Resources/BERNEOX/Legal/`. De ahí salen la página dentro de la aplicación y las páginas web.
- Se leen **antes de entrar** y en Ajustes, en Más opciones. Sin conexión también.
- Solo hablan de lo que esa versión tiene: sin tienda no se habla de pagos, sin anuncios no se nombra a AdMob.

## Lo que tienes que rellenar

En `BERNEOXGame/Assets/Resources/BERNEOX/Legal/owner.json`:

| Dato | Qué poner |
| --- | --- |
| `name` | Tu nombre completo o el de tu empresa |
| `address` y `country` | Domicilio y país. Google Play también los enseña a quien vende |
| `mail` | Un correo de contacto. Mejor uno nuevo solo para BERNEOX: lo verá todo el mundo |
| `date` | El día desde el que valen, escrito como se lee: `1 de febrero de 2027` |
| `reviewedBy` | Quién los ha revisado. No se enseña a nadie |

Mientras falte algo, los documentos dicen «Borrador» y **no se puede generar una versión para jugadores que tenga anuncios, tienda, partidas en línea o entrada con Google**.

## Lo que he propuesto y tienes que decidir tú

- Devolver el dinero durante 14 días si no se ha usado nada de lo comprado.
- Permitir que cualquiera grabe sus partidas y gane dinero con sus vídeos: es publicidad gratis.
- Que se aplique la ley de tu país.

## Preguntas para la persona que sepa de leyes

- La edad para dar permiso sobre los propios datos en cada país donde se publique. No he podido confirmar la de Ecuador.
- Cuánto tiempo hay que guardar los pagos y qué impuestos llevan.
- Si hace falta un representante en la Unión Europea para venderla allí.

## Las páginas web

Google pide dos direcciones: la de la privacidad y la de [borrar la cuenta sin tener la aplicación](https://support.google.com/googleplay/android-developer/answer/13327111?hl=es). Las dos se escriben solas desde los mismos textos. La de borrar funciona de verdad: se entra con Google y el servidor borra la cuenta.

Para verlas en tu ordenador, aunque falten datos:

```bash
node tools/legal/pages.js --draft vista-previa
```

Para publicarlas, desde `server/`, con todo lo demás conectado ([MONETIZACION.md](MONETIZACION.md)):

```bash
npx firebase-tools deploy --only hosting
```

En Google Cloud, en el identificador web, añade la dirección de la página en *Orígenes autorizados de JavaScript*. Sin eso, el botón de Google de esa página no sale.

## En Play Console

- [ ] Política de privacidad: `https://…/privacidad.html`
- [ ] Borrado de cuentas: `https://…/borrar-cuenta.html`
- [ ] Acceso para quien revisa: todo se puede usar **sin cuenta**, entrando como invitado. Comprar pide una cuenta de Google cualquiera, así que no hace falta dar ninguna de prueba.
- [ ] Edad: desde 13 años. En el cuestionario, contestar que hay miedo y violencia leve, sin sangre, y que algunos zombis pierden partes del cuerpo.
- [ ] Interacción entre usuarios: con las partidas en línea conectadas, contestar que sí. Explicar que solo juega junto quien se pasa un código, sin nombres, mensajes ni desconocidos.
- [ ] Anuncios: sí, solo con premio y solo si se piden.
- [ ] Compras: sí, entre 0,99 y 4,99.
- [ ] Seguridad de los datos, con esta tabla:

| Dato | ¿Se recoge? | Para qué |
| --- | --- | --- |
| Nombre y correo | No. El nombre solo se queda en el teléfono | Saludar |
| Identificador de la cuenta | Sí, si se compra: un código que no dice quién es | Dar lo comprado |
| Historial de compras | Sí, si se compra | Dar lo comprado y devolver |
| Datos del teléfono y uso del anuncio | Sí, los recoge AdMob si se pide un anuncio | Anuncios |
| Cómo va una partida en línea | Sí, mientras dura la sala, sin saber de quién es | Que el otro lo vea |
| Ubicación, contactos, fotos, micrófono | No | — |

La tabla vale para la versión con anuncios, tienda y partidas en línea. AdMob publica [su propia lista](https://developers.google.com/admob/android/privacy/play-data-disclosure): compárala el día que rellenes el formulario.

## Antes del primer jugador

- [ ] Copia de seguridad de la base de datos activada: `server/README.md`
- [ ] Prueba de carga pasada: `docs/RENDIMIENTO.md`
- [ ] Las preguntas de Trivia y las decisiones de ¿Qué prefieres?, revisadas por una persona
- [ ] Una partida entera de cada juego en un teléfono de verdad

BERNEOX le pide a Unity que no mande estadísticas del teléfono (`submitAnalytics`). Compruébalo en *Project Settings* al abrir el proyecto: algunas licencias no dejan apagarlo, y entonces hay que decirlo en la privacidad.
