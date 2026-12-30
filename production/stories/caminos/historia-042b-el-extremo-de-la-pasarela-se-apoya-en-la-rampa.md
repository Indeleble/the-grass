# Historia 042b: El extremo de la pasarela se apoya en la tierra de la rampa

> **Épica**: pasarelas (`production/epics/pasarelas.md`) · **MVP**: sí
> **Estado**: En curso
> **Rama**: sesion/r1171-apoyo
> **Capa**: Funcionalidad · **Tipo**: Integración · **Estimación**: M · **Cambia la simulación**: sí
> **Versión del manifiesto**: 2026-12-12b · **Última actualización**: 2026-12-30
> **Origen**: plan de las rampas (`production/informes/revisiones/plan-rampas-pasarela-2026-12-30.md`, sección 2)
> **Especificación**: `logistica/caminos` (aprobada), regla 9 («El tablero no corta el terreno» y «Extremos») · **ADR**: ADR-0016 (aprobado) D4 y D5

## Contexto
El terreno solo tiene una altura cada 2 m, en el centro de cada celda. Si el extremo cae entre dos celdas, la de debajo del tablero se queda en el suelo y la primera de la rampa ya ha bajado. Con 0,5 m de altura, la tierra llegaría al extremo a 0,12 m: un escalón de 0,38 m (calculado, sin ver en el juego).

## Criterios de aceptación
- [ ] CA-H042b-1: con el extremo a 0,50 y a 1,00 m sobre llano, y su nodo en el centro, en un lado y en una esquina de celda, el terreno terminado queda en el nodo a 0,05 m o menos por debajo del tablero.
- [ ] CA-H042b-2: ese terreno no pasa por encima del tablero en ningún punto, tampoco con el tablero bajando desde ese extremo a 15°.
- [ ] CA-H042b-3: solo cambian de cota celdas a menos de una celda del nodo; el resto del terreno bajo el tablero queda idéntico.
- [ ] CA-H042b-4: ningún paso de la rampa supera `max_walkable_slope_deg`.
- [ ] CA-H042b-5: vista previa y orden dan la misma huella y el mismo coste.
- [ ] CA-H042b-6: borrada la pasarela, la tierra se queda (caso límite «rasante fija»).
- [ ] CA-H042b-7: captura en el valle de los dos extremos con su camino, en llano y en ladera, revisada por el usuario: se ve la rampa de tierra, sin escalón.

## Fallo esperado
CA-H042b-1, nodo en el lado de una celda y 0,50 m: `Assert.InRange() Failure`, terreno 0,38 m por debajo del tablero. Con el nodo en el centro ya pasa.

## Archivos (4 de producción)
`src/Simulation/Roads/`: `AccessRamp.cs` (celdas de apoyo y su cota), `RoadPlanSurface.cs` (la franja las incluye), `RoadTerraformingRequest.cs` (`PiecesOf`), `RoadPlanEvaluator.cs` (`SurfaceOf`).
Tests: `tests/Simulation.Tests/Roads/FootbridgeAccessGroundTests.cs` (nuevo).

## Decisiones propias
- [PREGUNTA: aplicada la recomendada] La tolerancia es de 0,05 m. Si con el tablero en pendiente chocan los criterios 1 y 2, manda el 2.

## Fuera de alcance
Ver la rampa en 3D antes de confirmar: el plano sigue marcándola sobre el suelo de hoy, con su coste.

## Dependencias
042.

## Evidencias
**Fallo inicial:** con los tests definitivos sobre el código de `dca553800`, `dotnet test tests/Simulation.Tests/Simulation.Tests.csproj --filter "FullyQualifiedName~FootbridgeAccess" -m:1`: 19 fallan, 77 pasan.
- `Access_BringsTheGroundUpToTheEndOfTheDeck` (lado y esquina): `Assert.InRange() Failure` · `Range: (104500000 - 105000000)` · `Actual: 103660500` (0,13 m bajo el tablero).
- `Ground_StaysOnceTheFootbridgeIsGone` (lado y esquina): `Assert.InRange() Failure`, por lo mismo.
- `Ground_IsNeverOverTheDeck` (tablero bajando): `34787 over the deck at Mm2 { X = 25100, Z = 33000 }`.
- `Order_TakesTheLevelsOfThePreview` (lado y esquina): `Assert.All() Failure` · `Assert.Contains() Failure: Filter not matched in collection`.
- `Build_OfAnAccess_SharesTheNodeAndShapesAWalkableRamp` (042, ajustado): `Assert.Equal() Failure` · `Expected: 115000` · `Actual: 112321`.
- CA-H042b-3 y 4 son guardas: ya pasan sin la implementación.
- `Plan_WithEarthOverTheDeckThatCannotBeLowered_IsStillPriced` guarda el fin del bucle de recorte: se colgaba (detector a 40 s) con la primera versión del bucle.
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
