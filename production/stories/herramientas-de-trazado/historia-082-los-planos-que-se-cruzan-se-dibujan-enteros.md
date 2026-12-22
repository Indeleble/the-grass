# Historia 082: Los planos que se cierran o se cruzan se dibujan enteros

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista (bug; preparada por r617 el 2026-12-22, archivos contados contra `main` `da82bcff`)
> **Capa**: Núcleo (el arreglo está en la simulación; el síntoma, en el dibujo)
> **Tipo**: Lógica
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-22

## Contexto
**Origen**: prueba de juego del usuario (2026-12-22, `cami_01.png`): un plano que se cierra sobre sí mismo se dibuja a trozos (solo triángulos sueltos y el contorno). El juego avisa: «The plan could not be cut into pieces: a piece of 133-296 vertices is not a simple polygon and was only partly cut into triangles» (`PlanPieceMesh.cs:224`, que avisa desde `RoadToolNode.cs:136`), repetido en cada corte.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 11 («Unión de extremos», `especificacion.md:255`; «se cruza consigo mismo», `:524`); `logistica/caminos` (aprobada), regla 1 (solape).
**Requisitos**: TR-cam-008 · **ADR**: ADR-0016 (aprobado), D4 y D8 (la partición y el evaluador comparten la misma prueba); ADR-0017 D9.
**Ensamblado**: Simulation · **APIs de Godot**: ninguna

### Causa probable (leída en el código por r617)
El trozo que no es simple es la **franja de un tramo que vuelve exactamente sobre su propio eje** sin nodo ahí. Tres reglas, pensadas para no dar falsos positivos, la dejan pasar a la vez:
1. **No se hace nodo.** `SectionResolver.SelfCrossings` (`src/Simulation/Roads/SectionResolver.cs:173-191`) descarta el cruce que cae en un vértice del eje (`IsWithinBoth`, `:190`; `[PREGUNTA: aplicada la recomendada]` de `:171-172`), y el extremo final es un vértice. `RoadPlanEndJoins.OnThePlan` (`RoadPlanEndJoins.cs:32-40`) solo une un extremo a **otro** tramo del plano (`other != index`), nunca al suyo. Hoy un trazo en modo recto sin clics anclados es **un solo tramo** con todos sus redondeos (`RoadPlanAssembler.RoundedSides`, `src/Presentation/Tools/RoadPlanAssembler.cs:85-102`), así que un lazo que acaba sobre su propio trazo no se une a nada.
2. **No se corta.** `AxisSelfOverlap.Find` (`src/Simulation/Roads/AxisSelfOverlap.cs:21-57`) exige que el par vértice-cuerda sea el más cercano de su entorno. Con el vértice **sobre** la cuerda (distancia 0), `nearer = 0 − RoundingMm = −1` (`:51`) y la cuerda propia del vértice (`IsNearer(axis, vertex − 1, foot, nearer)`, `:55`) pasa por el pie a distancia 0 < 1: se descarta el único par que tocaba. Los vértices vecinos tampoco cuentan, porque su cuerda hacia el punto de contacto siempre está más cerca. Resultado: `Find` devuelve null, `PiecePartition.CutWhereItPassesBesideItself` (`RoadPlanPieces.cs:297-314`) no corta y el evaluador no da `self_overlap` (`RoadPlanEvaluator.cs:312-315`).
3. **Se dibuja una franja que se cruza.** Sin vueltas del trazo (los redondeos son arcos tangentes, `BendsOf` no corta), `StripRing` (`RoadPlanPieces.cs:437-458`) hace un solo anillo de cientos de vértices cuya escuadra final atraviesa la franja del principio. `EarCutter` se queda sin orejas (`PlanPieceMesh.cs:387-410`) y avisa.

El número de vértices cambia en cada corte porque es la franja del tramo que se está dibujando (más los puntos de partición de sus aristas largas, `PlanMeshBuilder.AddEdge`).

**Consecuencia en la simulación (no solo en el dibujo):** ese plano sale **Construible**: no hay `self_overlap`, ni `overlap` (`PlanOverlaps` no compara un tramo consigo mismo), ni `min_ring` (no hay nodo). `BuildRoad` construiría un camino que se pisa a sí mismo. Lo mismo vale para un trazo que se cruza **justo por uno de sus vértices**.

**Caso de test mínimo** (en `RoadPlanSelfOverlapTests`, con su `Width` de 4 m y `StraightStroke.Round`): el lazo «end on its line» `[(0, 0), (20 000, 0), (20 000, 20 000), (0, 20 000), (5 000, 0)]`. Su último punto cae **sobre** la primera recta (z = 0, entre 0 y 20 000 − tangente del primer redondeo); los demás vértices quedan a más de 4 m de las cuerdas ajenas (el más cercano, (0, 0) a la última recta, ≈ 4,85 m). Hoy: un solo tramo, una sola franja, `AxisSelfOverlap.Find` null, sin `self_overlap` y con dos aristas de la franja que se cortan (`AssertNoEdgesMeet` falla).

**Otras causas que no se descartan sin el plano del usuario:** un tramo más corto que la suma de los cortes de las uniones de sus extremos (las esquinas de los cortes se cruzan) o un corte de rama sobre un arco (070) cuyas esquinas caen fuera de la franja. CA-H082-3 las busca.

## Criterios de aceptación
- [ ] CA-H082-1 (el caso mínimo): con el lazo «end on its line», `AxisSelfOverlap.Find` da el par (último vértice, primera cuerda); la partición corta la franja en dos y **todas sus aristas son simples** (`AssertNoEdgesMeet` de `StripPassingBesideItself_HasSimpleContours`: el caso entra en `Overlapping`); el evaluador da `self_overlap`. Test antes que la implementación (aserción que falla hoy: `Assert.Contains(self_overlap, …)`).
- [ ] CA-H082-2 (cruce por un vértice): un trazo de un solo tramo que se cruza exactamente por uno de sus vértices (sin nodo, `SectionResolver.cs:171-172`) también da `self_overlap` y piezas simples.
- [ ] CA-H082-3 (sin aviso al dibujar): 200 planos de un solo trazo con semilla fija, generados para cerrarse o cruzarse (la mitad con el último punto sobre una cuerda propia, la otra mitad con un cruce cualquiera), pasados por `RoadPlanPieces.Of` y `PlanPieceMesh.Of`: `PlanMesh.Failure` es null en todos. Si alguno falla por otra causa (las dos de arriba), el test lo anota con su semilla y la ficha lo dice; no se arregla aquí sin consultar. `[Trait("Category", "Slow")]` si pasa de 10 s.
- [ ] CA-H082-4 (sin falsos positivos): siguen en verde `StripThatStaysAwayFromItself_IsOneStripWithoutSelfOverlap` (redondeos de 30°, 45°, 90° y 135°, lazo abierto) y `EvaluatorAndPieces_AgreeOnWhereAStripOverlapsItself` con el caso nuevo añadido; dos cuerdas seguidas de un arco nunca dan el par.
- [ ] CA-H082-5 (el plano del usuario, si lo da): ver la pregunta 1 del informe; si llega, se añade como caso de CA-H082-1.

## Archivos
Producción: 1, contado contra `main` `da82bcff`.
- src/Simulation/Roads/AxisSelfOverlap.cs (un vértice **sobre** una cuerda no vecina, a no más de `RoundingMm`, es un contacto: se devuelve sin mirar si sus cuerdas están más cerca)
Tests: `tests/Simulation.Tests/Roads/RoadPlanSelfOverlapTests.cs` (casos nuevos en `Overlapping`), `tests/Presentation.Tests/Tools/PlanLoopsDrawnWholeTests.cs` (nuevo, CA-3).

## Fuera de alcance
- Que el extremo de un lazo que toca su propio trazo **se una** a él en T («Unión de extremos» con el propio trazo). La regla 11 habla de «otro camino». Con la 079 el trazo va partido en tramos y `OnThePlan` ya une el extremo al tramo tocado si es otro tramo. Ver la pregunta 2.
- Las causas alternativas de arriba, si CA-3 las encuentra: van a otra historia.

## Qué cambia en el hash, la huella y el soak
- Planos que hoy salían Construibles con un extremo sobre su propio eje pasan a No construibles (`self_overlap`). Cambia el resultado de `BuildRoad` para esos planos, no su formato. Hash del día 1 12:00 sin cambio (`b8dd4e089ab7259d`; SimCli no construye caminos): no hace falta soak de 10 días.

## Dependencias
- Depende de: 065a (integrada). No depende de la 079 ni de la 078: no comparten archivos de producción.
- En serie con: 056 y 075 si tocan `AxisSelfOverlap.cs` (hoy no lo prevén).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (El lazo de cami_01 dibujado entero; una sesión sin ventana la deja pendiente.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
