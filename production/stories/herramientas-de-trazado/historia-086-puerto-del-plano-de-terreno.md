# Historia 086: Puerto del plano de terreno: el plano y su lector en la captura

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: Lista
> **Capa**: Núcleo (puerto entre herramientas y terraformación)
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-23 (r680, fichas de la herramienta de terreno)

## Contexto
**Origen**: plan del MVP (`production/informes/plan-mvp-2026-12-22.md`, §1 y H3): la herramienta de terreno no tiene ninguna historia. Práctica 6 de épica (puerto primero): la herramienta necesita el evaluador del dueño (terraformación); esta historia deja el tipo del plano y la interfaz de lectura con su doble, sin evaluar nada.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 17-19 y 23 (muro libre); `mundo/terraformacion` (aprobada), reglas 1, 9a y 14.
**Pruebas**: `docs/10-sistemas/interfaz/herramientas-de-trazado/pruebas.md`: ninguno propio (los criterios del plano son de la 087 y la 088d); CA-76 solo en su parte de lectura (el encargo publicado se ve en la captura).
**Requisitos**: TR-trazado-010, TR-terra-011 (resto).
**ADR**: ADR-0016 (aprobado), D7, D8 y D9; ADR-0010 (aprobado), forma B de la publicación.
**Resumen del ADR**: el plano de terreno se evalúa en el hilo de la consulta, sobre una captura, con el evaluador del dueño; lo que el evaluador lee está publicado y le llega solo por interfaces de lectura.
**Ensamblado**: Simulation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `bb8ae57a`)
- `WorkOrderValidation.Evaluate(area, walls)` (`src/Simulation/World/Terraforming/WorkOrderValidation.cs:84`) es la validación con autoridad del encargo; `ConfirmWorkOrderHandler` la usa sobre el estado.
- La captura ya monta una `WorkOrderValidation` sobre lo publicado, pero solo para los caminos: `CaptureEarthworksReader` (`src/Simulation/Preview/CaptureEarthworksReader.cs:16-41`), expuesta como `IWorldReaders.Earthworks` (`IWorldReaders.cs:54`) por `CaptureReaders` (`CaptureReaders.cs:26-41`).
- `SessionRoads.cs:79` ya da a la vista `ReadersOf = capture => new CaptureReaders(capture, substrates, parameters)`: la herramienta de terreno puede usar los mismos lectores.
- No existe ningún tipo de plano de terreno.

## Criterios de aceptación
- [ ] CA-H086-1 (el plano): `TerraformingPlan` es un valor inmutable con la acción (`Excavate`, `Fill`, `Level`, `FreeWall`), el contorno en `Mm2` (polígono para un área, polilínea para un muro), la cota objetivo y, para el muro libre, el índice de material y la altura; cotas y alturas en `int` de unidades de `Elevation`, como `CrownHeightField` (la prueba de arquitectura no deja nombrar `World.Terrain` desde `Presentation`). Dos planos con los mismos valores son iguales (incluido el contorno, por elementos). Test antes que la implementación (aserción que falla: `Assert.Equal(plan, copy)` con contornos iguales en arrays distintos).
- [ ] CA-H086-2 (el lector): `IWorldReaders` ofrece `ITerraformingReader Terraforming`, con `WorkOrderEvaluation Evaluate(ReadOnlySpan<TargetCell> area, ImmutableArray<WallLine> walls = default)`; unos lectores sin los parámetros de terraformación lo rechazan con `NotSupportedException` y un mensaje, como `Earthworks`.
- [ ] CA-H086-3 (misma función, ADR-0016 D8): en una partida de prueba con un encargo confirmado y publicado, para el mismo área y muros, `CaptureReaders(capture, substrates, parameters).Terraforming.Evaluate` da el mismo motivo, huella, tramos (trabajo) y muros que `WorkOrderValidation.Evaluate` sobre el estado. Un área que pisa ese encargo da `OverlapsWorkOrder` en los dos (CA-76, parte de lectura).
- [ ] CA-H086-4 (doble): `FakeTerraformingReader` en `tests/Simulation.Tests/Preview/` devuelve una evaluación fijada y registra las llamadas; lo usan la 087 y la 088b.
- [ ] La prueba de arquitectura sigue en verde: `ITerraformingReader` solo lee y ningún evaluador recibe otra cosa que interfaces de lectura.

## Archivos
Producción: 4 (≤ 5).
- src/Simulation/World/Terraforming/TerraformingPlan.cs (nuevo: `TerraformingAction` y `TerraformingPlan`)
- src/Simulation/Preview/IWorldReaders.cs (`ITerraformingReader` y la propiedad por defecto)
- src/Simulation/Preview/CaptureEarthworksReader.cs (implementa también `ITerraformingReader` sobre la misma `WorkOrderValidation`; si el desarrollador prefiere una clase aparte, `CaptureTerraformingReader.cs`, sigue siendo un archivo)
- src/Simulation/Preview/CaptureReaders.cs (expone `Terraforming`)
Tests: `tests/Simulation.Tests/Preview/CaptureTerraformingReaderTests.cs` (nuevo), `tests/Simulation.Tests/Preview/FakeTerraformingReader.cs` (doble), `tests/Simulation.Tests/World/Terraforming/TerraformingPlanTests.cs` (nuevo).

## Fuera de alcance
- Resolver el contorno a celdas y llenar la `PlanEvaluation`: 087 (área) y 088d (muro libre).
- La huella de confirmación del comando (TD-462): sigue con terraformación 021 (ver «Deuda»).

## Deuda
- `tools/comprobar-deuda.ps1` sobre estos archivos: ninguna EXACTA. CARPETA en `Preview/`: TD-205, TD-206, TD-229 (de `PlanEvaluation.cs`, que no se toca; sus disparadores no se cumplen aquí).

## Qué cambia en el hash, la huella y el soak
Nada: tipos nuevos y un lector de la captura; ningún proceso ni comando cambia. Hash del día 1 12:00 sin cambio; sin soak.

## Dependencias
- Depende de: nada abierto (`CaptureEarthworksReader` y `WorkOrderValidation` están en `main`).
- Desbloquea: 087, 088b, 088d.
- En paralelo con: 088a (otro módulo).

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A: sin cambio de estado ni de hash)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
