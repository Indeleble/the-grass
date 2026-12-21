# Historia 073: La rampa de unión se mide también en los bordes del camino

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: En curso
> **Rama**: sesion/r553-073
> **Capa**: Simulación (evaluador del plano)
> **Tipo**: Lógica
> **Estimación**: S-M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-21

## Contexto
**Origen**: decisión del usuario del 2026-12-21 sobre la `[PREGUNTA]` de la historia 072 («La rampa se mide solo en el eje»; hallazgo m1 de la previa r544): medir también los bordes. Hoy `ramp_too_steep` lee la pendiente de la rampa de unión solo en el eje (`RoadPlanRamps.cs`: `IsSteeper`, `SamplesOf`, `PointAt`). Con la plataforma inclinada de través, el borde puede subir hasta `inclinación × media anchura / rampa` más que el eje: en una ladera de 15°, camino de 4 m y rampa de 8 m, un eje al 21 % pasa y el borde bajo llega al 27,7 % (máximo del tipo 26,8 %).
**Qué hace**: el evaluador rechaza con `ramp_too_steep` también la rampa cuyo borde izquierdo o derecho supera el máximo del tipo (o el límite del jugador si es menor), no solo la de eje.
**Premisa a verificar (lección de la 060)**: `RoadPlanRampSlopeTests.TooSteep_APlatformTiltedAcross_IsReadOnTheAxisOnly` fija hoy que ese caso es construible; la historia empieza invirtiendo ese test (debe fallar en `main`). Si el borde ya se midiera por otra vía, se descarta con el motivo escrito.

## Criterios de aceptación
- [ ] CA-H073-1: el caso de la 072 (ladera de 15° de través, camino de 4 m, rampa de 8 m, eje al 21 %) → `NotBuildable` con `ramp_too_steep` (fallo inicial: construible).
- [ ] CA-H073-2: un plano cuyo eje y bordes están dentro del máximo no cambia; frontera exacta en los dos lados para el borde (misma tolerancia de 1 décima de mm por celda que el eje).
- [ ] CA-H073-3: en plataforma sin inclinación transversal el resultado es el de la 072 (los bordes coinciden con el eje); las pasarelas siguen sin comprobarse.
- [ ] CA-H073-4: los textos y la clave de la razón no cambian; el test que recorre todas las razones sigue en verde.
- [ ] CA-H073-5: hash del día 1 sin cambios (`b8dd4e089ab7259d` a las 12:00).

## Archivos
Producción (estimados, por recontar contra `main` al empezar; ≤ 5, si salen más se parte): `src/Simulation/Roads/RoadPlanRamps.cs` (muestras en los bordes: lleva la anchura de la pieza y el desfase transversal), `src/Simulation/Roads/RoadPlanEvaluator.cs` (`RampFaultsOf` pasa la anchura) y, si hace falta la normal de la plataforma, el archivo que la expone (`JunctionPlatform.cs`). Tests: `tests/Simulation.Tests/Roads/RoadPlanRampSlopeTests.cs`.

## Fuera de alcance
Cambiar el máximo de pendiente de cada tipo (es de `data/`); medir otras razones en los bordes.

## Dependencias
- Depende de: 072 integrada (mismo `RoadPlanRamps.cs`). Las razones y el precio del plano entran en la huella de `BuildRoad` y `MoveNode`: lo dirá la ficha como en la 072.

## Evidencias
**Fallo inicial** (`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~RoadPlanRampSlopeTests" -m:1`, en `main` 3ed6dde1 con `RampLimits.WidthMm` solo como firma: el evaluador la pasa y `RoadPlanRamps` no la usa). La premisa se cumple: el borde no se mide por otra vía.
```
TooSteep_APlatformTiltedAcross_IsReadOnItsEdgesToo [FAIL]
  Assert.Equal() Failure: Collections differ
  Expected: [Tuple (3000, 11000)]  Actual: []
TooSteep_TheLowEdgeOfATiltedPlatform_IsSteepOnlyOverTheLimit(profileTenthMm: 16085, steep: True) [FAIL]
  Expected: [Tuple (3000, 11000)]  Actual: []
Con error: 2, Superado: 12, Total: 14
```
Los que ya pasan protegen lo que no debe cambiar: la frontera del borde por debajo (16 081), la de la 072 con plataforma llana y `TooSteep_APlatformTiltedAlong_GivesWhatTheAxisAloneGave` (anchura 4 m igual que anchura 0 con plataforma inclinada solo a lo largo, CA-H073-3).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (basta el punto del día 1).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
