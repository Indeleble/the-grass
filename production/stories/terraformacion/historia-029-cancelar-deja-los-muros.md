# Historia 029: Cancelar deja los muros terminados

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-14

## Contexto
**Origen**: decisiones D87, D89 y D92; corrige lo implementado en la [015](historia-015-cancelar.md).
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), regla 12 (muros)
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-62, CA-73
**Requisitos**: TR-terra-002
**ADR**: ADR-0003, ADR-0008 (aprobados)
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna

## Criterios de aceptación
- [x] CA-62: cancelar una terraza con sus muros terminados y sin cortes ni rellenos deja los muros y no devuelve material.
- [x] CA-73: los tramos de muro terminados se quedan tengan o no algo a sus lados; el pendiente se cancela y su reserva vuelve al acopio.

## Notas de implementación
- D92 (confirmada por el usuario): desaparece `WallsHoldingNothing`; los muros que sobren se demuelen.
- `Cancel_FinishedWallsWithNothingDoneAtTheirSides_RemovesThem` y `Cancel_AWallWithOneSectionBesideAFinishedSegment_KeepsOnlyThatOne` cambian de expectativa.
- Al quitar `WallsHoldingNothing` desaparece el único uso de `wall.HighSide` en este archivo (lo necesita la 027 para el renombre, D95).

## Fuera de alcance
- Cancelar la edición de un muro (031).

## Archivos
- src/Simulation/World/Terraforming/CancelWorkOrderHandler.cs
- tests/Simulation.Tests/World/Terraforming/CancelWorkOrderTests.cs

## Evidencias
**Exigido**: test xUnit escrito antes y en verde.
**Fallo inicial**: `CancelWorkOrderTests`, 3 en rojo (los muros terminados salían `Cancelled`); en la revisión, `A_segment_takes_only_the_transitions_of_its_table(Wall)` en rojo (`Finished → Cancelled` seguía permitido).
**Verde final**: 2026-12-14, `World.Terraforming` y `BuildRoadTests` (435) en verde; antes del último arreglo, además `Architecture` (922 en total). `dotnet format --verify-no-changes` limpio en los archivos del manejador. Sin soak.

## Dependencias
- Depende de: ninguna sin hacer. No va a la vez que la 016 ni la 019-2 (cancelación).
- Desbloquea: 027, 031

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [x] /revisar-codigo aprobado.

## Revisión de código
Fecha: 2026-12-14 · Veredicto: APPROVED · Archivos: CancelWorkOrderHandler.cs, SegmentState.cs y sus tests
1. La tabla de transiciones permitía cancelar un muro terminado, contra la regla 12 — arreglado.

Desviación: `SurplusDoubles.CancelHandler` conserva el parámetro `terrain`, ya sin uso, para no tocar `Roads/BuildRoadTests.cs` (reclamado por otra sesión).

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
