# Historia 042b: El extremo de la pasarela se apoya en la tierra de la rampa

> **Épica**: pasarelas (`production/epics/pasarelas.md`) · **MVP**: sí
> **Estado**: Hecha (2027-01-02)
> **Rama**: sesion/r1171-apoyo
> **Capa**: Funcionalidad · **Tipo**: Integración · **Estimación**: M · **Cambia la simulación**: sí
> **Versión del manifiesto**: 2026-12-12b · **Última actualización**: 2026-12-30
> **Origen**: plan de las rampas (`production/informes/revisiones/plan-rampas-pasarela-2026-12-30.md`, sección 2)
> **Especificación**: `logistica/caminos` (aprobada), regla 9 («El tablero no corta el terreno» y «Extremos») · **ADR**: ADR-0016 (aprobado) D4 y D5

## Contexto
El terreno solo tiene una altura cada 2 m, en el centro de cada celda. Si el extremo cae entre dos celdas, la de debajo del tablero se queda en el suelo y la primera de la rampa ya ha bajado. Con 0,5 m de altura, la tierra llegaría al extremo a 0,12 m: un escalón de 0,38 m (calculado, sin ver en el juego).

## Criterios de aceptación
- [x] CA-H042b-1: con el extremo a 0,50 y a 1,00 m sobre llano, y su nodo en el centro, en un lado y en una esquina de celda, el terreno terminado queda en el nodo a 0,05 m o menos por debajo del tablero. — `Access_BringsTheGroundUpToTheEndOfTheDeck`
- [x] CA-H042b-2: ese terreno no pasa por encima del tablero en ningún punto, tampoco con el tablero bajando desde ese extremo a 15°. — `Ground_IsNeverOverTheDeck`, `Ground_IsNeverOverTheFarEndOfAShortDeck` y los tres barridos `Ground_FitsUnderADeck*` (hasta la punta, con 1 mm de redondeo)
- [ ] CA-H042b-3: solo cambian de cota celdas a menos de una celda del nodo; el resto del terreno bajo el tablero queda idéntico. — **parcial**: `Ground_UnderTheDeckIsLaidOnlyNextToTheNode` y `Ground_UnderASteepDeckIsOnlyTheBankOfItsBearing`; más allá de una celda solo hay talud natural (ver «Decisiones propias»)
- [x] CA-H042b-4: ningún paso de la rampa supera `max_walkable_slope_deg`. — `Ramp_HasNoStepOverTheWalkableSlope`
- [x] CA-H042b-5: vista previa y orden dan la misma huella y el mismo coste. — `Order_TakesTheLevelsOfThePreview`; el coste, por la huella del plan que la orden comprueba al aplicarse
- [x] CA-H042b-6: borrada la pasarela, la tierra se queda (caso límite «rasante fija»). — `Ground_StaysOnceTheFootbridgeIsGone`
- [ ] CA-H042b-7: captura en el valle de los dos extremos con su camino, en llano y en ladera, revisada por el usuario: se ve la rampa de tierra, sin escalón. — pendiente del usuario

## Fallo esperado
CA-H042b-1, nodo en el lado de una celda y 0,50 m: `Assert.InRange() Failure`, terreno 0,38 m por debajo del tablero. Con el nodo en el centro ya pasa.

## Archivos (5 de producción)
`src/Simulation/Roads/`: `AccessRamp.cs` (celdas de apoyo, límite de cota bajo el tablero y ajuste del talud), `RoadPlanSurface.cs` (la franja las incluye), `RoadTerraformingRequest.cs` (`PiecesOf`), `RoadPlanEvaluator.cs` (`SurfaceOf` y aviso de acequia), `RoadPlanElevation.cs` (los tableros que acaban en un nodo).
Tests: `tests/Simulation.Tests/Roads/FootbridgeAccessGroundTests.cs` y `FootbridgeAccessTests.Sweep.cs` (nuevos) y `FootbridgeAccessTests.Game.cs` (la celda que apoya el extremo queda a la cota del tablero).

## Decisiones propias
- (Aceptado por el usuario, 2026-12-31, incluido el escalón de hasta unos 25 cm) La tolerancia es de 0,05 m. Si con el tablero en pendiente chocan los criterios 1 y 2, manda el 2: a 15° el terreno queda hasta 0,21 m por debajo del extremo en tableros de 6 m o más. En los más cortos y empinados las mismas celdas sirven a los dos extremos y el escalón puede ser mayor (unos 0,25 m con 2 m de largo y 0,5 m de caída).
- [PREGUNTA: aplicada la recomendada] **CA-H042b-3 no se cumple al pie de la letra y no puede:** el relleno de apoyo tiene su talud (terraformación, regla 8), que pasa de una celda bajo el tablero; en `main` ya pasaba con el nodo en el centro o en un lado. Se lee así: la cota que pone el acceso bajo el tablero queda a menos de una celda del nodo; más allá solo hay talud, que baja desde esa cota. La alternativa es un muro bajo la pasarela (historia propia).
- [PREGUNTA: aplicada la recomendada] Donde el talud pasaría por encima del tablero (bajando más de unos 13°, o cerca del otro extremo), se baja la tierra de la que sale; no se pone tierra más allá. También se bajan sus vecinas lo justo para que la obra no se rechace por pendiente. Ninguna celda baja del suelo actual.
- Entre la última celda bajo el tablero y la de fuera el terreno va en línea recta: esa última celda queda más baja para que la línea no pase por encima de la punta.
- Las celdas de apoyo son las menos de una celda del nodo en cada eje (de 1 a 4), las que dan la cota del terreno en él; las de fuera del ancho del camino entran también en la orden.
- `SurfacesOf` (solo la usan los tests) limita la franja, pero no ajusta el talud; el coste y la orden sí.

## Fuera de alcance
Ver la rampa en 3D antes de confirmar: el plano sigue marcándola sobre el suelo de hoy, con su coste.

## Dependencias
042.

## Evidencias
**Fallo inicial**: con los tests definitivos sobre el código de `dca553800`, `dotnet test tests/Simulation.Tests/Simulation.Tests.csproj --filter "FullyQualifiedName~FootbridgeAccess" -m:1`: 19 fallan, 77 pasan.
- `Access_BringsTheGroundUpToTheEndOfTheDeck` (lado y esquina): `Assert.InRange() Failure` · `Range: (104500000 - 105000000)` · `Actual: 103660500` (0,13 m bajo el tablero).
- `Ground_StaysOnceTheFootbridgeIsGone` (lado y esquina): `Assert.InRange() Failure`, por lo mismo.
- `Ground_IsNeverOverTheDeck` (tablero bajando): `34787 over the deck at Mm2 { X = 25100, Z = 33000 }`.
- `Order_TakesTheLevelsOfThePreview` (lado y esquina): `Assert.All() Failure` · `Assert.Contains() Failure: Filter not matched in collection`.
- `Build_OfAnAccess_SharesTheNodeAndShapesAWalkableRamp` (042, ajustado): `Assert.Equal() Failure` · `Expected: 115000` · `Actual: 112321`.
- CA-H042b-3 y 4 son guardas: ya pasan sin la implementación.
- `Plan_WithEarthOverTheDeckThatCannotBeLowered_IsStillPriced` guardaba el fin de un bucle de recorte que ya no existe; se conserva como caso límite.
**Fallo inicial de los arreglos de `previa-r1171-apoyo`** (barrido sobre `6713d771e`): 81 fallan, 111 pasan.
- `Ground_UnderASteepDeckIsOnlyTheBankOfItsBearing`: `(24000, 33000) 12000 mm, fall 2679: 18753 laid at (29000, 33000)` (hallazgo 1).
- `Ground_IsNeverOverTheFarEndOfAShortDeck`: `(24000, 33000) 2000 mm, fall 2500: 1250 over the deck at 2000, 0` (hallazgo 2).
**Barrido**: largos de 2 a 12 m; caídas de 0, 5, 10, 12, 13, 14 y 15°; nodo en centro, lado, esquina y fuera de la rejilla. Con el tablero alineado con su camino: con y sin cauce, el otro extremo a ras y a 0,5 m, y los dos accesos en ambos órdenes. Con el tablero a 30, 45, 60 y 90° del camino: caminos de 1,5 y 4 m de ancho. Ninguno falla ni se rechaza.
**Verde final**: sobre `abc26dad2`.
- Rápidas (`Category!=Slow`): `Simulation.Tests`, 11864 pasan, 0 fallan, 1 omitido; `Presentation.Tests`, 3801 pasan.
- Lentas en Release de `Roads`: 162 pasan. Las de `Session` y `SimCli` no se han repetido tras los arreglos.
- Hash con río (`--seed 1 --days 1`): día 1 12:00 `53c88b320adbd892`, el esperado; 24:00 `0c6d60f624eafa2c`, igual que antes de los arreglos.
- Pendientes: soak y captura (CA-H042b-7).

## Revisión de código
Primera pasada, `production/informes/revisiones/previa-r1171-apoyo.md` (r1174, 2026-12-30): 3 hallazgos (1 serio, 1 medio, 1 menor), arreglados en la rama. Repaso (r1177): APROBADA; midió escalones de hasta unos 0,4 m en tableros cortos y empinados (4 m a 15° sobre un cauce), no los 0,25 m de «Decisiones propias».

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2027-01-02 (cierre en lote) · **Evidencias**: 2027-01-02-bateria-b.md (commit 31b8430a8), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Captura de caminos 046 aceptada por el usuario (2027-01-02) como estado actual de las pasarelas; el canto queda en 042d
