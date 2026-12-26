# Historia 079b-5: El trozo que sale de una unión no se reutiliza

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: En curso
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
- [ ] CA-H079b5-1: a 35°, con N a 2,7 y a 3 m de X → Construible, sin `reused_road`. Al construirlo, X tiene 4 ramas y N está en la red.
- [ ] CA-H079b5-2: lo mismo con una T que nace en R en X (3 ramas), y con el trazo escrito al revés.
- [ ] CA-H079b5-3 (guarda): un trozo paralelo a R a menos de `s`, con sus dos extremos en R o sin unión con R, se reutiliza como hoy.
- [ ] CA-H079b5-4 (frontera): con el ángulo mínimo de unión exacto no se reutiliza; por debajo de él, la clase y los motivos son los de hoy.
- [ ] CA-H079b5-5: `NodeOfACurveTwoMetresAlongABuiltRoad_IsBuilt` (N a 2 m) y el mismo caso a 2,6 m pasan sin `Skip`. Necesita también CA-H079-7b: lo cierra la segunda de las dos historias que se haga.

## Archivos (1)
- `src/Simulation/Roads/RoadPlanTopology.cs` (`RoadPlanGraph.FindReused`)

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
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
