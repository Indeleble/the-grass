# Revisión previa: r864-fichas-cierre (fichas, sin código)

> **Fecha**: 2026-12-26 · **Sesión**: r865 (solo lectura, sin `dotnet` ni subagentes) · **Cuarta pasada**: `2e7b2534..0cc7289e`

Veredicto: CON DEFECTOS

Hallazgos abiertos: 1

Deuda solucionable pendiente: 0

## Pasadas anteriores
H1 a H11, N1 a N7, R1 y R2, cerrados. R1: CA-146-1 y 146-5 excluyen las pasarelas y los 2 archivos bastan (`SessionRoads.cs:46` es el único constructor en `src/`). R2: CA-138-2 toma el id menor de los dos extremos y CA-138b-5 fija el marcado. Las `[PREGUNTA]` no se cuentan.

## Hallazgo nuevo
**S1 · medio · 138, un extremo del recto cuenta dos ramas mientras dura la obra.** Lo anotado por la sesión es cierto. `RoadTerraformingRequest.BranchesAt` (`:113-120`) solo oculta el tramo `BeingReplaced` si hay en el nodo una obra **del mismo camino**. Con P-N (camino A) y N-Q (camino B), el recto es de A: en Q salen N-Q y P-Q. Basta con dos caminos dibujados uno a continuación del otro. Con otro camino Q-R, Q cuenta 3 ramas donde hay 2, y los planes que tocan Q lo tratan como unión (`RoadPlanJunctions.cs:491-493`). `MoveNode` no lo produce, porque cada obra conserva su camino. Comprobado leyendo el código, sin ejecutarlo.

**Cambia lo que se implementa en la 138**: `RoadTerraformingRequest.cs` no está en sus 5 archivos, y `IRoadNetworkReader` no dice hoy qué obra reemplaza a cada tramo.

Criterio a añadir, tal cual:

> - [ ] CA-H138-8: con P-N de un camino, N-Q de otro y el recto P-Q pendiente, `RoadTerraformingRequest.BranchesAt` cuenta en P y en Q el recto y no el tramo viejo al que reemplaza, aunque sean de caminos distintos. Test: con un tercer camino Q-R, Q da dos ramas (P-Q y Q-R), en la red viva y en su captura.

**Recuento.** Vía directa: `ReplacementOf` en `IRoadNetworkReader` (`RoadNetwork` ya lo tiene), en `CaptureRoadReader` (con el dato de la 144) y en `BranchesAt`. Son 3 archivos más y la 138 pasaría a 8: hacer con ellos una historia previa (depende de la 144; la 138 depende de ella) y llevar allí el criterio, con el recto y sus reemplazos montados en el test.

**¿Bloquea?** Sí, aunque sea una ficha: es un hallazgo medio, se arregla en la rama y cuesta un criterio y, a lo sumo, una ficha corta.

## Se resuelve en la `/story-readiness` de cada ficha (no cambia lo que se implementa)
- 138: en CA-138-3, nombrar el cruce con otro camino como `not_buildable` (ya lo implica «como `MoveNodeHandler`»).
- 143: límite a anotar. Las partes de una curva cortada son cuerdas, que CA-143-4 cuenta como rectas: pueden unirse al recto vecino y la curva ya no se borra sola.
- 145: en CA-145-2, escribir que «unión que desaparece» es un nodo de 3 ramas o más que queda con menos de 3.

## Para la principal (fuera de la rama)
- El defecto de la 146 está en `main`: anotarlo en `hallazgos-abiertos.md` con la 146 como destino (hoy `Borrador`, falta `qa-tester`).
- `hallazgos-abiertos.md`: r417 H4 y r357 m10 con las fichas nuevas, al integrar.
- herramientas 112 dice estar bloqueada por `r691-079b`, ya sin reclamo ni worktree: revisarla.
