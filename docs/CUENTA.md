# Entrar con Google o como invitado

## Cómo funciona

Al abrir la aplicación se arma el logo y después se elige cómo entrar.

| Quién | Qué ve al abrir | Qué puede hacer |
| --- | --- | --- |
| Invitado | El logo y la página de entrada. Si Google no está conectado, solo la primera vez | Jugar a todo, con sus récords en el teléfono |
| Con sesión de Google | El logo y directamente los juegos | Lo mismo, y comprar billetes cuando la tienda esté conectada |

Desde Perfil se puede entrar o cerrar la sesión. Los récords son del teléfono: no se borran al cambiar de cuenta.

En el teléfono solo se guarda el nombre para saludar. No se guardan el correo, la foto ni ninguna clave de Google.

## Estado

El código está completo y simulado, pero **Google todavía no está conectado**: falta el identificador que solo puede crear el propietario. Mientras tanto:

- En una versión de desarrollo el botón de Google aparece y explica qué falta.
- En la versión final el botón no aparece, para no enseñar algo que no funciona.

## Conectar Google

1. En [Google Cloud Console](https://console.cloud.google.com/) crea un proyecto para BERNEOX.
2. Rellena la pantalla de consentimiento con el nombre de la aplicación, el correo de contacto y la dirección de la política de privacidad ([PUBLICAR.md](PUBLICAR.md)).
3. Crea un identificador de cliente OAuth de tipo **Aplicación web**. Copia el identificador, que termina en `.apps.googleusercontent.com`.
4. Crea otro identificador de tipo **Android** con el paquete `com.berneox.app` y la huella SHA-1 de la firma. Hace falta uno por cada firma: la de pruebas, la tuya y la de Google Play.
5. Crea el archivo `BERNEOXGame/Assets/Resources/BERNEOX/Account/google.json` con el identificador **web**:

   ```json
   { "webClientId": "123456789012-ejemplo.apps.googleusercontent.com" }
   ```

6. Genera la aplicación y prueba la entrada en un teléfono con una cuenta de Google. En el Editor de Unity no funciona.

El identificador es público. El **secreto** que Google entrega con él no lo es: no debe estar en el proyecto. Si aparece en ese archivo, la compilación se detiene.

Al compilar, `Assets/Editor/BerneoxGoogleBuild.cs` añade las bibliotecas de Google y el puente de Android. Sin `google.json` no añade nada.

## Qué comprobar la primera vez

- Que la cuenta se elige y vuelve el nombre. El puente ya se compiló con estas mismas bibliotecas en una APK de prueba, pero nunca ha hablado con Google.
- Que la entrada también funciona en la versión final. Sin anuncios ni tienda, esa versión no pide permiso de internet, porque la conexión la hace Google Play Services. Si solo falla ahí, revisa primero `Assets/Editor/BerneoxAndroidPrivacy.cs`.

## Compras y mejoras

Comprar exige haber entrado con Google, y además un servidor que confirme la cuenta y el pago. El servidor está escrito en `server/` pero **sin desplegar**, así que hoy no se vende nada. Los pasos están en [MONETIZACION.md](MONETIZACION.md). La regla está en `Purchases.GateFor`, con pruebas.

Con la tienda conectada, en Ajustes aparece «Borrar mi cuenta de BERNEOX», que la quita del servidor con los billetes comprados que queden.
