# Historia 019: Una sola cota en los vértices compartidos, con perfil variable (TD-305)

> **Épica**: geometria-compartida (`production/epics/geometria-compartida.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r41-geometria
> **Sesión**: normal
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-12

## Contexto
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), cota de las uniones y rampa
**Pruebas**: criterios de validación 2 y 3 de ADR-0016
**Requisitos**: TR-trazado-003, TR-trazado-004, TR-cam-008
**ADR**: ADR-0016 (aprobado), D2 (redondeo único) y D4 (partición topológica); ADR-0004 (aprobado), D5 y D6
**Resumen del ADR**: un vértice compartido es uno solo y tiene una sola posición y una sola cota; `double` solo en derivados, con vuelta única por `GeoRound`.
**Versión del ADR**: ADR-0016 2026-12-02 · ADR-0004 (vigente)
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Resuelve**: TD-305 (Alta); hallazgos 1 (media, test) y 2 (baja) de la [revisión de código del 2026-12-12](../../informes/revisiones/codigo-hidrologia-001-geometria-caminos-2026-12-12.md)
**Comprobado en el código (2026-12-12)**: `JunctionElevation.HeightsOf` (`JunctionElevation.cs:146-172`) da a un vértice compartido por dos tiras la cota de la primera (`heights[i] ??= …`), así que `HeightOnStrip` de la segunda puede dar otra en ese borde. `BranchAxis.DistanceAlong` (`JunctionBuilder.cs:451-459`) usa la longitud acumulada en `double` de `AxisQueries` mientras el corte y la rampa usan `_lengths` por cuerda redondeadas hacia abajo (hasta ≈ n−1 mm de diferencia en una rama de n cuerdas). Los tests de `JunctionElevationTests.cs:72-122` usan un perfil constante (`ProfileHeight`).

## Criterios de aceptación
- [ ] CA-GEO019-1 (hallazgo 1): un perfil de rama de prueba que varía con la distancia y con el tramo (pendiente distinta por rama); para toda tira, `HeightOnStrip` en cada vértice que comparte con otra tira o con la plataforma coincide con `VertexHeights` de ese vértice. Este test falla antes del cambio (por TD-305) y se ve en el fallo inicial.
- [ ] CA-GEO019-2 (TD-305): GIVEN un vértice compartido por dos tiras absorbidas THEN las dos dan la misma cota en él, sea cual sea el orden de las piezas.
- [ ] CA-GEO019-3 (hallazgo 2): `DistanceAlong` se calcula con `_lengths[k]` más el pie del punto sobre la cuerda k; en una rama curva de 8 cuerdas la distancia de un vértice en mitad de la rama coincide con la del corte y la rampa al milímetro.
- [ ] CA-GEO019-4: los tests actuales de cotas siguen en verde (el de perfil constante se conserva como caso particular).
- [ ] Determinismo: mismas cotas con las ramas y los nodos en otro orden.

## Notas de implementación
- `[PREGUNTA: aplicada la recomendada: en un vértice compartido por dos tiras manda la regla común que ambas cumplen (p. ej. la media exacta de sus dos cotas, redondeada con `GeoRound`) y las dos tiras interpolan hacia ese valor; si la especificación dicta otra prioridad, manda ella]`.
- Va después de 018 porque el borde compartido define qué vértices son comunes.

## Fuera de alcance
- TD-304 (subdividir la tira donde acaba la rampa: malla de caminos) y TD-306 (rampas de los dos extremos: evaluador).

## Archivos
- src/Simulation/Geometry/JunctionElevation.cs
- src/Simulation/Geometry/JunctionBuilder.cs
- tests/Simulation.Tests/Geometry/JunctionElevationTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~JunctionElevationTests"` → `Con error: 9, Superado: 78`.
- `HeightOnStrip_AtEverySharedVertex_IsTheHeightOfTheVertex` (3 casos): `Expected: 1002000 / Actual: 1004000` y similares.
- `HeightOnStrip_AlongTheSharedBorder_IsTheSameFromBothStrips` (3 casos): `Expected: 998900 / Actual: 999650`.
- `HeightOnStrip_AtTheSharedBorder_IsTheMeanOfBothRoadsWhicheverComesFirst` (2 casos): `Expected: 1003000 / Actual: 1002000` (y `1004000` al cambiar el orden).
- `DistanceAlong_OnACurveOfEightChords_AddsTheWholeChordLengths`: `Expected: 7215 / Actual: 7216`.
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 018.
- Desbloquea: caminos 005; la malla de caminos.
- En paralelo con: 020, 021, 022, 023.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Sin línea base hasta montaje 017: anotar como desviación.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
