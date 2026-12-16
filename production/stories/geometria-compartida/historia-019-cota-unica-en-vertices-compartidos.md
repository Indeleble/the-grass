# Historia 019: Una sola cota en los vértices compartidos, con perfil variable (TD-305)

> **Épica**: geometria-compartida (`production/epics/geometria-compartida.md`)
> **Estado**: Hecha (2026-12-16)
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
- [x] CA-GEO019-1 (hallazgo 1): un perfil de rama de prueba que varía con la distancia y con el tramo (pendiente distinta por rama); para toda tira, `HeightOnStrip` en cada vértice que comparte con otra tira o con la plataforma coincide con `VertexHeights` de ese vértice. Este test falla antes del cambio (por TD-305) y se ve en el fallo inicial. (`HeightOnStrip_AtEverySharedVertex_IsTheHeightOfTheVertex`, `HeightOnStrip_AnyRunOfRoadsOnTopOfEachOther_AgreesWithEverySharedVertex`)
- [x] CA-GEO019-2 (TD-305): GIVEN un vértice compartido por dos tiras absorbidas THEN las dos dan la misma cota en él, sea cual sea el orden de las piezas. (`HeightOnStrip_AtTheSharedBorder_IsTheMeanOfBothRoadsWhicheverComesFirst`, `HeightOnStrip_AlongTheSharedBorder_IsTheSameFromBothStrips`, `HeightOnStrip_PastTheSharedBorder_ReturnsToTheOwnProfileWithoutAJump`)
- [x] CA-GEO019-3 (hallazgo 2): `DistanceAlong` se calcula con `_lengths[k]` más el pie del punto sobre la cuerda k; en una rama curva de 8 cuerdas la distancia de un vértice en mitad de la rama coincide con la del corte y la rampa al milímetro. (`DistanceAlong_OnACurveOfEightChords_AddsTheWholeChordLengths`)
- [x] CA-GEO019-4: los tests actuales de cotas siguen en verde (el de perfil constante se conserva como caso particular).
- [x] Determinismo: mismas cotas con las ramas y los nodos en otro orden. (`Of_NodesAndBranchesInAnotherOrder_GivesTheSameHeights`)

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
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` → Presentation 1119/1119; Simulation 6933 correctas, 0 con error, 1 omitida (13 min). `dotnet build` sin warnings y `dotnet format --verify-no-changes` en orden.

## Decisiones y desviaciones
- `[PREGUNTA: aplicada la recomendada: las vías solapadas son una sola calzada en todo su ancho]` En el tramo compartido la cota de cada punto es la media exacta de lo que tendría cada vía del grupo (rectas, de nodos distintos, en el mismo sentido y unidas por vértices compartidos). Un grupo de tres incluye la media de las tres aunque las de los extremos no se toquen.
- `[PREGUNTA: aplicada la recomendada: la vía que sigue vuelve a su cota en una rampa]` Pasado el último vértice compartido, la diferencia se desvanece en `union_rampa_m` (o en lo que quede de tramo). La especificación no dice cómo se vuelve.
- En el tramo compartido `HeightOnStrip` mide la distancia con el punto (`DistanceAlong`) e ignora la que se le pasa, para que las dos tiras den exactamente lo mismo.
- Redondeo con `Exact.Rounded` (entero) en lugar de `GeoRound`: la media es de enteros.
- Soak: no se ejecuta; sin línea base hasta montaje 017.
- TD-306 sigue abierta: con la 018 un tramo entre dos uniones comparte vértices con ambas y cada unión calcula su cota por separado.

## Revisión de código
Fecha: 2026-12-12 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `JunctionElevation.cs`, `JunctionBuilder.cs`, `JunctionElevationTests.cs` (revisión de la propia sesión; ADR-0016 y ADR-0004 cumplidos, TDD en orden)
1. `HeightOnStrip` ignora `distanceMm` dentro de un tramo compartido — Consecuencia: quien pase una distancia distinta de la del punto no verá su efecto ahí — Propuesta: deuda (disparador: la historia de la malla de caminos).
2. Cada unión calcula por separado la cota de un tramo absorbido que comparte con la otra — Consecuencia: la malla puede tener un escalón entre las dos uniones — Propuesta: deuda ya anotada, TD-306 (disparador: el evaluador de caminos); ampliar su texto a los vértices compartidos de la 018.

## Dependencias
- Depende de: 018.
- Desbloquea: caminos 005; la malla de caminos.
- En paralelo con: 020, 021, 022, 023.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Sin línea base hasta montaje 017: anotar como desviación.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
