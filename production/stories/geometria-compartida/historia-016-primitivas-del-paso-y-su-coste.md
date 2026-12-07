# Historia 016: Primitivas del paso y su coste en milisegundos

> **Épica**: geometria-compartida (`production/epics/geometria-compartida.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-geometria-016
> **Versión del manifiesto**: 2026-12-07e
> **Última actualización**: 2026-12-07

## Contexto
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (estado: aprobado), regla 8 y F1
**Pruebas**: criterio de validación 1 de ADR-0014
**Requisitos**: TR-cam-008, TR-cam-001 (vecindad y coste por sentido), TR-cam-010
**ADR**: ADR-0014 — Rutas, conectividad y desplazamiento (estado: aprobado), D1 y D2; ADR-0016 (estado: aprobado), D10; ADR-0004 (estado: aprobado)
**Resumen del ADR**: vecindad de 8 (2000 y 2828 mm); un muro en una cara corta el paso que la cruza y la diagonal exige libres las cuatro caras de la esquina; una diagonal junto a una celda ocupada sin muro se permite (G1); coste en ms enteros por sentido con la lentitud de la celda de destino y una tabla de Tobler construida con `DetMath.Exp`.
**Versión del ADR**: ADR-0014 2026-12-07 · ADR-0016 2026-12-02
**Ensamblado**: Simulation (`TheGrass.Simulation.Geometry` y `TheGrass.Simulation.Routing`)
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: coste del paso en enteros (ms de mundo); `tobler_inv` con `DetMath.Exp`.
- Prohibido: `float` y trascendentes en `Simulation.Geometry`; `System.Math` para funciones no exactas.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [x] CA-GEO016-1: GIVEN una celda THEN tiene 8 pasos en orden fijo, ortogonales de 2000 mm y diagonales de 2828 mm; GIVEN muros en caras al azar (semilla fija) THEN ningún paso ortogonal cruza una cara con muro y un paso diagonal existe si y solo si las cuatro caras que tocan la esquina están libres. — `StepGeometryTests`: `Directions_…`, `LengthMm_…`, `OrthogonalStep_…`, `DiagonalStep_…`, `OneWallAtTheCorner_…`
- [x] CA-GEO016-2: GIVEN una celda ocupada sin muro junto a una diagonal THEN las primitivas no cortan la diagonal (G1); la transitabilidad por muros es la misma en los dos sentidos. — `StepGeometryTests`: `WithoutWalls_EveryStepIsOpen` (la consulta solo ve muros), `Walls_CutTheSameStepsInBothDirectionsOfTravel`
- [x] CA-GEO016-3: la tabla de Tobler tiene 2.001 entradas (de −1000 a 1000 ‰); su mínimo está en −50 ‰, 0 ‰ vale el neutro y dos construcciones dan los mismos enteros; una pendiente fuera de rango lanza `ArgumentOutOfRangeException`. — `StepCostTests`: `Table_Has…`, `TwoBuilds_…`, `SlopeOutsideTheTable_Throws`
- [x] CA-GEO016-4: el coste es `L_mm × slowness[destino] × tobler_inv[pendiente] / v_base` en enteros con redondeo fijo: en llano, con lentitud neutra y `v_base` de 1 m/s, 2000 ms en ortogonal y 2828 ms en diagonal; subir y bajar la misma pendiente dan costes distintos; `v_base` o lentitud ≤ 0 lanzan `ArgumentOutOfRangeException`. — `StepCostTests`: `FlatNeutralStep…`, `ClimbingAndDescending…`, `Cost_Rounds…`, `CostHalfway…`, `NonPositive…`
- [x] Determinismo: vectores dorados de la tabla y de costes. — `Table_MatchesItsGoldenVectors`, `Table_MatchesItsGoldenChecksum`, `Cost_MatchesItsGoldenVectors` (calculados fuera del código probado)

## Notas de implementación
- Las caras con muro llegan por una consulta mínima definida aquí: la rejilla (ADR-0008) no tiene épica todavía.
- `v_base` llega como parámetro (de `data/` cuando exista colonos/transporte); los coeficientes 3,5 y 0,05 son constantes universales con comentario.
- Carpetas nuevas `src/Simulation/Routing/` (el espacio de nombres lo fija ADR-0014 D1) y `tests/Simulation.Tests/Routing/`: permiso del usuario (2026-12-07).
- Decidido (2026-12-07): `slowness` y `tobler_inv` en Q10; redondeo al más cercano una sola vez, al final del producto; `v_base` en mm/s (ADR-0014 fija Q10 solo para `slowness`).
- Decidido (2026-12-07): el coste del paso va en esta épica junto a las primitivas; el límite de pendiente, la ocupación, el agua y los tableros son de la épica de rutas.

## Decisiones propias (/dev-story)
- Orden de los 8 pasos: el del índice ascendente de la celda a la que llegan (NO, N, NE, O, E, SO, S, SE) — `StepDirection` en `StepGeometry.cs`.
- Consulta de muros: `IWallFaces.HasEastWall(x, z)` y `HasSouthWall(x, z)`; +X este y +Z sur (ADR-0008 D4).
- El lado de la celda (2000 mm) y la diagonal (2828 mm) son constantes privadas de `StepGeometry`: todavía no existe la rejilla.
- Empate de 0,5 ms: hacia arriba. La tabla redondea cada entrada al más cercano.
- `StepCost` recibe el sentido del paso (no una longitud libre) y devuelve `long`; el producto intermedio va en `Int128`.

## Desviaciones
- Soak aplazado: SimCli no existe todavía.
- Sin subagentes (encargo del usuario): tests, implementación y revisión en la misma sesión.
- La historia citaba `tests/Simulation.Tests/Geometria/`; la carpeta es `Geometry/`.

## Fuera de alcance
- Rejilla de rutas, conectividad, A*, caché, campos y cola (épica de rutas, sin crear).

## Archivos
- src/Simulation/Geometry/StepGeometry.cs
- src/Simulation/Routing/ToblerTable.cs
- src/Simulation/Routing/StepCost.cs
- tests/Simulation.Tests/Geometry/StepGeometryTests.cs
- tests/Simulation.Tests/Routing/StepCostTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~StepGeometryTests|FullyQualifiedName~StepCostTests"` con solo firmas:
```
StepGeometryTests.WithoutWalls_EveryStepIsOpen [FAIL]
  System.NotImplementedException : The method or operation is not implemented.
StepCostTests.SlopeOutsideTheTable_Throws(slopePermille: 1001) [FAIL]
  Expected: typeof(System.ArgumentOutOfRangeException)  Actual: typeof(System.NotImplementedException)
StepCostTests.NonPositiveBaseSpeed_Throws(baseSpeed: 0) [FAIL]  (el constructor vacío no lanza)
Con error! - Con error: 67, Superado: 0, Omitido: 0, Total: 67 - TheGrass.Simulation.Tests.dll
```
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` — 3044 (Simulation) y 442 (Presentation) pasan, 0 fallan · `dotnet build` 0 avisos · `dotnet format --verify-no-changes` OK. Commits: test `8ff66b2b` → feat `4b2ab00d`.

## Revisión de código
Fecha: 2026-12-07 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: StepGeometry.cs, ToblerTable.cs, StepCost.cs
1. `StepCost.Milliseconds` divide en `Int128` en cada paso — Consecuencia: cuando la búsqueda lo llame por arista, puede pesar en los picos de ms por paso (sin medir) — Propuesta: deuda (disparador: historia de la rejilla de rutas; con el tipo real de `slowness`, medir y pasar a `long`).
2. Una pendiente fuera de ±1000 ‰ lanza, y los dos sitios de un mismo camino no tienen límite de pendiente (ADR-0014 D2) — Consecuencia: excepción al calcular el coste de un tramo de más de 45° si nada lo impide antes — Propuesta: deuda (disparador: épica de rutas, al calcular la pendiente del paso).
3. La pendiente en ‰ a partir de las dos cotas (ADR-0016 D10) no está: ningún criterio la pide y su redondeo no está decidido — Consecuencia: la épica de rutas tiene que definirla — Propuesta: deuda (disparador: épica de rutas).
4. `IWallFaces` solo habla de muros y ADR-0014 D2 corta también con pared de roca — Consecuencia: si el adaptador de la rejilla no incluye la roca, las rutas la atraviesan — Propuesta: deuda (disparador: historia que implemente `IWallFaces`).
5. `CellSizeMm` queda privada en `StepGeometry` y ADR-0008 D1 quiere que el lado de la celda lo dé la rejilla — Consecuencia: dos copias de la constante cuando exista la rejilla — Propuesta: deuda (disparador: primera historia de la rejilla).


## Dependencias
- Depende de: production/stories/geometria-compartida/historia-001-puntos-en-milimetros-y-redondeo.md (Hecha)
- Desbloquea: rejilla de rutas (épica de rutas, sin crear)

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Aplazado: no existe SimCli.)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: nada visible.)
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-07 · **Criterios**: 5 de 5 (ninguno aplazado) · **Desviaciones**: soak aplazado porque no existe SimCli (decisión del usuario, 2026-12-07); las demás, en «Desviaciones» · **Evidencias**: `StepGeometryTests`, `StepCostTests`; 3044 tests de Simulation y 442 de Presentation, build sin avisos y formato correcto; sin soak ni capturas
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS (las cinco, en deuda: TD-138 a TD-142) · **Captura revisada por**: N/A

## Decisiones fuera del diseño
- Los 8 pasos van en orden de índice de celda: NO, N, NE, O, E, SO, S, SE (`StepGeometry.cs`) · se queda, 2026-12-07
- Un empate de 0,5 ms redondea hacia arriba (`StepCost.cs`) · se queda, 2026-12-07
- El coste recibe el sentido del paso, no una longitud (`StepCost.cs`) · se queda, 2026-12-07
- 2000 y 2828 mm son constantes de `StepGeometry`, justificadas en comentario como valor técnico interno, hasta que la rejilla fije el lado de celda (TD-142) · se queda, 2026-12-07
