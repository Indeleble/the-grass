# Historia 157-4: Demoler un muro desde Editar: el muro marcado se ve

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **MVP**: sí
> **Estado**: En curso · **Rama**: sesion/r1153-muro-editar
> **Capa**: Presentación · **Tipo**: Integración · **Estimación**: M
> **Origen**: partición de la historia 157 (2026-12-30).
> **Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (aprobada); `interfaz/herramientas-de-trazado` (aprobada) · **ADR**: ADR-0016 D2 (aprobado)

## Criterios de aceptación
- [ ] Lo que se dibuja de los muros construidos distingue los marcados de los demás, y vuelve a la normalidad al quitar la marca. Test antes.
- [ ] El muro marcado se ve distinto, con un color que ya está en el aspecto del plano (captura).
- [ ] Al demolerlo, la malla desaparece y el agua que retenía baja (captura y partida).

## Archivos (5)
- src/Presentation/Tools/BuiltWalls.cs
- src/Presentation/Tools/BuiltWallSight.cs
- src/Game/Tools/BuiltWallsNode.cs
- src/Game/Valley/ValleyTools.cs
- src/Game/Valley/ValleyView.cs

## Qué mirar en la captura
Un muro libre construido junto al río: marcado antes de confirmar, desaparecido después, y el agua que retenía bajando.

## Evidencias
**Fallo inicial** (firmas puestas, sin comportamiento):
- `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~BuiltWall" -m:1` → 3 fallan de 39: `TheMarkedWall_IsToldFromTheOthers`, `WithTheMarkTakenAway_TheWallIsAsTheOthersAgain` y `AMarkedWallThatJoinsAnother_IsItsOwnRun` (`Assert.Equal() Failure: Collections differ`).

## Dependencias
Historia 157-3.

## Definición de hecho (copiada de CLAUDE.md)
- Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
