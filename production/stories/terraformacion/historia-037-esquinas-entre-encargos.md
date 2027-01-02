# Historia 037: Esquinas entre muros de encargos distintos

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Lista (tras 027)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-14

## Contexto
**Origen**: decisiones D98 y D106 (I7 y P5 de la revisión del 2026-12-14).
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), regla 9b (esquinas entre encargos)
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-125
**Requisitos**: TR-terra-002
**ADR**: ADR-0003, ADR-0006, ADR-0008 (aprobados)
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna

## Situación del código (comprobada el 2026-12-14)
- Tras la 027, `cell_already_walled` rechaza cualquier celda compartida con un muro terminado.
- `Walls.SectionsAt(cell, crown)` y `WallDemolition.TryFindStanding` encuentran la sección que derriba un tramo por su celda y su coronación: con dos muros en la esquina a la misma coronación, el tramo podría derribar la sección del otro muro.

## Criterios de aceptación
- [ ] CA-125: un muro que forma ángulo con otro, de otro encargo, en L (acaba donde acaba el otro) o en T (uno acaba en medio del otro), es construible y la celda tiene dos secciones; en cruce o en paralelo, `cell_already_walled`.
- [ ] CA-125 (demoler): demoler uno de los dos muros de la L o de la T deja intacta la sección del otro en la celda compartida, también con las dos coronaciones iguales.
- [ ] En la celda de la esquina, el apoyo y el talud usan la coronación más alta (ya lo hace `StandingWalls.TryGetCrown`): solo test.

## Notas de implementación
- «Forman ángulo»: la celda es extremo de al menos una de las dos líneas (primera o última de `Cells`) y sus orientaciones (`Facing`) en esa celda no son paralelas.
- El tramo de demolición identifica su sección por el muro, no solo por la celda y la coronación.

## Fuera de alcance
- Esquinas dentro de un mismo encargo (sigue sin haber dos muros en una celda de un encargo).

## Archivos
- src/Simulation/World/Terraforming/WorkOrderValidation.cs
- src/Simulation/World/Terraforming/Walls.cs
- src/Simulation/World/Terraforming/WallDemolition.cs
- tests/Simulation.Tests/World/Terraforming/WallTests.cs
- tests/Simulation.Tests/World/Terraforming/WallDemolitionTests.cs

## Evidencias
**Exigido**: test xUnit escrito antes y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/terraformacion/historia-027-muro-libre.md
- No va a la vez que la 036, 030-2a, 030-2b, 032-1, 033, 034-1 ni 035 (`Walls.cs`, `WorkOrderValidation.cs`, `WallDemolition.cs`). Mejor antes de la 030-2a, que cambia cómo un tramo encuentra su sección.
- Desbloquea: ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
