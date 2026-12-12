# Historia 018: La tira absorbida casa con la unión del otro extremo (TD-245)

> **Épica**: geometria-compartida (`production/epics/geometria-compartida.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r37-geometria
> **Sesión**: normal
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-12

## Contexto
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), uniones (regla 1) y caminos superpuestos
**Pruebas**: criterios de validación 2 y 3 de ADR-0016 (partición sin huecos ni solapes)
**Requisitos**: TR-trazado-003, TR-cam-008
**ADR**: ADR-0016 (aprobado), D4 (partición topológica: piezas vecinas comparten los mismos vértices de su borde común)
**Resumen del ADR**: todas las piezas de un plano comparten una lista de vértices `Mm2`; dos piezas vecinas comparten su borde por construcción, no por coincidencia numérica.
**Versión del ADR**: ADR-0016 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Resuelve**: TD-245 (Alta; disparador «antes del evaluador o de la malla de caminos»). Relacionada con TD-215.
**Comprobado en el código (2026-12-12)**: `CompoundJunction.ShareBorder` (`CompoundJunction.cs:82-112`) lleva el borde compartido hasta `end = Math.Min(axis.Length, ahead + next.Length)`, es decir, hasta el otro extremo de la rama (la tira llega hasta el otro nodo: TD-215), y allí la tira queda estrechada; la unión del otro extremo dibuja la misma rama con el ancho entero.

## Criterios de aceptación
- [ ] CA-GEO018-1: GIVEN un tramo entre dos uniones con una rama absorbida en una de ellas THEN el contorno de la tira en el tramo es el mismo calculado desde las dos uniones (mismos puntos `Mm2` en el borde común), o la tira recupera su ancho entero antes del corte de la unión lejana.
- [ ] CA-GEO018-2: GIVEN ese plano THEN la huella en celdas (E1) y las piezas no tienen huecos ni celdas reclamadas por dos piezas contradictorias en todo el tramo.
- [ ] CA-GEO018-3: los tests actuales de `CompoundJunctionTests` (borde compartido, tolerancias, ramas más largas o más cortas) siguen en verde.
- [ ] CA-GEO018-4: batería aleatoria con semilla fija (≥ 500 casos de dos uniones unidas por un tramo con absorción) sin contradicción.
- [ ] Determinismo: independiente del orden de los nodos y de las ramas.

## Notas de implementación
- `[PREGUNTA: aplicada la recomendada: el borde compartido acaba en min(fin del solape, corte de la unión lejana); desde ahí la tira vuelve a su ancho con el escalón dentro de la unión que absorbe. Si el solape llega al corte lejano, las dos uniones usan el mismo borde. No se resuelve TD-215 entera (cortar la tira por los dos nodos es de la red de caminos), solo lo que hace falta para que casen]`.

## Fuera de alcance
- Cotas (019). TD-303, TD-304, TD-306, TD-307 (caminos y malla).

## Archivos
- src/Simulation/Geometry/CompoundJunction.cs
- src/Simulation/Geometry/JunctionBuilder.cs
- tests/Simulation.Tests/Geometry/CompoundJunctionTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~CompoundJunctionTests"` → 9 fallan, 43 pasan.
`Merge_AbsorbedRoadToAnotherJunction_HasTheSameContourInBoth` (4 casos), `Merge_RoadsAbsorbedAtBothEnds_HaveTheSameContourInBoth`, `Merge_AbsorbedRoadToAnotherJunction_GivesTheSameCellsInBoth` (3) y `Merge_AnyTwoJunctionsSharingAnAbsorbedRoad_NeverDisagree`:
`Assert.Equal() Failure: Collections differ` · `Expected: [{504000, 498000}, {504000, 501500}]` · `Actual: [{516000, 498000}, {516000, 502000}]` (cada unión dibuja otra tira en el tramo).
Los 2 casos de `..._DoesNotDependOnTheOrderOfTheInput` pasan desde el principio: es una propiedad que hay que conservar.
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: geometria-compartida 011 y 012 (hechas).
- Desbloquea: 019; caminos 005.
- En paralelo con: 020, 021, 022, 023 (no con 019: mismo `JunctionBuilder.cs`).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Sin línea base hasta montaje 017: anotar como desviación.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
