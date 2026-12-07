# Historia 009: Punto del eje más cercano (`ClosestPointOnAxis`)

> **Épica**: geometria-compartida (`production/epics/geometria-compartida.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/dev-geometria-009
> **Versión del manifiesto**: 2026-12-07f
> **Última actualización**: 2026-12-07

## Contexto
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (estado: aprobado), pilares junto a un camino
**Pruebas**: criterios de ADR-0016 (D10)
**Requisitos**: TR-cam-008
**ADR**: ADR-0016 — Geometría compartida (estado: aprobado), D10
**Resumen del ADR**: la primitiva compartida del imán y de los pilares trabaja sobre la polilínea muestreada, con tolerancia en milímetros.
**Versión del ADR**: 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: distancias comparadas al cuadrado en enteros; derivados con `+ − × ÷` y `Sqrt`, redondeados con `GeoRound`; identificadores `long`.
- Prohibido: píxeles o `double` en la firma pública; `float` y trascendentes en `Simulation.Geometry`.
- Límite: —

## Criterios de aceptación
- [x] CA-GEO009-1: GIVEN un punto junto a un tramo THEN devuelve el punto del eje en `Mm2`, la longitud acumulada y la distancia al cuadrado. — `PointBesideAStretch_…`, `ProjectionBetweenMillimetres_…`, `LengthAlong_IsRoundedOnce_…`, `SampledArc_…`
- [x] CA-GEO009-2: empate entre dos tramos: gana el de menor identificador `long`; dentro de un tramo, la menor longitud acumulada (confirmado por el usuario, 2026-12-05: desempate dentro del tramo). — `TieBetweenStretches_…`, `TieWithinAStretch_…`
- [x] CA-GEO009-3: sin candidatos o más allá de la distancia máxima: «ninguno» (no excepción). — `NoCandidates_GivesNone`, `StretchBeyondTheMaximumDistance_GivesNone`
- [x] Determinismo: independiente del orden de los candidatos. — `Result_DoesNotDependOnTheOrderOfTheCandidates`
- [x] Rendimiento: lineal en los candidatos dados. — `EachCandidate_IsReadOnce` (una pasada, sin tiempo real)

## Notas de implementación
- El índice espacial que acota candidatos a escala queda fuera de esta historia (ADR-0015, aprobado el 2026-12-07): la función recibe la lista de candidatos.

## Fuera de alcance
- Imán en píxeles: Presentación.

## Archivos
- src/Simulation/Geometry/AxisQueries.cs
- tests/Simulation.Tests/Geometry/AxisQueriesTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Geometry/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): con solo las firmas, `dotnet test TheGrass.sln --filter "FullyQualifiedName~AxisQueriesTests"`: fallan los 26 casos, todos por `System.NotImplementedException` en `AxisQueries.ClosestPointOnAxis`. Por ejemplo:
- `PointBesideAStretch_…(x: 1000, z: -200, …)`: `System.NotImplementedException : The method or operation is not implemented.`
- `NegativeMaximumDistance_Throws`: `Expected: typeof(System.ArgumentOutOfRangeException) · Actual: typeof(System.NotImplementedException)`
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln`: 3215 de Simulation y 491 de Presentation en verde, 0 fallan; `dotnet build` sin warnings; `dotnet format --verify-no-changes` sin cambios. Commits: test `9c1a2e59` → feat `151aa039`. Sin refactor.

## Desviaciones
- /soak-test aplazado: no existe SimCli (decisión del usuario).
- Ruta de tests corregida: `Geometria/` → `Geometry/`.

## Decisiones fuera del diseño
- Decidido (2026-12-07): firma `AxisPoint? ClosestPointOnAxis(Mm2, ReadOnlySpan<AxisCandidate>, int maxDistanceMm)`; `null` es «ninguno». `AxisCandidate(long SegmentId, ReadOnlyMemory<Mm2> Polyline)`.
- Decidido (2026-12-07): la distancia máxima es inclusiva; negativa lanza `ArgumentOutOfRangeException`.
- Decidido (2026-12-07): un eje de menos de dos vértices lanza `ArgumentException` (como `ArcSampling`); un vértice repetido se admite.
- Decidido (2026-12-07): el máximo y los empates se deciden con el pie ya redondeado al milímetro (ADR-0016 D2): dos distancias geométricamente iguales pueden diferir por el redondeo y entonces gana la menor en enteros, no el menor identificador.
- Decidido (2026-12-07): la longitud acumulada es `int` en mm: se acumula sin redondear por cuerda y pasa una vez por `GeoRound`.

## Revisión de código
Fecha: 2026-12-07 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `AxisQueries.cs`, `AxisQueriesTests.cs`
1. `AxisCandidate` no dice que `Polyline` es el eje entero del tramo desde su primer vértice — Consecuencia: si el índice espacial pasa trozos de un tramo, los pilares reciben una longitud acumulada relativa al trozo — Propuesta: arreglar ahora (una línea de documentación)
2. La tercera clave de `IsBetter` (longitud entre candidatos con el mismo id) no tiene test propio; solo actúa si un id llega dos veces con ejes distintos, que no es una entrada válida — Consecuencia: ninguna — Propuesta: descartar
3. `EachCandidate_IsReadOnce` mide la linealidad por las lecturas del eje — Consecuencia: un refactor que lo lea dos veces romperá el test sin dejar de ser lineal — Propuesta: descartar

Resolución (usuario, 2026-12-07): la 1, resuelta en `01e3ab9f`; la 2 y la 3, descartadas.

## Dependencias
- Depende de: production/stories/geometria-compartida/historia-005-muestreo-de-arcos.md; production/stories/geometria-compartida/historia-002-predicados-exactos.md
- Desbloquea: imán (Presentación) y pilares (caminos)

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Aplazado: no existe SimCli.)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: no cambia lo visible.)
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-07 · **Criterios**: 5 de 5 · **Desviaciones**: /soak-test aplazado, no existe SimCli (decisión del usuario) · **Evidencias**: `tests/Simulation.Tests/Geometry/AxisQueriesTests.cs`; tras traer `main` y documentar `AxisCandidate`, build sin warnings, 3243 tests de Simulation y 491 de Presentation en verde y `dotnet format --verify-no-changes` sin cambios
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A
