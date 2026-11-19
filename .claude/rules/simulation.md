---
paths:
  - "src/Simulation/**/*"
  - "src/ModApi/**/*"
  - "tests/Simulation.Tests/**/*"
---
# Reglas: simulación (C# puro)

- Prohibido `using Godot` y cualquier tipo de Godot. Lo mismo en `src/ModApi`.
- Determinismo: RNG con semilla inyectada. Sin `DateTime.Now`, sin `Random` global ni `Random.Shared`, sin `string.GetHashCode()` para semillas (usar un hash estable), y sin iterar `Dictionary`/`HashSet` cuando el orden afecte al resultado (usar colecciones con orden estable).
- El orden dentro de un tick está definido y documentado. Lo que avanza por día o por evento no se calcula por tick.
- Sin números mágicos: balance, contenido y parámetros se leen de `data/`. Las excepciones (constantes universales, valores técnicos internos) llevan un comentario que las justifica.
- Los IDs de texto de `data/` se convierten a enteros al cargar; en los bucles de la simulación no se busca por texto.
- El estado solo cambia mediante comandos (del jugador, de otro sistema o de un mod). Ningún sistema escribe el estado de otro.
- Cada sistema tiene tests con semilla fija. Lo que no puede ser exacto (agua, suelo) se prueba por propiedades: conservación de masa, rangos y estabilidad, con tolerancias sacadas de `data/` o de `pruebas.md`.
- El estado se puede serializar para el guardado.
