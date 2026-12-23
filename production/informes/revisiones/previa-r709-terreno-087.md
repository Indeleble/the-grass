# Previa: sesion/r709-terreno-087 (historia herramientas-de-trazado 087, evaluador de la zanja)

Fecha: 2026-12-23 · Revisor: r715-previa-087 (solo lectura, Opus) · Diff: `main...sesion/r709-terreno-087` (6 commits, 2600bda2..b3124474)

Veredicto: APROBADA
Hallazgos abiertos: 0

Repaso 2026-12-23 (commit 35bb188d): `FirstDry` devuelve `null` al llegar al borde antes de dar el paso, `Bank` descarta los ejes sin orilla con `Where` y falla con mensaje claro si no queda ninguno. Hallazgo 1 cerrado; la celda devuelta siempre está dentro del mapa. Sin más cambios de código desde la primera revisión (0709db13 es solo documentación).

## Filtro sin modelo
- `comprobar-premisas.ps1 -Rama`: sin hallazgos. `comprobar-historia.ps1 -Rama`: 1 historia, sin problemas.
- `comprobar-deuda.ps1 -Rama`: EXACTA TD-368 (disparador no cumplido: no hay `global using` nuevo) y TD-462 (ver «Para la principal»); las CARPETA de `World/Terraforming` no las toca el diff (solo `ConfirmWorkOrder.cs` y un archivo nuevo).
- Tests en el worktree r709: `TerraformingPlanEvaluatorTests|ArchitectureTests|ReadOnlyReadersTests`, 80/80 en verde. No se ha pasado el lento del río (lo dice el encargo).
- Historial: `test(...)` 2600bda2 antes de `feat(...)` de4f5c58; el refactor f6d25773 va aparte.

## Lo revisado sin defecto
- `TerraformingPlanEvaluator`: fondo único (terreno del primer punto − `Level`), «solo baja», cruce con la cota menor (`SortedDictionary`, orden ascendente y determinista), un único encargo para todo el plano, costes sacados de los tramos de la validación (taludes incluidos). No lee el agua (CA-77b, CA-71c). Sin Godot, sin azar, sin valores de balance en el código (`CellAreaM2` sale de `GridResolve.CellSizeMm`).
- `WorkOrderRejections.IdOf`: compara con las propiedades, los 10 códigos y el `null` con test.
- `ISubstrateCatalogueReader`: cumple ADR-0016 D8 (el evaluador solo recibe interfaces de lectura).
- Lista de arquitectura: los 7 tipos que pide la ficha, ni uno más.

## Hallazgos

### 1. [menor, ABIERTO] El test de cruce puede salirse del mapa al buscar la orilla
`tests/Simulation.Tests/World/Terraforming/TrenchFromTheRiverTests.cs:203-212` (`FirstDry`) y `:111-112` (`Step`).
`Bank()` recorre los cuatro ejes desde la celda más honda y elige el de la orilla más cercana, pero `FirstDry` avanza sin límite mientras haya agua visible. Por el eje del propio cauce, el recorrido sigue el río hasta el borde del mapa, y `Step` suma índices sin comprobar la fila ni la columna.
Escenario: un río que llegue mojado al borde norte o sur por el eje que se recorre da `cell.Value` ≥ `CellCount`, y `DepthMm` (`SessionTerraformingPorts.cs:63-64`, `Span[cell.Value]`) lanza `IndexOutOfRangeException`. Por el eje X salta a la fila siguiente y sigue en silencio, en una celda que no es vecina. Con la semilla 1 y los datos de hoy pasa, pero la ficha pide repetirlo al integrar la r710 (caudal a una quinta parte, cauce distinto), y el test se diseñó para valer con el caudal que dé `data/`.
Arreglo: que `FirstDry` pare en el borde (o en `Margin`) y devuelva «sin orilla» por ese eje, para que `MinBy` lo descarte; o que `Step` compruebe fila y columna. Test: no hace falta uno nuevo. Basta con que el lento siga en verde. Es un arreglo del propio test, sin TDD de producción.

### 2. [menor, descartado aquí] `NotSupportedException` en acciones y formas que no son zanja
`src/Simulation/World/Terraforming/TerraformingPlanEvaluator.cs:171-174`. Va contra el invariante I1 («nunca una excepción»), pero hoy no se llega: la vista aún no construye el evaluador (088b) y ninguna herramienta ofrece rellenar ni área hasta la 089a o la 088d, que sustituyen esa rama. La autorrevisión (punto 3) ya lo propone como deuda.
Motivo del descarte en la rama: no se alcanza y su arreglo lo hace la historia que abre esas acciones. **La principal lo anota en el registro de deuda** (archivo exacto: el de arriba; disparador: la herramienta ofrece rellenar o área, o la 088b monta el evaluador en el hilo de trabajo antes de la 089a).

### 3. [menor, descartado] Varios trazos con ancho ≤ 0 dan varias partes
`TerraformingPlanEvaluator.cs:198-201`. El CA-18 dice «una sola parte», pero sus casos son de un solo trazo. Con N trazos y ancho 0 salen N partes `plan_changes_nothing`, de acuerdo con «una parte por trazo» (resumen de la clase), que es lo que pinta la vista. Motivo: es coherente con el diseño y no hay criterio que lo contradiga.

## Para la principal (no son hallazgos de la rama)
- **Orilla casi plana en el test de cruce:** la ficha (Evidencias, autorrevisión 5) avisa de que la orilla de la semilla 1 está 2 mm sobre el río, con una película de 30-50 mm. El test cumple el CA al pie de la letra, pero no mide el labio que temía la previa r684. Lo decide el usuario: un caso con escalón o repasarlo con la r710.
- **TD-462** (comando sin huella de confirmación, EXACTA en `ConfirmWorkOrder.cs`): su destino sigue siendo la terraformación 021 (`Lista`). Con la 087 ya existe el evaluador de la vista previa. El disparador se cumple de verdad cuando la 088b confirme desde la vista. Conviene comprobar que la 021 sigue siendo el destino o pasarlo a la 088b.
- Glosario: falta la fila `plan_changes_nothing` (lo dice la ficha).
- La 088b debe añadir `ISubstrateCatalogueReader` y `SubstrateCatalogue` a la lista de arquitectura (autorrevisión 4).

## Para quitar CON DEFECTOS
Arreglar el hallazgo 1 en la rama (commit `test(...)`), pasar otra vez el lento `TrenchFromTheRiverTests` y pedir al revisor que repase solo ese cambio.
