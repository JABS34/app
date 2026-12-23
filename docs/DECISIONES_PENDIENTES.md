# Decisiones de producto

Los códigos D13, D14, D15, D16 y D17 son los del documento maestro.

## Aprobadas el 22 de diciembre de 2026

| Decisión | Valor |
| --- | --- |
| Identificador de Android | `com.berneox.app`. Falta comprobar en Google Play Console que está libre. |
| Nombre de empresa en el proyecto | BERNEOX |
| Anuncios (D14) | Sin anuncios en la primera versión |
| Compras (D15) | Sin compras en la primera versión |
| Uso sin conexión | Los juegos y los récords personales funcionan sin conexión. Cuentas, COINS y clasificaciones, solo con conexión. |
| Idiomas (D17) | Español primero |
| Público (D16) | Desde 13 años. Sustituye al «de 6 a 30» del documento maestro. No habrá una experiencia para menores de 13. |
| Primera horda | 120 s de espera y 3 zombis |
| Juegos siguientes | Las especificaciones de `docs/juegos/` |

## Pendientes

| Decisión | Por qué importa | Qué hace falta |
| --- | --- | --- |
| Quién revisa las preguntas de Trivia y las decisiones de ¿Qué prefieres? | Sin revisión no llegan a la versión final. | Una persona que las compruebe y el nombre o apodo que se guardará con cada una. Ese dato viaja dentro de la aplicación. |
| Clasificación por edades | Google Play la asigna con un cuestionario sobre el contenido. Puede salir superior a 13 años. | Responderlo con el juego terminado; hoy no hay sangre ni lenguaje ofensivo, pero algunos zombis pierden brazos, piernas o la cabeza, sin sangre y con el corte de madera. El cuestionario pregunta por ello y hay que contestar que sí. |
| Consentimiento y privacidad | Hace falta antes de recoger cualquier dato. Empezar en 13 años no lo resuelve del todo: la edad para dar permiso sobre los propios datos cambia según el país (en España son 14 años y en la Unión Europea puede llegar a 16). | Decidir en qué países se publica, política de privacidad y revisión legal. |
| Entrar con Google | El botón no aparece en la versión final hasta conectarlo. | Crear los identificadores en Google Cloud y elegir la política de privacidad. Pasos en `docs/CUENTA.md`. |
| Servidor y coste de Firebase (D13) | Sin servidor no se validan resultados ni se dan COINS. | Elegir región y plan. |
| Cuánto vale una partida en COINS | Condiciona toda la economía. | Medir antes partidas reales. |
| Guardar a mitad de partida | Hoy una partida de Zombie Survival no se puede continuar otro día. | Decidirlo tras las pruebas con personas. |
