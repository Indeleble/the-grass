# Historia 039b: La línea de visión corta en el borde del mapa y deriva su paso de la celda

> **Épica**: render-del-terreno-y-camara · **Estado**: Implementada · **Capa**: Presentación · **Tipo**: Lógica · **Estimación**: S
> **Origen**: criterio CA-H039-2 (menor 4 de `2026-12-19-render-hecho-revision-independiente.md`, r363), que la 039 no pudo hacer: con el código actual tocaba 7 archivos de producción en total (recuento de la sesión r423). `LineOfSight` (`:20`, `:45-54`) recorre a 1 m fijo y no corta en el borde del mapa.
> **Especificación**: `interfaz/camara-y-controles` (aprobada) · **ADR**: ADR-0017 (aprobado)

## Criterios de aceptación
- [x] CA-H039b-1: `LineOfSight` corta el recorrido en el borde del mapa (como `TerrainPicker.ClipToSide`) y deriva el paso de `CellSideMetres / 2` en vez de 1 m fijo. Tests: `TheWalk_EndsAtTheEdgeOfTheMap`, `TheWalk_StepsHalfACell`, `AlongAnEdgeOfTheMap_TheWalkGoesOn`.
- [x] CA-H039b-2: el resultado dentro del mapa es el mismo que antes (test de equivalencia en varios ángulos) y el número de muestras baja fuera del borde. Tests: `InsideTheMap_ThePitchIsThatOfAOneMetreWalk` (8 ángulos), `TheWalk_EndsAtTheEdgeOfTheMap`.
- [x] CA-H039b-3: el lado de la celda llega a `LineOfSight` por `CameraConstraints` desde el `TerrainHeightLayout` (hoy `CameraConstraints` tiene `mapSizeM` pero no el lado de celda, y `TerrainHeightSampler` no expone el layout); sin números de diseño nuevos en el código. Test: `TheWalk_StepsHalfACell`.

## Archivos
Producción: 3 (`src/Presentation/Camera/LineOfSight.cs`, `CameraConstraints.cs`, `src/Presentation/View/TerrainHeightSampler.cs`; busca las rutas reales). Los tests no cuentan. Recontar contra `main`.

Reales (4): `LineOfSight.cs`, `CameraConstraints.cs`, `TerrainHeightSampler.cs` (expone `Layout`, interno) y `TerrainPicker.cs` (`ClipToSide` pasa a interno para no duplicarlo). Tests: `LineOfSightEdgeTests.cs` (nuevo), `LineOfSightTests.cs` y `CameraFixtures.cs`.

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

**Cambio en tests existentes:** los dos `Ca12` de `LineOfSightTests` pasan de celdas de 16 m a las de 2 m del juego (misma tolerancia). Con 16 m, media celda son 8 m y su oráculo de 0,5 m veía cortes entre muestras.

## Desviaciones y pendientes
- `[PREGUNTA: aplicada la recomendada: se cumple CA-H039b-1 tal cual]` La premisa del hallazgo r363 («fuera del mapa las muestras no cambian nada») no vale en salidas oblicuas, y desde el 2026-12-23 el faldón (020a) dibuja ese suelo con la altura de la celda del borde. Con la cámara fuera del mapa, mirando en oblicuo y con poca inclinación, un borde que sube puede ahora tapar el pivote (regla 5). En salidas perpendiculares no cambia nada. Alternativa: seguir el recorrido mientras la celda del borde bajo él cambie (cortar solo en perpendicular o pasada la esquina), que ahorra menos y cambia el criterio. **La decide el usuario antes de integrar.**
- El paso de media celda (1 m con celdas de 2 m, como antes) puede dejar pasar entre dos muestras una arista de hasta unos decímetros. No cambia respecto a lo anterior.

## Revisión de código
Fecha: 2026-12-26 · Veredicto: APPROVED WITH SUGGESTIONS (1 pregunta de diseño abierta) · Archivos: LineOfSight, TerrainPicker, CameraConstraints, TerrainHeightSampler
1. El corte en el borde no ve el faldón en salidas oblicuas (`LineOfSight.cs`, `DistanceToEdgeM`) — Consecuencia: con poca inclinación cerca del borde, el faldón puede tapar el pivote — Propuesta: `[PREGUNTA]` de arriba.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: la equivalencia se prueba con tests)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
