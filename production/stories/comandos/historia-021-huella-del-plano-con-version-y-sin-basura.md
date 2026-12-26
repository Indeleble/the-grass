# Historia 021: La huella del plano tiene versión y no genera basura

> **Épica**: comandos (`production/epics/comandos.md`) · **Estado**: Bloqueada (por herramientas 112, que cambia `AddCost` y `WriteCosts` en el mismo `PlanEvaluation.cs`) · **Capa**: Base · **Tipo**: Lógica · **Estimación**: S
> **Origen**: tanda T16 de `triaje-cierre-2026-12-26.md` y B8 de `triaje-deuda-y-errores-2026-12-24.md`. **Paga**: TD-205, TD-206, TD-229
> **Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobada), confirmación · **ADR**: ADR-0003 D7, ADR-0016 D7 y D8, ADR-0002 D11 (aprobados)
> **Versión del manifiesto**: 2026-12-12b
> **Cambia la simulación**: sí; cambia el valor de la huella que viaja en los comandos de confirmar caminos.

## Defectos comprobados en el código (`42b37fe0`, sin ejecutar)
- `Preview/PlanEvaluation.cs`, `Fingerprint()`: la forma canónica no lleva versión (TD-206), crea un `CanonicalWriter` en cada llamada y ordena los motivos de cada parte con LINQ (`Select` y `Order`, TD-229).
- `AddCost` busca por texto en un `SortedDictionary` (TD-205); el coste en planos grandes no está medido.

## Criterios de aceptación
- [ ] CA-H021-1 (TD-206): los primeros bytes de la forma canónica son la versión de la forma (constante técnica, 1, con comentario). El vector fijado de `ConfirmationFingerprintTests.cs:85` se actualiza en el commit del test y falla contra el código de hoy.
- [ ] CA-H021-2: dos evaluaciones con las mismas partes y motivos en distinto orden siguen dando la misma huella; con un motivo o un coste distinto, otra.
- [ ] CA-H021-3 (TD-229): tras una primera llamada, `Fingerprint()` sobre la misma evaluación asigna 0 bytes (`GC.GetAllocatedBytesForCurrentThread`) con 1 y con 100 partes de tres motivos. Hoy falla (1 parte, 760 B). Los motivos se ordenan una vez, al añadir la parte; `PlanPart.Reasons` conserva el orden en que llegaron.
- [ ] CA-H021-4 (TD-205): se mide y se anota en la ficha el coste de `AddCost` y de `Fingerprint()` con 1000 partes. No se cambia la búsqueda por texto si el total queda por debajo del 1 % del presupuesto de la consulta (100 ms, ADR-0016 D7); si lo supera, se para y se informa.

`[PREGUNTA: aplicada la recomendada: escribir la versión en los bytes ahora, aunque cambie la huella, porque todavía no se guarda ninguna partida desde el juego (guardado 015 sin hacer)]`

## Archivos (1)
- `src/Simulation/Preview/PlanEvaluation.cs`
- Tests (no cuentan): `tests/Simulation.Tests/Commands/ConfirmationFingerprintTests.cs`.

## Fuera de alcance
`WorkOrderFingerprint` (huella de los encargos de terreno): tiene su propia forma y ninguna deuda anotada.

## Dependencias
Herramientas 112 integrada (antes, `r847`, que reclama los evaluadores de caminos).

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
