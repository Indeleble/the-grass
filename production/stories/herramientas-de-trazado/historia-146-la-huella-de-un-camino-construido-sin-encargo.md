# Historia 146: Terraformación ve un camino construido aunque su tramo no tenga encargo

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **Estado**: Borrador (falta `qa-tester`, es núcleo) · **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: S
> **Origen**: recorrido del borrado contra el código (r864, 2026-12-26). Defecto que ya existe y que la 143 extendería
> **Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), regla 12 («el talud de cierre de un encargo cancelado nunca recorta un tramo de camino construido») · **ADR**: ADR-0016 (aprobado) D8
> **Manifiesto de control**: 2026-12-12b · **Ensamblado**: Simulation · **Cambia la simulación**: sí.

## El defecto
`RoadFootprints.At` solo da los tramos que tienen encargo (`RoadFootprints.cs:55-56`). `RoadNetwork.Split` deja las partes sin él (`Insert`), también cuando el tramo estaba construido. Desde que un camino construido se corta con una T, ninguna de sus dos partes sale en `At`, y `ClosingSurroundings.IsRoad` (`:21`) dice que ahí no hay camino: el cierre de un encargo cancelado puede recortarlo. Pasa igual con un tramo que nunca pidió encargo porque dejaba el terreno como estaba.

## Criterios de aceptación
- [ ] CA-H146-1: un tramo vivo que ha empezado su obra y no tiene encargo sale en `At` con su franja como huella y, como cota de cada celda, la que dé otro tramo de su camino o, si ninguno, la del terreno (la regla que ya usa `PlannedLevel`).
- [ ] CA-H146-2: con un camino construido A-B cortado por una T, `At` da en las celdas de su franja los mismos sitios con camino que antes de cortarlo.
- [ ] CA-H146-3: un tramo con encargo sale como hoy; uno sin empezar y sin encargo sigue sin salir; uno en estado final, tampoco.
- [ ] CA-H146-4: cancelar un encargo junto a un camino construido y ya cortado no cambia el terreno de su franja.

## Preguntas abiertas
- `[PREGUNTA: aplicada la recomendada]` La huella sin encargo es solo la franja: los taludes que hizo el encargo ya son terreno y no se protegen.

## Archivos (1)
`src/Simulation/Roads/RoadFootprints.cs`.
Tests: `tests/Simulation.Tests/Roads/RoadFootprintsTests.cs`.

## Dependencias
Ninguna.

## Evidencias
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
