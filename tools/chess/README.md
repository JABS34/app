# Ajedrez: mates y rivales

Usa las mismas reglas que la app (`BERNEOXGame/Assets/Scripts/Core/Chess`).

```bash
dotnet run -c Release --project tools/chess -- mates 50 mates.txt
```

Juega partidas contra sí mismo durante 50 segundos y guarda las posiciones con un solo mate en una, dos o tres jugadas.

```bash
dotnet run -c Release --project tools/chess -- league 4
```

Enfrenta a cada rival con el siguiente, cuatro partidas, para ver que cada uno es más difícil que el de antes.
