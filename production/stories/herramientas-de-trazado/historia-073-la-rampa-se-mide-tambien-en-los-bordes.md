# Historia 073: La rampa de unión se mide también en los bordes del camino

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Implementada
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
- [x] CA-H073-1: el caso de la 072 (ladera de 15° de través, camino de 4 m, rampa de 8 m, eje al 21 %) → `NotBuildable` con `ramp_too_steep` (fallo inicial: construible). — `RoadPlanRampSlopeTests.TooSteep_APlatformTiltedAcross_IsReadOnItsEdgesToo` (`TooSteep` es lo que `RampFaultsOf` convierte en `ramp_too_steep` / `NotBuildable`; el paso a razón ya lo cubre `Evaluate_ARampSteeperThanTheType_IsNotBuildable`)
- [x] CA-H073-2: un plano cuyo eje y bordes están dentro del máximo no cambia; frontera exacta en los dos lados para el borde (misma tolerancia de 1 décima de mm por celda que el eje). — `TooSteep_TheLowEdgeOfATiltedPlatform_IsSteepOnlyOverTheLimit` (perfil 16 081: borde a 21 440 décimas en 8 m, pasa; 16 085: 21 444, se rechaza), `Evaluate_ARampWithinTheType_IsStillBuildable`
- [x] CA-H073-3: en plataforma sin inclinación transversal el resultado es el de la 072 (los bordes coinciden con el eje); las pasarelas siguen sin comprobarse. — `TooSteep_APlatformTiltedAlong_GivesWhatTheAxisAloneGave` (anchura 4 m igual que anchura 0 en 6 perfiles), `TooSteep_AStraightRamp_IsSteepOnlyOverTheLimit` (la frontera de la 072, ahora con 4 m de anchura); las pasarelas: `RampFaultsOf` no cambia su rama `IsFootbridge`
- [x] CA-H073-4: los textos y la clave de la razón no cambian; el test que recorre todas las razones sigue en verde. — sin cambios en `RoadPlanReasons.cs`, `PlanMarkModel.cs` ni `data/locale`; `PlanMarkModelTests` y `RoadToolInputReasonTextsTests` en verde en la batería rápida
- [x] CA-H073-5: hash del día 1 sin cambios (`b8dd4e089ab7259d` a las 12:00). — SimCli Release `--seed 1 --days 1`

## Archivos
Producción (recontados contra `main`: 2): `src/Simulation/Roads/RoadPlanRamps.cs` (muestras en el eje y en los dos bordes), `src/Simulation/Roads/RoadPlanEvaluator.cs` (`RampFaultsOf` pasa la anchura del tramo en `RampLimits`). `JunctionPlatform.cs` no hace falta: el nivel de un punto (`RoadPlanRamps.Over`) ya lee el plano de la plataforma en el punto que se le dé, así que basta desplazar la muestra hasta el borde. Tests: `tests/Simulation.Tests/Roads/RoadPlanRampSlopeTests.cs`.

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

**Verde final** (sobre `4670c308`): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~RoadPlanRampSlopeTests" -m:1` → 14 pasan. `--filter "FullyQualifiedName~Roads&Category!=Slow"` → 806 pasan. `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1` → Simulation 8 986 y Presentation 2 064 pasan, 0 fallan. Lentas de `Roads`: 3 pasan. Build sin warnings; `dotnet format --verify-no-changes` OK. SimCli Release `--seed 1 --days 1`: 12:00 `b8dd4e089ab7259d`, 24:00 `85298827815ebb70`. `tools/comprobar-premisas.ps1 -Rama sesion/r553-073`: sin hallazgos.

**Consecuencia en planos que antes se aceptaban**: `ramp_too_steep` rechaza ahora planos que en la 072 eran construibles: los cruces sobre plataforma inclinada de través cuya rampa tiene el eje dentro del máximo y un borde por encima (como mucho `inclinación × media anchura / rampa` más, unos 6,7 puntos con 4 m y 8 m). Ningún test del repositorio dependía de ello (batería rápida y lentas de `Roads` en verde sin tocar otros tests). Como el precio y las razones del plano entran en la huella de `BuildRoad` y `MoveNode` (`PlanEvaluation.Fingerprint`), una orden con una rampa así grabada antes de esta historia se rechazaría con `ResultChanged` y no se reproduciría igual. Comprobado de nuevo: no hay registros de órdenes con caminos en `tests/` ni en `data/` (ningún `build_road`/`move_node` en archivos de datos), y esta rama no añade ninguno. El hash del día 1 no cambia: SimCli no traza caminos.

## Decisiones propias
- La anchura llega en `RampLimits.WidthMm` (la del tramo, `RoadPlanSection.WidthMm`), no en cada pieza: todas las rampas de un tramo tienen su anchura. (`RoadPlanRamps.cs`, `RoadPlanEvaluator.cs`)
- Los bordes son los puntos a media anchura (`WidthMm / 2`, entero por defecto: con una anchura impar se pierde medio mm) del eje, en perpendicular a la cuerda en la que cae la muestra; en un vértice, la cuerda que llega a él. Una cuerda de largo nulo no tiene lado y se lee solo el eje. Cada línea (eje, borde izquierdo, borde derecho) se mide por su cuenta con las mismas muestras a lo largo (cada 2 m y los extremos), la misma décima de margen por celda y el mismo máximo (`max_slope_deg` o el límite del jugador). (`RoadPlanRamps.cs`, `IsSteeper`, `LinesOf`, `AxisStation.Beside`)
- Con anchura nula se lee solo el eje: es como la 072 y sirve al test que lo compara (CA-H073-3).
- La firma `RampLimits.WidthMm` y su paso desde `RoadPlanEvaluator.RampFaultsOf` van en el commit del test para que compile; el evaluador no cambia de comportamiento por ello hasta que `RoadPlanRamps` la usa (commit `feat`).

## Revisión de código
Autorrevisión de la sesión, tras el filtro sin modelo. Falta la revisión independiente previa, que reparte la principal.
- **Filtro**: `tools/comprobar-premisas.ps1 -Rama sesion/r553-073`, sin hallazgos. Batería rápida y lentas de `Roads`, en verde (Verde final).
- **Arquitectura y determinismo**: solo `Simulation/Roads`, sin Godot. Aritmética entera (`Int128`, `Exact.Rounded`); las líneas se recorren en un orden fijo (eje, +, −) y las rampas en el de `_pieces` (`SortedDictionary`).
- **Datos**: sin valores nuevos; la anchura es la del tramo y el máximo y el largo de la rampa siguen saliendo de `data/`.
- **Coste**: cada rampa pasa de 5 a 15 lecturas del nivel (tres líneas); despreciable frente al perfil. La cuerda se busca una sola vez por muestra (`StationAt`) y sirve a las tres líneas.
- **Menor, aceptado**: en una curva, el borde interior de una cuerda corta se lee sobre la perpendicular de esa cuerda y no sobre la bisectriz del vértice. No se ha medido en curvas; los tests son de tramos rectos. Con cuerdas cortas, la diferencia en el punto del borde debería ser pequeña frente a la celda de 2 m.
- Veredicto de la autorrevisión: sin defectos abiertos.

## Deuda (comprobar-deuda -Rama)
- EXACTA TD-494 (`RoadPlanRamps.cs`, «Lista (historia 072)»): la paga la 072; esta historia no la cambia.
- CARPETA (TD-465, 467, 481, 495, 498, 499, 502, 526 y 529): ninguna ve cumplido su disparador; no tocan las rampas. TD-481 (`PointAt` del perfil) no se toca: el `StationAt` de las rampas busca la cuerda solo dentro de la pieza de la rampa, como antes.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (basta el punto del día 1).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
