# Partidas simuladas

Carga las escenas y los scripts reales de BERNEOX sobre un sustituto pequeño de Unity y juega con dedos simulados. Sirve para encontrar fallos de lógica e interfaz sin abrir el Editor. **No sustituye a Unity ni a un teléfono**: la física es aproximada, y no comprueba sombreadores, importación ni rendimiento.

```bash
dotnet run -c Release --project tools/playtest -- run 1
```

| Sesión | Qué hace |
| --- | --- |
| `catalog` | Recorre el catálogo y los ajustes |
| `run` | Una visita completa, del catálogo a la derrota y vuelta |
| `cases` | Situaciones que fallaron una vez |
| `reflex` | Dos partidas de Reflex, con pausas, fallos y récords |
| `memory` | Los seis primeros niveles de Memory, con pausa y tiempo agotado, y uno sin límite |
| `trivia` | Tres partidas de Trivia y otra con los textos más largos y letra grande |
| `soak` | Una partida larga, con el resultado de cada horda |
| `inspect` | Objetos en el aire y cantidad de objetos a la vista |

El número es la semilla. En `catalog`, `reflex`, `memory` y `trivia`, las semillas pares usan una pantalla corta y el tema claro. Un tercer parámetro indica una carpeta donde guardar imágenes: `view.py` dibuja la escena con Blender y `shots.js` compone la interfaz y busca textos cortados o controles solapados.
