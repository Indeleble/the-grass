# Historia 033: La rampa de unión se mide por el borde, y el giro por su tipo

> **Épica**: caminos (congelada: solo defectos con test) · **Estado**: Implementada · **Capa**: Funcionalidad · **Tipo**: Lógica · **Estimación**: S
> **Origen**: tanda A10 de `triaje-deuda-y-errores-2026-12-24.md`. **Paga**: TD-530, TD-532
> **Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), reglas 2 y 4 (F2) · **ADR**: ADR-0016 (aprobado), D2 y D3
> **Cambia la simulación**: sí (algún plano en curva cerrada pasa a no construible).

## Defectos comprobados en el código
- `Roads/RoadPlanRamps.cs:139-154` (`IsSteeper`) divide el desnivel de las líneas de borde por la distancia del eje (`pair.Second.At - pair.First.At`): en curva cerrada el borde interior es más corto y puede ser hasta 3 veces más empinado.
- `Roads/RoadPlanJunctions.cs:241-250` (`AddCurveCuts`) usa el radio mínimo más grande de todos los tipos (`MaxBy`). Latente: hoy todos son 3 m.

## Criterios de aceptación
- [ ] CA-H033-1: una rampa de unión en curva de radio 3 m y camino de 4 m, cuyo borde interior pasa del límite aunque el eje no, no es construible. Hoy falla: se acepta (`RoadPlanRamps.cs:139-154`).
- [ ] CA-H033-2: con dos tipos de radio mínimo distinto, el corte del giro de cada uno usa el suyo (test con datos de prueba). Hoy falla (`RoadPlanJunctions.cs:241-250`).
- [ ] CA-H033-3: los planos rectos de hoy no cambian.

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

## Alcance
- CA-H033-1 y CA-H033-3: hechos. TD-530 pagada en las rampas de unión.
- CA-H033-2 (TD-532): **pasa a la historia 036**; `PlanEdge` no lleva el tipo y habría que tocar `RoadPlanTopology.cs`.

## Revisión de código
Autorrevisión (2026-12-24); falta la independiente. Filtro sin modelo: `comprobar-premisas.ps1` sin hallazgos.
- Determinismo: `DetMath.Sqrt` y aritmética básica de `double`, redondeo a entero por cuerda; sin valores de diseño nuevos (`UmPerMm` es conversión de unidades).
- Simulation sin Godot; métodos cortos, 4 parámetros como máximo.
- Límite conocido (menor): el extremo de un eje toma el giro de su vértice vecino (`RoadPlanRamps.cs:179-182`). Si esa cuerda es recta y no parte de un arco, su borde interior se mide hasta `ancho/2 × tan(giro/2)` más corto de lo que es: yerra hacia rechazar. El eje solo no dice si el arco sigue; no se corrige aquí.
- El borde exterior se mide con la distancia del eje, que nunca es mayor que la suya.
- Veredicto: sin defectos serios ni medios conocidos.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Verde en lo tocado; el orden, incumplido: ver «Evidencias».)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Pendiente: por tanda, en la principal.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
