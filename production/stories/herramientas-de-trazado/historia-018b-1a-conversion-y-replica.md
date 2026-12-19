# Historia 018b-1a: Conversión del resultado de la consulta y réplica sin copias dobles

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-19)
> **Capa**: Presentación · **Tipo**: Lógica · **Estimación**: S
> **Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 3 y 4 · **ADR**: ADR-0011, ADR-0016 (aprobados)
> **Origen**: nota de la 017b (conversión `PreviewResult → PlanSummary`), hallazgo 16 de la revisión r322 (copias dobles del trozo) y riesgo 7 del especialista (firma por referencia). Recuento con archivo:línea en la ficha 018b-1.

## Criterios de aceptación
- [x] CA-H018b1a-1: `PlanSummary` y `CostLine` pasan de `Game` (`ToolPanel.cs`) a `src/Presentation/Tools/PlanSummary.cs`, con la conversión `PreviewResult → PlanSummary` (éxito, consulta fallida, costes por línea); `Game` solo importa el tipo movido.
- [x] CA-H018b1a-2 (hallazgo 16): `RegionMirror.IsTooDeep` y `Take` copian el trozo una sola vez y `CaptureBuilder.Build` no reserva con `Where/ToArray` en cada llamada: test de asignaciones de `Build` (bytes acotados) y «demasiado profundo» evaluado una vez por trozo; el resultado de `Build` es idéntico al anterior.
- [x] CA-H018b1a-3 (riesgo 7): test en `tests/Simulation.Tests` que fija que `RoadNetworkPublisher` y `EarthworksPublisher` devuelven el mismo objeto mientras no cambia nada, así que la firma por referencia no cambia en cada paso.
- [x] CA-H018b1a-4: `ArchitectureTests` y `NoLiteralsInCodeTests` en verde; `ToolPanel` y las capturas de la 017b siguen mostrando lo mismo.

## Archivos
Producción: 4 (recontados contra `main` el 2026-12-19, sesión r342).
- src/Game/Tools/ToolPanel.cs (quita los dos tipos)
- src/Presentation/Tools/PlanSummary.cs (nuevo: tipos y conversión)
- src/Presentation/Tools/RegionMirror.cs
- src/Presentation/Tools/CaptureBuilder.cs
- Tests (no cuentan): tests/Presentation.Tests/Tools/*, tests/Simulation.Tests/Publication/SignatureStability*

## Fuera de alcance
La sesión en el valle (018b-1b), confirmar (018b-2).

## Evidencias
**Exigido**: test xUnit antes que la implementación (Lógica). Fallo inicial con aserción (firmas que compilan primero; para CA-2 y CA-3, que ya pueden pasar, obtenerlo mutando la producción y anotando la mutación).

**Fallo inicial** (2026-12-19; commit de tests `933cc7e5`, con el esqueleto `PlanSummary.Of` que devuelve un resumen vacío):
- CA-1: `PlanSummaryTests.Of_ASuccessfulAnswer_CountsNotBuildableAsProblemsAndAdjustedOrReasonedAsWarnings` → `Assert.Equal() Failure: Expected 2, Actual 0`; `Of_AFailedQuery_...` → `Assert.True() Failure`; `Of_ASuccessfulAnswer_GivesOneCostLinePerItem...` → `Collections differ` (esperado `[wood 20, work 750]`, real `[]`).
- CA-2: `CaptureBuilderTests.Build_NothingChanged_ReservesNoCopyOfAnyLayer` → `Reserved 11560 bytes` (cota de la ficha: menos de 4 copias de un recuento de relleno de un trozo; ver nota). El hallazgo era la copia doble de `IsTooDeep` (una por `Build` y otra por `Take`, 9 trozos).
- CA-3 (ya pasaba): `SignatureStabilityTests` (2 tests) pasa sin cambiar producción. **No se obtuvo el fallo por mutación**: el hook rechazó editar `RoadNetworkPublisher.cs` (ruta no reclamada). Los tests usan `Assert.Same` entre pasos, así que fallarían si un publicador reconstruyera el objeto sin cambios; la propia `RoadNetworkPublisherTests.Publish_WithoutChanges_SharesTheSameReference` ya cubre cada publicador por separado.
- Nota: la cota se fijó primero en 2 copias (1024 B); tras la corrección quedan 1600 B (la lista y los enumeradores de la propia captura), así que se subió a 4 copias (2048 B) en el commit del arreglo, con el motivo en el comentario. Sigue lejos de los 11 560 B previos.

**Verde final** (2026-12-19): `dotnet build` 0 avisos; `dotnet format TheGrass.sln --verify-no-changes` limpio; `dotnet test TheGrass.sln --filter "Category!=Slow"` 1857 (Presentation) + 8674 (Simulation) en verde; `comprobar-premisas.ps1` sin hallazgos. Sin SimCli ni soak (hash sin cambio: solo Presentation y tests). Commits: `933cc7e5` (test), `2149ca43` (feat), `b2d01457` (fix).

**Decisión aplicada** `[PREGUNTA: aplicada la recomendada — corregida tras la revisión previa]`: «aviso» (`Warnings`) = solo partes `Buildable` con alguna razón (reglas 3 y 4 de la especificación: «Ajustada» y «Construible con aviso» son estados distintos); «problema» = `NotBuildable`. `[PREGUNTA: aplicada la recomendada]` Los avisos que el modelo lleva como notas (`PlanEvaluation.Notes`, «intransitable ahora») no tienen parte y no entran en «N avisos». Parte con las dos causas: `PlanMarkModel` y el resumen leen la clase que el evaluador da a la parte (una sola por parte), así que ambos son coherentes entre sí; el orden del enum (`Adjusted` > `Buildable`) frente al de la especificación (con aviso > ajustada) es del evaluador y queda anotado para la principal.

**Arreglos de la revisión previa** (2026-12-19, commits de test y de fix tras `a506a2c1`):
- Hallazgo 1: fallo inicial `PlanSummaryTests.Of_APathOfThreeAdjustedParts_ShowsNoWarnings` → `Expected 0, Actual 3`; `Of_ASuccessfulAnswer_CountsNotBuildableAsProblemsAndReasonedBuildableAsWarnings` → `Expected 1, Actual 2`; `PlanConfirmationTests.WithNoProblem_TheNextProblemGoesThroughTheWarnings…` → `Expected Mm2(0,5000), Actual null`. `PlanConfirmation.NextProblem` usa ahora las mismas partes que el resumen (`WarnedPartsOf`); producción tocada en total: 4 archivos.
- Hallazgo 2: `RegionMirror.TakeChecked` (toma sin guarda) para `Build`, que ya preguntó por la profundidad; `Take` conserva su guarda para quien no pregunta. CA-2 cumple «una vez por trozo»; sin test propio (no se observa por conducta). El test de asignaciones cubre la copia doble de `IsTooDeep`, no esta doble comprobación: esta no reserva memoria.
- Hallazgo 3: cota 1700 B (medido 1600 B). Mutación: en `Build`, `HasChunkWhere(needed, missing: true)` → `needed.Where(chunk => !_replica.HasArrived(chunk)).ToArray().Length > 0` da `Reserved 1800 bytes` y el test falla; revertida.
- Verde: batería rápida 1858 (Presentation) + 8674 (Simulation), format limpio, premisas sin hallazgos.

**Repaso (hallazgos 4 y 5)**: 4) `RegionMirror.TakeChecked` pasa a `internal` (solo lo usa `CaptureBuilder`, mismo ensamblado); sin test, porque no hay conducta nueva que probar (es visibilidad). 5) Refactor en commit aparte (`0fdd6fba`): `PlanSummary.IsWarning` es `internal static` y `PlanConfirmation.WarnedPartsOf` lo usa; `PartsOf` recibe el predicado. Sin test nuevo: los tests del hallazgo 1 ya cubren que resumen y `NextProblem` coinciden, y estuvieron en verde antes y después (1870 + 8674). Producción total de la historia: 4 archivos.

## Revisión de código
Una pasada (sesión autora, sin subagentes; filtro sin modelo pasado). `PlanSummary.Of`: sin Godot ni textos, usa solo `Presentation` y `Simulation.Preview` (permitido); `ArchitectureTests` y `NoLiteralsInCodeTests` en verde. `RegionMirror.IsTooDeep` lee la capa en sitio con un bucle sobre `Span` (sin `ToArray` ni LINQ); `Copy` conserva su única copia del recuento. `CaptureBuilder.Build` sustituye los dos `Where/ToArray` por un bucle con llamadas directas (un delegado por comprobación reservaría memoria); las listas de trozos solo se construyen en la ruta de error. `Build` usa `TakeChecked`, sin segunda comprobación de profundidad. Cinco hallazgos de la revisión previa y su repaso corregidos (ver Evidencias); la regla de aviso vive en un solo predicado y `TakeChecked` es `internal`. Sin defectos abiertos. Pendiente para la principal: `Game` ya no define `PlanSummary` ni `CostLine`; la 018b-1b los usa desde `TheGrass.Presentation.Tools`.

## Dependencias
- Depende de: 017b, 031, 035 (en main). Desbloquea: 018b-1b.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A: solo tests de Simulation)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-19 (cierre en lote) · **Evidencias**: 2026-12-19-bateria-b.md (commit cc04f63f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote 2026-12-19: revision independiente previa APROBADA, bateria completa 2026-12-19-bateria-b PASS; sin captura ni medicion pendiente del usuario.
