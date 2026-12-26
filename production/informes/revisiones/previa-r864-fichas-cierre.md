# Revisión previa: r864-fichas-cierre (fichas, sin código)

> **Fecha**: 2026-12-26 · **Sesión**: r865 (solo lectura, sin `dotnet` ni subagentes) · **Tercera pasada**: `e727c762..2e7b2534`

Veredicto: CON DEFECTOS

Hallazgos abiertos: 2

Deuda solucionable pendiente: 0

## Pasadas anteriores
H1 a H11 (primera y segunda) y N1 a N7 (segunda), cerrados: N1 con un comando con la lista (137) y el rayado como unión (133); N2 con la 144 y CA-133-5/6; N3 con CA-143-4; N4 con CA-138-1/2 y CA-143-3; N5 con la 145; N6 con CA-141-4 y CA-142-2/5; N7 con CA-131-3. `comprobar-epicas.ps1`: sin desfases. Las `[PREGUNTA]` no se cuentan.

## El defecto que dice ver la 146: es real
`RoadFootprints.cs:55-56` solo da huella si el tramo tiene encargo. `Insert` lo deja sin él (`RoadNetwork.cs:346`) y `BuildRoadHandler.cs:241-248` solo vuelve a pedirlo para las partes de `CutsNotStarted`; `SplitSectionHandler` no lo pide nunca. La partida usa ese lector (`SessionWorldSystems.cs:25`), así que un camino construido y cortado desaparece de `At`, y con él de `ClosingSurroundings.IsRoad` y de `IsRoadOrWetPile`. Comprobado leyendo el código, sin ejecutarlo. Está hoy en `main`.

## Hallazgos nuevos
**R1 · medio · CA-146-1, las pasarelas entrarían como camino.** Una pasarela nunca pide encargo: su superficie es vacía (`RoadPlanEvaluator.cs:229-232`). El criterio «ha empezado y no tiene encargo» la daría en `At` con toda su franja, y el cauce o la zanja bajo el tablero contarían como camino para el cierre, los acopios y los taludes. El resto del código la excluye del suelo (`RoadSurfaceCells.cs:65`).
Arreglo: excluir las pasarelas sin encargo en CA-146-1 o 3, con su test. `RoadFootprints` no sabe hoy cuál lo es (necesita `IRoadDecks` o las reglas): recontar archivos (`SessionRoads.cs`, 2).

**R2 · medio · CA-138-2 y 138b, una obra que reemplaza a varios tramos.**
(a) La simulación reconoce una obra de reemplazo porque comparte camino y un extremo con un tramo viejo (`RoadPlanEvaluator.cs:287-290`), y solo así impide cortarla (`:273-274`). En P-N1-N2-Q con tres caminos, si el de id menor es el del medio (se dibujó primero y luego se alargó), el recto P-Q no comparte camino con los viejos de P ni de Q. Una T lo parte antes de terminar la obra, los tres viejos apuntan a un tramo `Split`, y borrar uno lanza excepción en `RoadEliminations.End` (`Split` → `Cancelled`).
Arreglo: en CA-138-2, el camino del recto es el de id menor **entre los dos tramos extremos de la serie** (no toca más archivos), con test de una T sobre el recto pendiente: `unfinished_road`.
(b) CA-133-5 define la pareja «un tramo en reemplazo y su obra nueva». Con un recto que reemplaza a dos, marcar P-N puede rayar P-N y P-Q (N-Q vuelve a `Built`, como hace la simulación) o los tres. La ficha no lo dice.
Arreglo: un criterio en la 138b que lo fije, con su test.

## Se resuelve en la `/story-readiness` de cada ficha (no cambia lo que se implementa)
- 138: en CA-138-3, nombrar el cruce con otro camino como `not_buildable` (ya lo implica «como `MoveNodeHandler`»).
- 143: límite a anotar. Las partes de una curva cortada son cuerdas, que CA-143-4 cuenta como rectas: pueden unirse al recto vecino y la curva ya no se borra sola.
- 145: en CA-145-2, escribir que «unión que desaparece» es un nodo de 3 ramas o más que queda con menos de 3.

## Para la principal (fuera de la rama)
- El defecto de la 146 está en `main`: anotarlo en `hallazgos-abiertos.md` con la 146 como destino (hoy `Borrador`, falta `qa-tester`).
- `hallazgos-abiertos.md`: r417 H4 y r357 m10 con las fichas nuevas, al integrar.
- herramientas 112 dice estar bloqueada por `r691-079b`, ya sin reclamo ni worktree: revisarla.
