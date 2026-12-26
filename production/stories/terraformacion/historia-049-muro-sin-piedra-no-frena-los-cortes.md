# Historia 049: Un muro sin piedra no frena los cortes que la producen

> **Épica**: terraformacion · **Estado**: En curso · **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: S
> **Origen**: tanda A1 de `triaje-deuda-y-errores-2026-12-24.md`. **Paga**: TD-457
> **Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (aprobada), regla 3 (con la excepción D36) · **ADR**: ADR-0016 (aprobado), D8
> **Rama**: sesion/r867-terra-045b · **Última actualización**: 2026-12-26
> **Cambia la simulación**: no (hoy `SegmentOrder` no tiene llamador de producción).

## Comprobado en el código
`World/Terraforming/SegmentOrder.cs` (`SegmentOrder.Of`) pone todos los muros antes que todos los cortes. Con un muro sin piedra y un corte de roca que la produce, la obra que siga ese orden se bloquea sola. Solo lo llaman tests (`SegmentPlanTests`, `EmptyingTests`).

## Criterios de aceptación
- [ ] CA-H049-1: con un muro que espera piedra y un corte de roca en el mismo encargo, el corte de roca va antes que ese muro. Hoy falla: va después. Primero el parámetro nuevo, para que falle por aserción: lleva los muros que esperan piedra y qué cortes dan roca (`PlannedSegment` no lo dice, `SegmentPlan.cs:21`).
- [ ] CA-H049-2: ese muro sigue antes que los rellenos.
- [ ] CA-H049-3: los muros con piedra siguen antes que los cortes; los vaciados siguen primero.
- [ ] CA-H049-4: con un corte de roca y un corte de tierra junto a la línea de un muro que espera piedra, el orden es corte de roca, muro, corte de tierra (regla 3, punto 2: solo se exceptúa el corte de roca).

## Archivos (1)
`World/Terraforming/SegmentOrder.cs`.

## Dependencias
Ninguna. Antes de la historia de obras con colonos, que será su primer llamador.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Evidencias
**Fallo inicial** (`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~SegmentPlanTests"`, con el parámetro nuevo y sin comportamiento: 3 con error, 15 superadas; `Assert.Equal() Failure: Collections differ`):
```
A_cut_of_rock_goes_before_the_wall_that_waits_for_its_stone
  Expected: Segment 0, Wall 3, Segment 1 · Actual: Wall 3, Segment 0, Segment 1
Only_the_walls_that_wait_for_stone_let_the_cut_of_rock_go_first
  Expected: Emptying 0, Wall 5, Wall 7, Segment 0, Wall 3, … · Actual: Emptying 0, Wall 3, Wall 5, Wall 7, Segment 0, …
A_cut_of_earth_still_waits_for_the_wall_that_waits_for_stone
  Expected: Segment 1, Wall 3, Segment 0 · Actual: Wall 3, Segment 0, Segment 1
```
