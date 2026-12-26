# Historia 105: Confirmar solo lo que se vio, y región suficiente

> **Épica**: herramientas-de-trazado · **Estado**: Hecha (2026-12-26) · **Capa**: Presentación · **Tipo**: Lógica · **Estimación**: M
> **Origen**: tanda A3 de `triaje-deuda-y-errores-2026-12-24.md` (S1, S2; r730 en `hallazgos-abiertos.md`). **Paga**: sin TD (hallazgos)
> **Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobada), «Revalidación» (línea ~180) · **ADR**: ADR-0016 D6 y D7 (aprobado)
> **Cambia la simulación**: no.

## Defectos comprobados en el código
- **S1**: `Presentation/Tools/TerrainPlanController.cs:~340-351` (`TerrainConfirmation.Settle`) compara solo `Fingerprint()` (partes y totales de coste) y envía la `OrderFingerprint` recién calculada, que el jugador no ha visto.
- **S2a**: `RoadToolFeed.Frame` llama a `Declare(declared)` antes de `_controller.Frame()`, que recoge la confirmación: un plano devuelto se evalúa un fotograma con la región vieja (`TerrainToolFeed` recoge primero).
- **S2b**: `RoadPlanController.ChunksOf` toma solo los trozos de la línea más el margen de `tool_region_margin_chunks` (1 trozo, 32 m), pero `max_batter_width_m` es 50: un talud más ancho lee un trozo sin capturar y la consulta falla.

## Criterios de aceptación
- [x] CA-H105-1: con un `ReadersOf` que devuelve otro suelo con los mismos totales, la confirmación da `Differs` y no envía nada. Hoy falla: envía (`TerrainPlanController.cs:349-351`). Comparar con `!=` (ambas huellas pueden ser `default`).
- [x] CA-H105-2: tras devolver un plano, su primera evaluación usa la región ya declarada para él. Hoy falla (orden en `RoadToolFeed.Frame`).
- [x] CA-H105-3: un camino con talud de 40 m en la orilla se evalúa sin error. Hoy falla: trozo sin capturar (`RoadPlanController.ChunksOf`).

## Archivos (4)
`Presentation/Tools/TerrainPlanController.cs`, `Presentation/Tools/RoadPlanController.cs` (ampliar `ChunksOf` en medio ancho + `MaxBatterWidthM`, como `TerrainPlanController.ChunksOf`; `RoadToolWorld` recibe el valor), `Presentation/Tools/RoadToolFeed.cs`, `Game/HostedGame.cs` (línea 39, `new RoadToolWorld(...)`).

`TerrainToolFeed.cs`, de la lista del triaje, no hace falta.

Recontado contra `main` `f39cc591` (r769): 4; las tres premisas siguen. En CA-H105-1 la comparación de `OrderFingerprint` se **añade** a la de `Fingerprint()` (los totales de coste los quita la 104).

**Test que cambia**: `Confirm_SendsTheFingerprintOfTheRevalidatedOrder` (`TerrainPlanControllerTests.cs`, de la 093b) fija hoy lo contrario de CA-H105-1: cambia la huella de la orden y espera que se envíe. Pasa a esperar `Differs`. Los tres tests que construyen `RoadToolWorld` reciben el valor nuevo.

## Dependencias
Ninguna sin integrar. En serie con la 104 y la 096 (`TerrainPlanController.cs`): orden 105, 104, 096.

## Evidencias
**Fallo inicial** (`dotnet test tests/Presentation.Tests -m:1 --filter "FullyQualifiedName~PlanControllerTests|FullyQualifiedName~ToolFeedTests"`: 4 fallan, 69 pasan):
```
RoadToolFeedTests.AReturnedPlan_WaitsForItsRegion_AndIsNeverAFailedQuery
  Assert.Null() Failure: Value is not null — Error = Chunks 0, 1, 2, 4, 5, 6, 8, 9, 10 have not arrived from the publication.
TerrainPlanControllerTests.Confirm_WhenOnlyTheOrderChanged_SendsNothing_AndSaysSo
  Assert.Empty() Failure: Collection was not empty
RoadPlanControllerTests.Declare_HoldsTheLongestBankAlongTheWholeRoad
  Assert.Equal() Failure: Collections differ — Expected: [···, 10, 11, 12, 13, 14, ···]  Actual: [···, 10, 11]
RoadPlanControllerTests.ALongBankBesideTheRoad_IsReadFromTheCapture
  Assert.Null() Failure: "The capture of step 7 does not hold chunk 13."
```

**Verde final**: `dotnet test tests/Presentation.Tests -m:1`: 2425 pasan, 0 fallan; `dotnet build TheGrass.sln` sin warnings; `dotnet format --verify-no-changes` OK. Tras el refactor: `--filter "FullyQualifiedName~Tools"`, 642 pasan.

Tests por criterio: CA-H105-1 `Confirm_WhenOnlyTheOrderChanged_SendsNothing_AndSaysSo`; CA-H105-2 `AReturnedPlan_WaitsForItsRegion_AndIsNeverAFailedQuery`; CA-H105-3 `ALongBankBesideTheRoad_IsReadFromTheCapture` y `Declare_HoldsTheLongestBankAlongTheWholeRoad`.

**Archivos reales (5)**: los 4 de la ficha y `Presentation/Tools/ChunkBoxes.cs` (refactor que quita la duplicación entre las dos herramientas).

**Decisiones propias**: el alcance de los caminos usa el ancho mínimo del primer tipo (el que dibuja la herramienta), más el talud máximo y una celda, como la zanja; cada tramo largo se parte en trozos de medio chunk para no declarar la caja entera de una diagonal; una diferencia solo en la orden da `Differs` sin parte ni posición, como una diferencia solo de coste.

## Arreglos de la revisión previa (2026-12-25)
- **Hallazgo 1** (empalmar con un camino largo): la región incluye el eje entero de los tramos que siguen el terreno y a los que se acerca un trazo (`ChunkBoxes.AddJoined`). Fallo inicial de `ABranchFromALongRoad_ReadsTheWholeRoadFromTheCapture`: `"The capture of step 7 does not hold chunk 6."`
- **Hallazgo 4** (diagonal de la zanja): el corte en partes pasa a `ChunkBoxes.AddAlong` y lo usan las dos herramientas. Fallo inicial de `TheDeclaredRegion_OfALongDiagonal_FollowsTheTrench`: `210 out of 256 items in the collection did not pass`.
- **Hallazgo 3** (coste): el alcance ya no suma el margen de la región (`CaptureBuilder.ReachBeyondMargin`). Fallo inicial de `Declare_DoesNotAddTheMarginToTheReachOfTheBanks`: la región tenía los trozos 12-15. `TheDeclaredRegion_CoversTheWidthOfTheBand` esperaba esa suma doble y pasa a pedir el trozo que la banda alcanza.
- **Medida** de `ChunkBoxes` más `CaptureBuilder.Build`, camino recto de 1 km, Release, 8 repeticiones con un test desechable (máquina sin otro `dotnet` al empezar):

| | Trozos de la región | Primera captura | Tras añadir 40 m |
|---|---|---|---|
| Antes (margen sumado dos veces) | 234 | 1,3-1,6 ms (2,6 en una) | 0,46-0,50 ms |
| Después | 148 | 0,55-0,76 ms | 0,26-0,27 ms (1,7 en una) |

  La primera ejecución del proceso (compilación JIT) da 8,6 ms. La primera captura sigue por encima de los 0,5 ms de ADR-0016 (D7, criterio 5): lo que queda es repartir las copias entre fotogramas, fuera de esta historia; queda como CA-H076-8.
- **Arcos** (visto al descontar el margen, que los tapaba): la región sigue el eje muestreado de cada trazo y no las cuerdas entre clics. Fallo inicial de `Declare_HoldsTheChunksUnderAnArc`: `Not found: 9`.
- **Hallazgo 2**: historia 112, bloqueada por el reclamo de `r691-079b`.
- **Archivos tras los arreglos (6)**: los 5 de abajo y `Presentation/Tools/CaptureBuilder.cs`.
- **Verde**: `dotnet test TheGrass.sln -m:1 --filter "Category!=Slow"`: Presentation 2421 pasan, Simulation 9473 pasan y 1 omitido, 0 fallan; `dotnet build` sin warnings; `dotnet format --verify-no-changes` OK; premisas, historias y deuda sin hallazgos.

## Repaso de la revisión previa (r777, hallazgos 5 a 7)
- **Hallazgo 5** (taludes de las plataformas): donde una muestra del trazo está cerca de un tramo de la red o de otro trazo del plano, la región se ensancha según las reglas: distancia de búsqueda, más la plataforma (ángulo mínimo, ancho máximo y tangente máxima, `ChunkBoxes.PlatformReach`), más el alcance de siempre. Lejos de los empalmes la región no cambia. Basta con el ángulo mínimo porque el evaluador no pide movimiento de tierras a lo que no se puede construir. Fallo inicial de `Declare_HoldsTheBanksOfThePlatformOfAJunction` y `Declare_HoldsTheBanksOfThePlatformBetweenTwoStrokes`: `Not found: 7`.
- **Hallazgo 6** (empalme no detectado): la búsqueda llega a 3/4 de parte (más que la media diagonal) más el margen que usa `RoadPlanTopology.Near`. Fallo inicial de `Declare_FindsACrossingBetweenTwoSamplesOfADiagonal`: `Not found: 7`. El caso del extremo que toca un camino de 4 m ya se detectaba (la muestra es el propio extremo y la búsqueda sumaba media parte); no tiene test propio.
- **Hallazgo 7** (ancho de la banda sin test): `TheDeclaredRegion_CoversTheWidthOfTheBand` pasa a `TerrainPlanControllerTests`, sin margen. Comprobado quitando el ancho del cálculo: `Not found: 9`. Los comentarios descolocados vuelven a sus tests.
- **Coste, sin medir**: la región crece junto a los empalmes (con talud de 50 m, unos 54 m más allá del margen alrededor de cada muestra cercana; un trazo que corre junto a un camino ensancha todo ese tramo). La primera captura ya pasaba de 0,5 ms: entra en CA-H076-8.
- **Verde**: `dotnet test TheGrass.sln -m:1 --filter "Category!=Slow"`: Presentation 2424 pasan, Simulation 9473 pasan y 1 omitido, 0 fallan; `dotnet test tests/Presentation.Tests` entero, 2437 pasan; `dotnet build` sin warnings; `dotnet format --verify-no-changes` OK; `comprobar-deuda` sin hallazgos.

## Segundo repaso de la revisión previa (r777, hallazgos 8 y 9)
- **Hallazgo 8** (empalmes que se funden): la región incluye también el entorno de los empalmes existentes, en cadena por tramos, a menos de dos `PlatformReach` (`ChunkBoxes.AddFusable` y `AddFused`). Fallo inicial de `Declare_HoldsThePlatformOfAChainOfJunctionsThatMayFuse`, comprobado con la distancia de fusión a 0: `Not found: 7`.
- **Hallazgo 9** (coste sin medir): los casos con empalmes pasan a CA-H076-8.
- **Verde**: `dotnet test TheGrass.sln -m:1 --filter "Category!=Slow"`: Presentation 2425 pasan, Simulation 9473 pasan y 1 omitido, 0 fallan; `dotnet test tests/Presentation.Tests` entero, 2438 pasan; `dotnet build` sin warnings; `dotnet format --verify-no-changes` OK.

## Tercer repaso de la revisión previa (r777, hallazgo 10)
- **Hallazgo 10** (distancia de fusión de los datos): `FusingMm` es la mayor de los núcleos, la separación mínima y la curva por ancho (`ChunkBoxes.FusingDistanceOfData`). Además, cuando la de los datos supera a la de los núcleos, la región incluye la caja de todos los lugares con empalme posible: la plataforma fundida va de uno a otro y no queda junto a ninguno. Con los datos del juego la región no cambia. Fallo inicial de `Declare_HoldsTheWholePlatformOfJunctionsFusedByTheDistancesOfTheData` (curva y separación): `Not found: 15`, con la región `[0, 1, 4, 5]`.
- **Clase entera**: `TheDistancesOfTheRules_AreAllKnownToTheRegion` recorre las reglas por reflexión (propiedades `…Mm` y curvas por ancho) y falla si aparece una sin clasificar. No ve las distancias que no estén en `IRoadRulesReader` ni acaben en `Mm` (el talud máximo llega por `RoadToolWorld.MaxBatterWidthM`).
- **Verde**: `dotnet test TheGrass.sln -m:1 --filter "Category!=Slow"`: Presentation 2428 pasan, Simulation 9473 pasan y 1 omitido, 0 fallan; `dotnet format --verify-no-changes` OK. Sin archivos de producción nuevos.

## Cuarto repaso de la revisión previa (r777, hallazgos 11 y 12)
- **Hallazgo 11** (esquinas lejos de los empalmes fundidos): la caja de los lugares con empalme se ensancha por los cuatro lados en la tangente más lo que puedan distar (la fusión, o el ancho más el fondo de la caja si la cadena es más larga), con el mapa como tope (`ChunkBoxes.AddSpan`). Test `a837eba5`, arreglo `8e17974f`. **Fallo inicial** (con el `ChunkBoxes.cs` de `a837eba5`, `dotnet test tests/Presentation.Tests -m:1 --filter "FullyQualifiedName~RoadPlanControllerTests"`: 2 fallan, 27 pasan): `Declare_HoldsTheCornersFarFromJunctionsFusedByTheDistancesOfTheData` (`Not found: 15`) y `Declare_HoldsTheCornersFarFromAChainOfJunctionsFusedByTheDistancesOfTheData` (`Not found: 12`).
- **Verde** (hallazgo 12, sobre `8e17974f`): `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Presentation 2430 pasan, Simulation 9473 pasan y 1 omitido, 0 fallan.

## Revisión de código
Fecha: 2026-12-25 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: TerrainPlanController, RoadPlanController, RoadToolFeed, HostedGame, ChunkBoxes
1. La caja ensanchada de chunks estaba repetida en las dos herramientas — Consecuencia: dos sitios que cambiar juntos — Propuesta: arreglado en el commit `refactor(herramientas-105)`.
2. Los caminos declaran ahora unos 54 m a cada lado (antes solo los chunks de la línea), así que un camino largo captura bastantes más chunks — Consecuencia: posible tirón al trazar caminos muy largos; no medido — Propuesta: el usuario lo mira al probar; la medida del fantasma es de las historias 056 y 076.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Sin parte visible; decisiones propias aceptadas por el usuario el 2026-12-26; bateria 2026-12-26-bateria-b (PASS).
