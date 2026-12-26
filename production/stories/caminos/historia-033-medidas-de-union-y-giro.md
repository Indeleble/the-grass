# Historia 033: La rampa de unión se mide por el borde, y el giro por su tipo

> **Épica**: caminos (congelada: solo defectos con test) · **Estado**: Hecha (2026-12-26) · **Capa**: Funcionalidad · **Tipo**: Lógica · **Estimación**: S
> **Origen**: tanda A10 de `triaje-deuda-y-errores-2026-12-24.md`. **Paga**: TD-530 (TD-532: historia 036)
> **Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), reglas 2 y 4 (F2) · **ADR**: ADR-0016 (aprobado), D2 y D3
> **Cambia la simulación**: sí (algún plano en curva cerrada pasa a no construible).

## Defectos comprobados en el código
- `Roads/RoadPlanRamps.cs:139-154` (`IsSteeper`) divide el desnivel de las líneas de borde por la distancia del eje (`pair.Second.At - pair.First.At`): en curva cerrada el borde interior es más corto y puede ser hasta 3 veces más empinado.
- `Roads/RoadPlanJunctions.cs:241-250` (`AddCurveCuts`) usa el radio mínimo más grande de todos los tipos (`MaxBy`). Latente: hoy todos son 3 m.

## Criterios de aceptación
- [x] CA-H033-1: una rampa de unión en curva de radio 3 m y camino de 4 m, cuyo borde interior pasa del límite aunque el eje no, no es construible. Hoy falla: se acepta (`RoadPlanRamps.cs:139-154`). — `JunctionMeasuresTests.TooSteep_ARampRoundATightCurve_IsMeasuredAlongItsInnerEdge`, `TooSteep_TheAxisOfTheSameCurve_IsNotSteep`
- [ ] CA-H033-2: con dos tipos de radio mínimo distinto, el corte del giro de cada uno usa el suyo (test con datos de prueba). Hoy falla (`RoadPlanJunctions.cs:241-250`).
- [x] CA-H033-3: los planos rectos de hoy no cambian. — `JunctionMeasuresTests.TooSteep_AStraightRampOfSeveralChords_IsAsBefore`, `RoadPlanRampSlopeTests`

## Archivos (2)
`Roads/RoadPlanRamps.cs`, `Roads/RoadPlanJunctions.cs`. La sección no llega con su tipo en `JunctionBranch`; se toma de las aristas (`_edges`). Si no cabe en los dos archivos, se para y se parte TD-532 aparte.

## Dependencias
Ninguna sin integrar que la bloquee. La 090 y la 079b tocan `RoadPlanJunctions.cs`: en serie, no en paralelo.

## Evidencias
**Fallo inicial** (`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~JunctionMeasuresTests" -m:1`): `TooSteep_ARampRoundATightCurve_IsMeasuredAlongItsInnerEdge` (giro 1 con 16000 y 8000; giro -1 con 16000): `Assert.Equal() Failure: Expected: [(1000, 9000)] Actual: []`. 3 fallan, 5 pasan.

Repetido al cerrar (2026-12-24), con `RoadPlanRamps.cs` de `e0f6daf8`: 4 fallan, 5 pasan (se suma `TooSteep_AnAxisThatTurnsBackOnItself_IsSteepAndDoesNotFail`); todos con `Expected: [(1000, 9000)] Actual: []`.

**Orden en el historial (incumplido):** la implementación (`caea4258`) se confirmó antes que el archivo de test (`e24e5faf`). El test falla sin ella, como se ve arriba, pero `comprobar-historia.ps1` exige un `test(...)` antes del primer `fix` y parará la integración. No se reescribe la historia de la rama.

**Verde final** (2026-12-24, sobre `6b598f1b`):
- `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~.Roads." -m:1`: 843 pasan, 1 omitido, 0 fallan.
- `dotnet format TheGrass.sln --verify-no-changes` sobre los dos archivos: limpio.
- `SimCli --seed 1 --days 1`: día 1 12:00 `85950f9b58720786`, 24:00 `6a4b46b6f363a794`, los de `main` (`caudal-r710-2026-12-23.md`). La partida de SimCli no construye caminos.
- Sin pasar: la solución entera (la pasa la principal al integrar) y el soak.

**Tras la revisión previa** (`previa-r758-mvp-caminos.md`, 2026-12-24; tests en `82fb41ff`, arreglo en `0722faf7`):
- Fallo inicial: `TooSteep_ARampOnALineBeforeAnArc…`, `…BeforeAGentleKink…` y `TooSteep_ACurveOnATiltedPlane…` (giros 1 y -1): `Assert.Empty() Failure: Collection was not empty`.
- Verde final: `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Simulation 9336 pasan y 1 omitido, Presentation 2385 pasan, 0 fallan. `dotnet format` de lo tocado, limpio.

## Alcance
- CA-H033-1 y CA-H033-3: hechos. TD-530 pagada en las rampas de unión.
- CA-H033-2 (TD-532): **pasa a la historia 036**; `PlanEdge` no lleva el tipo y habría que tocar `RoadPlanTopology.cs`.

## Revisión de código
Autorrevisión (2026-12-24); falta la independiente. Filtro sin modelo: `comprobar-premisas.ps1` sin hallazgos.
- Determinismo: `DetMath.Sqrt` y aritmética básica de `double`, redondeo a entero por cuerda; sin valores de diseño nuevos (`UmPerMm` es conversión de unidades).
- Simulation sin Godot; métodos cortos, 4 parámetros como máximo.
- Hallazgos 1 y 2 de la previa: arreglados en `Roads/RampEdges.cs` (nuevo). El trazo dice qué cuerda es línea: en ellas no se copia el giro de un arco, y el borde se lee con la dirección que gira de forma uniforme en cada cuerda. Entre dos líneas con quiebro suave se mantiene el inglete (acorta el borde interior `ancho/2 × tan(giro/2)` en cada una), porque el borde real lo tiene.
- El borde exterior se mide con la distancia del eje, que nunca es mayor que la suya.
- Veredicto: sin defectos serios ni medios conocidos.

## Decisiones del usuario para el cierre (2026-12-26)
- Excepción de TDD aceptada: el test (`e24e5faf`) entró después de la implementación (`caea4258`).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Verde en lo tocado; el orden, incumplido: ver «Evidencias».)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Pendiente: por tanda, en la principal.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit bc7a4362), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: sí del usuario 2026-12-26; precierre limpio; en la 033 acepta la excepción del orden de TDD
