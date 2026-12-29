# ¿Qué prefieres? (Would You Rather)

**Aprobada el 22 de diciembre de 2026 y programada.** Las cifras son provisionales. Se comprobó en simulación; falta probarlo en un teléfono. Están escritas las 150 decisiones necesarias, y **ninguna está revisada todavía**.

## Reglas

- Se presentan dos opciones y se elige una. No hay respuesta correcta ni puntos.
- Una ronda tiene 10 decisiones al azar, de todos los temas o de uno. Se puede saltar cualquiera, pero la ronda solo cuenta para el pase, las misiones y las medallas si se eligen al menos 5.
- Al final se muestra un resumen de lo elegido.

### ¿Cuánto me conoces?

Para dos personas con un solo móvil.

- Una elige en secreto, las puertas se cierran y pasa el móvil. La otra adivina qué eligió. Después cambian los papeles: 10 decisiones, 5 para cada una.
- «Mano en el fuego» es para cuando se está muy seguro. Se puede hacer una vez por persona y solo cambia lo que se cuenta al final.
- Hay 3 decisiones de repuesto para cambiar las que no gusten.
- Al final se ve cuánto se conocen, lo que acertó cada una y una decisión de la que hablar.
- **Ni los nombres ni lo elegido se guardan ni salen del móvil.**

### Retar a un amigo

Con un código, los dos responden las mismas diez decisiones y al final se ve en cuántas coinciden. Nadie gana. El código lleva lo elegido, así que solo lo ve quien lo recibe, y se avisa antes de mandarlo. Detalles en [EN_LINEA.md](../EN_LINEA.md).

## Controles y contenido

- Dos tarjetas grandes, una encima de otra, y un botón para saltar. Se tocan o se tira de ellas con el dedo. Al elegir, la elegida crece y la otra se apaga; con movimiento reducido no cambian de tamaño.
- El lugar de cada opción se sortea, para que ninguna tenga ventaja.
- Temas: superpoderes, viajes, comida, imposibles y vida diaria, con 30 decisiones cada uno.
- Quedan fuera la violencia, la sexualidad, las sustancias, la religión, la política y las comparaciones entre personas.

Las decisiones están en `BERNEOXGame/Assets/Resources/BERNEOX/Choices/dilemmas.json`. La lista para revisar es [DECISIONES_QUE_PREFIERES.md](DECISIONES_QUE_PREFIERES.md). El Editor y las versiones de desarrollo usan también las que están sin revisar, y lo avisan. La versión final necesita 150 revisadas; con menos, el catálogo muestra el juego «En planes».

```bash
python3 tools/choices/review.py
```

Comprueba las decisiones y actualiza la lista. Para anotar una revisión:

```bash
python3 tools/choices/review.py approve "Nombre" all
```

## Progresión y datos

Se cuentan las rondas terminadas, las decisiones vistas de cada tema y las veces que se completó. Lo elegido no se guarda, salvo en los retos que uno manda o contesta. No hay porcentajes de otras personas: exigen servidor y una decisión de privacidad, y hasta entonces no se muestran ni se inventan.

## Criterios de aceptación

| Criterio | Estado |
| --- | --- |
| Ninguna decisión se repite hasta agotar su tema, ni en dos rondas seguidas | Con pruebas y simulado |
| Las dos opciones ocupan el mismo espacio y no hay una preseleccionada | Con pruebas y simulado |
| Las elecciones no salen del dispositivo sin querer | Solo viajan en el código de un reto, si se manda. El resto no se guarda ni se envía |
| El texto más largo cabe con el tamaño de letra grande | Simulado en pantalla larga y corta |
