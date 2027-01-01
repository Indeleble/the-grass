# Historia 157-4: Demoler un muro desde Editar: el muro marcado se ve

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **MVP**: sí
> **Estado**: Hecha (2027-01-01)
> **Capa**: Presentación · **Tipo**: Integración · **Estimación**: M
> **Origen**: partición de la historia 157 (2026-12-30).
> **Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (aprobada); `interfaz/herramientas-de-trazado` (aprobada) · **ADR**: ADR-0016 D2 (aprobado)

## Criterios de aceptación
- [x] Lo que se dibuja de los muros construidos distingue los marcados de los demás, y vuelve a la normalidad al quitar la marca. Test antes. — `BuiltWallMarkTests`
- [ ] El muro marcado se ve distinto, con un color que ya está en el aspecto del plano (captura). — rojo de lo no construible; **captura pendiente**.
- [ ] Al demolerlo, la malla desaparece y el agua que retenía baja (captura y partida). — la malla: `TakeDrawing_AfterTheWallsAreDemolished_GivesAnEmptyDrawingOnce`; **captura y agua pendientes**.

## Archivos (5)
- src/Presentation/Tools/BuiltWalls.cs
- src/Presentation/Tools/BuiltWallSight.cs
- src/Game/Tools/BuiltWallsNode.cs
- src/Game/Valley/ValleyTools.cs
- src/Game/Valley/ValleyView.cs

## Qué mirar en la captura
Captura **pendiente** (sesión sin Godot). Con un muro libre construido junto al río, embalsando:
- antes de marcar, el muro en el color de siempre; tras Supr en Editar, **todo el muro recto** en rojo y los demás igual;
- «Descartar» le devuelve el color;
- tras confirmar, la malla desaparece y el agua que retenía baja;
- con el juego en pausa entre confirmar y aplicar (ver la decisión de abajo).

## Evidencias
**Fallo inicial** (firmas puestas, sin comportamiento):
- `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~BuiltWall" -m:1` → 3 fallan de 39: `TheMarkedWall_IsToldFromTheOthers`, `WithTheMarkTakenAway_TheWallIsAsTheOthersAgain` y `AMarkedWallThatJoinsAnother_IsItsOwnRun` (`Assert.Equal() Failure: Collections differ`).

**Verde final** (2026-12-30): `dotnet build -m:1` 0 advertencias; `dotnet format --verify-no-changes` sin cambios; `dotnet test tests/Presentation.Tests --filter "Category!=Slow" -m:1` → 3801 de 3801. La simulación no cambia. Al final de la cadena, `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1` → Presentation 3801 de 3801; Simulation 11700 bien, 1 omitido.

## Desviaciones y decisiones
- `[PREGUNTA: aplicada la recomendada]` Color: el rojo de lo no construible, el de las marcas de borrar caminos.
- `[PREGUNTA: aplicada la recomendada]` El muro marcado se ve en rojo también con la herramienta cerrada (las marcas de camino se esconden sin herramienta).
- `[PREGUNTA: aplicada la recomendada]` Una vez confirmado, el muro vuelve a su color hasta que cae (en pausa se ve normal); no hay marca de «en cola».
- El test de `BuiltWallSightTests` se adaptó: cada tramo dibujado dice ahora si está marcado.

## Revisión de código
Autorrevisión de la sesión, 2026-12-30. **No sustituye a la revisión independiente.** Sin hallazgos abiertos propios. Visto: comparar las marcas cada fotograma no reserva memoria mientras no cambien; sin captura todavía.

## Dependencias
Historia 157-3.

## Definición de hecho (copiada de CLAUDE.md)
- Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.

## Notas de cierre
**Cerrada**: 2027-01-01 (cierre en lote) · **Evidencias**: 2027-01-01-bateria-b.md (commit 83dfdbe29), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2027-01-01: el usuario da por bueno el muro marcado; la senal de demolicion en cola con el juego en pausa se anade mas adelante.
