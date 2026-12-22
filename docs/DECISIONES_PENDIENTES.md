# Decisiones de producto pendientes

Lo de este documento son **propuestas**. Ninguna está aprobada. Los códigos D13, D14, D15, D16 y D17 son los del documento maestro.

## Bloquean publicar

| Decisión | Por qué importa | Propuesta |
| --- | --- | --- |
| Identificador de Android y nombre de empresa | El identificador no se puede cambiar después de publicar. Hoy es `com.UnityTechnologies.com.unity.template.urpblank` y la empresa es `DefaultCompany`. | Elegir un identificador propio, por ejemplo `com.berneox.app`, y comprobar que está libre. |
| Público objetivo, de 6 a 30 años (D16) | Si incluye menores, cambian las normas de anuncios, datos y contenido. Un juego de zombis puede recibir una clasificación superior a 6 años. | Decidir si el público empieza en 13 o si habrá una experiencia separada para menores. |
| Clasificación por edades | Google Play la asigna con un cuestionario sobre el contenido. | Responderlo con el juego terminado; hoy no hay sangre ni lenguaje ofensivo. |

## Bloquean anuncios, compras y COINS

| Decisión | Por qué importa | Propuesta |
| --- | --- | --- |
| Consentimiento y privacidad | Hace falta antes de recoger datos o mostrar anuncios. Con menores puede exigir permiso de madres, padres o tutores. | No integrar nada que recoja datos hasta tener política de privacidad y revisión legal. |
| Anuncios (D14) | Con menores no puede haber anuncios personalizados. | Sin anuncios en la primera versión. |
| Compras (D15) | Exigen verificación en el servidor y control parental. | Sin compras en la primera versión. |
| Servidor y coste de Firebase (D13) | Sin servidor no se pueden validar resultados ni dar COINS. | Elegir región y plan antes de crear el proyecto de Firebase. |
| Cuánto vale una partida en COINS | Condiciona toda la economía. | Decidirlo después de medir partidas reales. |

## No bloquean

| Decisión | Propuesta |
| --- | --- |
| Uso sin conexión | Los juegos y los récords personales funcionan sin conexión. Cuentas, COINS y clasificaciones, solo con conexión. |
| Idiomas (D17) | Español primero. |
| Duración de una partida | Hoy no hay guardado a mitad de partida. Decidir si hace falta tras las pruebas con personas. |
| Espera antes de la primera horda | El documento maestro propone 60 s; el juego usa 120 s para que dé tiempo a aprender. |
| Zombis de la primera horda | El documento maestro propone 5; el juego usa 3 para que sea fácil. |
