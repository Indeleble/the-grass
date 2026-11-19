---
paths:
  - "src/Game/**/*"
---
# Reglas: presentación (Godot)

- Solo presentación y entrada. Aquí no hay reglas del juego.
- Se lee el estado de `Simulation` y se le envían comandos. Nunca se escribe estado directamente.
- El terreno se toca solo a través de `ITerrainView`.
- Lo costoso (mallas, generadores, actualización de chunks) va fuera del hilo principal cuando se pueda, y se mide.
- En `_Process`/`_PhysicsProcess` todo se escala por `delta`, y no se reserva memoria por fotograma (`new`, LINQ, `GetNode` en bucles): se cachea en `_Ready`.
- Lo visible se verifica con una captura de godot-mcp-runtime y la revisión del usuario.
