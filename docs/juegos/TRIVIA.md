# Trivia

**Aprobada el 22 de diciembre de 2026 y programada.** Las cifras son provisionales. Se comprobó en simulación; falta probarlo en un teléfono. Hay 35 preguntas de las 350 previstas, y **ninguna está revisada todavía**.

## Reglas

- Cada partida tiene 10 preguntas con cuatro respuestas: 4 fáciles, 4 de dificultad media y 2 difíciles, en ese orden. Así las puntuaciones se pueden comparar.
- Aparecen los siete temas en todas las partidas.
- Hay 20 s por pregunta. El tiempo se puede quitar, y entonces el récord va aparte.
- Tras responder se ve la respuesta correcta y una explicación breve. No hay prisa para leerla.
- Puntos: 100, 150 y 200 según la dificultad. Cada acierto seguido suma 10 más que el anterior, hasta 50. El máximo son 1750.
- La pausa esconde la pregunta.

## Preguntas

Están en `BERNEOXGame/Assets/Resources/BERNEOX/Trivia/questions.json` y viajan en la aplicación. Cada una guarda tema, dificultad, edad recomendada, fuente, persona que la revisó y fecha.

- La lista para revisar es [PREGUNTAS_TRIVIA.md](PREGUNTAS_TRIVIA.md).
- El Editor y las versiones de desarrollo usan también las preguntas sin revisar, y lo avisan.
- La versión final solo usa las revisadas. Hacen falta 12 fáciles, 12 medias y 6 difíciles; con menos, el catálogo muestra Trivia «En planes».

```bash
python3 tools/trivia/review.py
```

Comprueba las preguntas y actualiza la lista. Para anotar una revisión:

```bash
python3 tools/trivia/review.py approve "Nombre" 1-20 25
```

Elegir un solo tema queda para cuando cada uno tenga 30 preguntas o más; con menos se repetirían enseguida.

## Progresión y datos

Récord con tiempo y sin él, mejor racha y aciertos por tema. Una partida abandonada no cambia los récords, pero sus preguntas cuentan como vistas. Todo se guarda en el dispositivo y no da COINS.

## Criterios de aceptación

| Criterio | Estado |
| --- | --- |
| No se repite ninguna pregunta en la misma partida ni en las dos siguientes | Con pruebas y simulado |
| El orden de las respuestas cambia cada vez | Se mezclan al azar en cada pregunta; con pruebas |
| No se publica ninguna pregunta sin fuente ni revisión | Con pruebas y simulado; falta comprobarlo en un APK |
| El texto más largo cabe con el tamaño de letra grande | Simulado en pantalla corta con los textos más largos que admite `review.py` |
