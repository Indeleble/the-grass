# Revisión previa: sesion/r492-diagnostico-triangulo

> **Revisor**: r496-repaso-docs (solo lectura, Opus) · **Fecha**: 2026-12-20
> **Diff**: `main...sesion/r492-diagnostico-triangulo` (1 archivo: `production/informes/diagnosticos/diagnostico-triangulo-sin-relleno-2026-12-20.md`, 35 líneas, commit `cd161448`)

## Filtro sin modelo
- `tools/validar-docs.ps1`: 0 errores, 0 avisos (en el worktree del revisor, sobre `main`). La rama solo añade este informe, con rutas de código y sin enlaces relativos.
- No hay código: ni premisas ni batería.

## Afirmaciones comprobadas (Read/Grep sobre `main`)
- **`StripRing` no comprueba que el anillo sea simple**: cierto. `RoadPlanPieces.cs:382-402` va de un lado a otro con `Beside` (`:406-416`, la bisectriz a media anchura) y sin ninguna prueba de cruce. Los extremos libres o sin unión acaban en escuadra (`:385`, `:392-393`).
- **La tira solo se parte en quiebros y nodos**: cierto. `BendsOf` (`:278-287`) solo toma vértices del trazo que giran (`Turns`, `:293-311`).
- **`EarCutter.Cut` devuelve lo cortado sin error**: cierto. `PlanPieceMesh.cs:362-387`: el bucle para cuando no hay oreja (`TryShortestEar`), el comentario `:369` lo dice y no lanza nada. Por eso el `catch` de `PlanMarkModel.cs:268` no se activa, `PiecesFailure` (`:122`) no se rellena y `RoadToolNode.cs:91,99` no avisa.
- **El borde se dibuja siempre**: cierto. `PlanMeshBuilder.AddEdge` (`PlanPieceMesh.cs:247-251`) añade las líneas en `Add` (`:188-208`) antes de las orejas y sin depender de ellas.
- **Radio mínimo 3 m > media anchura máxima 2 m**: cierto (`data/logistics/roads/types.jsonc:12,14`).
- **CA-H038-3 y CA-H040-2**: los textos citados coinciden (`historia-038…md:22`, `historia-040…md:19`). El diagnóstico ya matiza bien que CA-H038-3 solo nombra desvíos de 30/45/90/135°: es un caso no cubierto, no un incumplimiento del texto literal.
- **`AssertNoEdgesMeet`** existe (privado, en `tests/Simulation.Tests/Roads/RoadPieceChecks.cs:85`, y se usa desde `:31`): se puede reutilizar por esa vía. **`PlanMeshCache`** existe (`PlanPieceMesh.cs:79`).
- El diagnóstico marca «No verificado» lo que necesita ejecutar (eje exacto de la U, orejas cortadas, ojo B): honesto y suficiente para una historia con test antes.

## Coherencia con la historia 065 (en `main`)
La 065 recoge la causa, las dos entradas, los tres tests (CA-H065-1, 2 y 4), la razón nueva (CA-H065-3), el hash (CA-H065-5), la captura (CA-H065-6), los 4 archivos de producción más `tools.po` y la `[PREGUNTA: aplicada la recomendada]`. Es coherente. La dependencia de la 058 se sostiene: la 058 toca `RoadPlanLimits.cs` y `PlanMarkModel.cs` (`historia-058…md:25,27`).

## Hallazgos
Ninguno en la rama.

**Observación sobre la 065 (fuera del diff de la rama, para `hallazgos-abiertos.md`, menor):** CA-H065-3 pone la razón «el camino se solapa consigo mismo» en `RoadPlanLimits.cs`, pero la ficha no dice cómo lo detecta el evaluador. Las piezas (`RoadPlanPieces`) y los límites (`RoadPlanLimits`) se calculan por separado. Quien la coja tiene que decidir si el evaluador reutiliza la prueba de simplicidad de `StripRing` o mide la distancia del eje a sí mismo. Se recomienda una línea en la ficha antes de repartirla.

Veredicto: APROBADA
Hallazgos abiertos: 0
