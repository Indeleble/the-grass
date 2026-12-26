# Historia 079b-5: El trozo que sale de una unión no se reutiliza

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Implementada
> **Rama**: sesion/r863-herr-079
> **Capa**: Núcleo (topología del plano)
> **Tipo**: Lógica
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-26

## Contexto
**Origen**: hallazgo M1 de `production/informes/revisiones/previa-r820-079b.md` (CA-H079b-3 a 2 y 2,6 m).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 11, «Uniones especiales»: se reutiliza «un trazo que va **a lo largo** de un camino existente, con su eje a menos de `separacion_nodos_min_m`». **Requisitos**: TR-trazado-012
**ADR**: ADR-0016 (aprobado), D8
**Ensamblado**: Simulation · **APIs de Godot**: ninguna

**Escenario.** Un trazo cruza en X a 35° un camino construido R y tiene un nodo de curva N a 2 m de X. El trozo X→N queda entero a menos de `s` (2 m) del eje de R: N dista 2 m · sen 35° ≈ 1,15 m. `FindReused` (`RoadPlanTopology.cs`) solo mira la distancia, lo toma por un trozo de R y no lo construye, así que N→M queda sin unir al cruce. Hoy se ve entre 2,7 m, donde N deja de tocar R, y unos 3,5 m. Por debajo lo tapa la «Unión de extremos», que mueve N hasta que llegue CA-H079-7b.

**Decisión** `[PREGUNTA: aplicada la recomendada]`: un trozo que sale de una unión con ese camino con un ángulo permitido no va a lo largo de él y no se reutiliza. Es el criterio de CA-H075-0, adelantado para trozos enteros.

## Criterios de aceptación
`s` y los ángulos se leen de `data/`. Camino R de 1,5 m; trazo de `CurveNodeBesideACrossingTests` (`Trace`).
- [x] CA-H079b5-1 (`ShortPieceThatLeavesAJunctionOnABuiltRoad_IsBuiltAndNotReused`, `ShortPieceThatLeavesANodeOfABuiltRoad_IsNotReused`): a 35°, con N a 2,7 y a 3 m de X → Construible, sin `reused_road`. Al construirlo, X tiene 4 ramas y N está en la red.
- [x] CA-H079b5-2 (el mismo test, `tee` y `drawnBackwards`): lo mismo con una T que nace en R en X (3 ramas), y con el trazo escrito al revés.
- [x] CA-H079b5-3 (guarda; `PieceAlongABuiltRoad_IsStillReused`, `BowWithBothEndsOnABuiltRoad_IsStillReused`): un trozo paralelo a R a menos de `s`, con sus dos extremos en R o sin unión con R, se reutiliza como hoy.
- [x] CA-H079b5-4 (frontera; `ShortPieceThatLeavesAtTheLeastAngle_IsNotReused`): con el ángulo mínimo de unión exacto no se reutiliza; por debajo de él, la clase y los motivos son los de hoy.
- [ ] CA-H079b5-5: `NodeOfACurveTwoMetresAlongABuiltRoad_IsBuilt` (N a 2 m) y el mismo caso a 2,6 m pasan sin `Skip`. Necesita también CA-H079-7b: lo cierra la segunda de las dos historias que se haga: **queda para la 079** (CA-H079-7d).

## Archivos (2)
- `src/Simulation/Roads/RoadPlanTopology.cs` (`RoadPlanGraph.FindReused`)
- `src/Simulation/Roads/RoadPlanEvaluator.cs` (`Shares` pasa de `private` a `internal`, para no copiarla)

Tests: `tests/Simulation.Tests/Roads/CurveNodeBesideACrossingTests.cs`.

## Fuera de alcance
Partir el trazo donde se aparta del camino: historia 075, que después amplía esta regla a los tramos parciales.

## Dependencias
- Depende de: 079b integrada.
- Va antes que la 079 o a la vez: es la 079 la que empieza a mandar estos trozos.

## Qué cambia en el hash, la huella y el soak
La clase y el coste de los planos con un trozo corto que sale de un cruce. El guardado no cambia.

## Evidencias
**Exigido**: test xUnit antes que la implementación, con la aserción que falla.
**Fallo inicial**: `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~CurveNodeBesideACrossingTests&FullyQualifiedName~Reused"`: 10 fallan y 4 pasan (las guardas de CA-3 y el caso por debajo del ángulo mínimo).
```
ShortPieceThatLeavesAJunctionOnABuiltRoad_IsBuiltAndNotReused (8 casos), ShortPieceThatLeavesANodeOfABuiltRoad_IsNotReused
  Assert.DoesNotContain() Failure: Item found in set · Set: ["reused_road"]
ShortPieceThatLeavesAtTheLeastAngle_IsNotReused(0, False)
  Expected: False · Actual: True
```
**Verde final** (2026-12-26): los 14 casos nuevos pasan. Rápidas de `TheGrass.sln`: 12.691 pasan (10.164 de Simulation y 2.527 de Presentation), 0 fallan, 5 omitidas (4 esperan a la 079). Lentas de `Roads`: 24 pasan. Build sin warnings, `dotnet format` limpio en lo tocado, `comprobar-premisas.ps1` sin hallazgos. SimCli Release, semilla 1, día 1 12:00: `1622e6deff71784a`, el de `baseline-s1-d10.json`; sin cambios (el `85950f9b58720786` de `sesiones.md` es anterior a esa línea base).

## Revisión de código
Fecha: 2026-12-26 · Veredicto: APPROVED (autorrevisión; falta la independiente) · Archivos: `RoadPlanTopology.cs`, `RoadPlanEvaluator.cs`
- El ángulo se lee como en las uniones (`AxisBranch`, `JunctionLimits.CheckAngles`), así que la frontera es la misma que la de `junction_angle`, con su tolerancia de 1 mm. Sin valores nuevos ni iteración sin orden.
- Decisión propia: con los **dos** extremos en el camino se reutiliza como hoy, aunque salga con un ángulo ancho (CA-H079b5-3).
- Deuda: EXACTA TD-467 (historia 075) y TD-497 (historia 090), ambas ya `Lista` o con historia y de esfuerzo M. Ningún disparador de las de CARPETA se cumple con este cambio.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
