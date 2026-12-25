# Historia 105: Confirmar solo lo que se vio, y región suficiente

> **Épica**: herramientas-de-trazado · **Estado**: Implementada · **Capa**: Presentación · **Tipo**: Lógica · **Estimación**: M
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

## Revisión de código
Fecha: 2026-12-25 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: TerrainPlanController, RoadPlanController, RoadToolFeed, HostedGame, ChunkBoxes
1. La caja ensanchada de chunks estaba repetida en las dos herramientas — Consecuencia: dos sitios que cambiar juntos — Propuesta: arreglado en el commit `refactor(herramientas-105)`.
2. Los caminos declaran ahora unos 54 m a cada lado (antes solo los chunks de la línea), así que un camino largo captura bastantes más chunks — Consecuencia: posible tirón al trazar caminos muy largos; no medido — Propuesta: el usuario lo mira al probar; la medida del fantasma es de las historias 056 y 076.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
