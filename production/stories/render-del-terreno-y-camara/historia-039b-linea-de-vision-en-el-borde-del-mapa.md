# Historia 039b: La línea de visión corta en el borde del mapa y deriva su paso de la celda

> **Épica**: render-del-terreno-y-camara · **Estado**: Hecha (2026-12-26) · **Capa**: Presentación · **Tipo**: Lógica · **Estimación**: S
> **Origen**: criterio CA-H039-2 (menor 4 de `2026-12-19-render-hecho-revision-independiente.md`, r363), que la 039 no pudo hacer: con el código actual tocaba 7 archivos de producción en total (recuento de la sesión r423). `LineOfSight` (`:20`, `:45-54`) recorre a 1 m fijo y no corta en el borde del mapa.
> **Especificación**: `interfaz/camara-y-controles` (aprobada) · **ADR**: ADR-0017 (aprobado)

## Criterios de aceptación
- [x] CA-H039b-1: `LineOfSight` deja de muestrear donde el suelo ya no cambia (fuera del mapa en los dos ejes; el faldón sigue las celdas del borde al salir en oblicuo, así que allí se sigue mirando). Muestrea cada `CellSideMetres / 2` y en cada línea de centros de celda, donde se dobla el suelo. Tests: `TheWalk_EndsAtTheEdgeOfTheMap`, `TheWalk_StepsHalfACell`, `AlongAnEdgeOfTheMap_TheWalkGoesOn`, `ARidgeOneCellWide_DoesNotSlipBetweenTwoSamples`.
- [x] CA-H039b-2: la regla 5 se cumple también junto a los bordes: ni el faldón ni el terreno cortan la línea de visión. Dentro del mapa la inclinación nunca es menor que la del recorrido de 1 m de antes y coincide con la de uno muy fino (0,05°). Tests: `LeavingTheMapAtAnAngle_TheSkirtNeverCutsTheLineOfSight`, `WithPivotsByTheFourEdges_TheTerrainNeverCutsTheLineOfSight`, `InsideTheMap_ThePitchIsThatOfAFineWalk`.
- [x] CA-H039b-3: el lado de la celda llega a `LineOfSight` por `CameraConstraints` desde el `TerrainHeightLayout` (hoy `CameraConstraints` tiene `mapSizeM` pero no el lado de celda, y `TerrainHeightSampler` no expone el layout); sin números de diseño nuevos en el código. Test: `TheWalk_StepsHalfACell`.

## Archivos
Producción: 3 (`src/Presentation/Camera/LineOfSight.cs`, `CameraConstraints.cs`, `src/Presentation/View/TerrainHeightSampler.cs`; busca las rutas reales). Los tests no cuentan. Recontar contra `main`.

Reales (4): `LineOfSight.cs`, `CameraConstraints.cs`, `TerrainHeightSampler.cs` (expone `Layout`, interno) y `TerrainPicker.cs` (`NextLine` pasa a interno para no duplicarlo). Tests: `LineOfSightEdgeTests.cs` (nuevo), `LineOfSightTests.cs` y `CameraFixtures.cs`.

## Dependencias
Depende de: 039 (para no pisar `CameraController`/`CameraNode`). Registro: `hallazgos-abiertos.md` (r363, menor 4).

## Evidencias
**Fallo inicial** (2026-12-26, `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~LineOfSightEdgeTests"`): 7 fallan, 9 pasan (los 8 de equivalencia y el paso de 1 m con celdas de 2 m son de caracterización).
```
TheWalk_EndsAtTheEdgeOfTheMap (5 casos): Assert.InRange() Failure · Range: (0 - 1) · Actual: 31 (30 en diagonal)
TheWalk_StepsHalfACell(512, 8): Expected: 8 · Actual: 1
TheWalk_StepsHalfACell(32, 0,5): Expected: 0,5 · Actual: 1
```

**Verde final** (2026-12-26): `dotnet test tests/Presentation.Tests`: 2559 pasan, 0 fallan; `dotnet build src/Game` sin warnings; `dotnet format --verify-no-changes` en Presentation y sus tests.

**Arreglos de la revisión previa (r866), Fallo inicial** (2026-12-26, `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~LineOfSight"`):
```
H1: LeavingTheMapAtAnAngle_TheSkirtNeverCutsTheLineOfSight(20, 30, 45): cut at 10 degrees; WithPivotsByTheFourEdges_...: falla (4 fallan, 33 pasan)
H2: ARidgeOneCellWide_DoesNotSlipBetweenTwoSamples (6 de 8 casos): cut at 5,06-6,24 degrees
```
**Verde final** (2026-12-26): rápidas de la solución, 2559 (Presentation) y 10077 (Simulation) pasan, 0 fallan.

**H4 de la revisión previa (r866), Fallo inicial** (2026-12-26, `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~APivotAgainstALineOfCentres"`):
```
APivotAgainstALineOfCentres_ThePitchIsThatOfTheSlope: Assert.InRange() Failure · Range: (8,43 - 9,03) · Actual: 72,04
```
La cota superior pasó después a pendiente + 1°: la cámara queda además 1,5 m sobre el suelo (9,38° a 100 m).

**Verde final tras H4** (2026-12-26): rápidas de la solución, 2560 (Presentation) y 10077 (Simulation) pasan, 0 fallan.

**Cambios en tests existentes:** los dos `Ca12` de `LineOfSightTests` pasan de celdas de 16 m a las de 2 m del juego (misma tolerancia). La equivalencia con el recorrido de 1 m pasa a compararse con uno fino: a 225° el de antes daba 15,12° y ahora 15,22°, porque se saltaba un doblez.

## Desviaciones y pendientes
- **Pendiente de medir en reposo:** el coste por fotograma del recorrido. Peor caso según la revisión r866: unas 9640 muestras (antes 5650), el doble con el pivote tras una loma. Desde entonces solo las muestras que cortan hacen trigonometría (no cambia el número de muestras ni el resultado; ganancia sin medir). Sigue sin reservar memoria (`CameraRestAllocationTests`).
  - **Receta:** en Release, 1000 llamadas a `ClearPitchDeg` con `Stopwatch`; relieve de 2048² celdas de 2 m y `WaterCeilingMirror` real; pivote en (0, 0), rumbo 315°, `MaxDistanceM`, 30°. Repetir con el pivote en el centro y en `main`. En el juego, el mismo encuadre con el perfilador.
  - **Referencia propuesta** (ADR-0011 no fija cifra de cámara): ≤ 0,5 ms. Si se pasa: quitar las muestras de media celda y calcular el máximo de cada tramo entre líneas, que es una parábola.

## Revisión de código
Fecha: 2026-12-26 · Veredicto: APPROVED · Archivos: LineOfSight, TerrainPicker, CameraConstraints, TerrainHeightSampler
H1, H2 y H4 de la revisión previa r866, corregidos en la rama; pendiente el repaso del revisor.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: la equivalencia se prueba con tests)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Sin parte visible; decisiones propias aceptadas por el usuario el 2026-12-26; bateria 2026-12-26-bateria-b (PASS).
