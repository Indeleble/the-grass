# Historia 072: La rampa de unión respeta la pendiente máxima del tipo

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-24)
> **Rama**: sesion/r543-072
> **Capa**: Simulación + Presentación (razón nueva y su texto)
> **Tipo**: Lógica
> **Estimación**: S-M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-21

## Contexto
**Origen**: deuda TD-494 (caminos 010b-1), descartada de la 061 por la previa r528 (m3): necesita una razón de rechazo nueva con su texto en `data/locale/` y pasa de 5 archivos. La pendiente de la rampa de unión no se comprueba contra el máximo del tipo: en terreno muy curvo un plano construible puede tener una rampa demasiado empinada.
**Qué hace**: el evaluador rechaza el plano (razón nueva, p. ej. `ramp_slope`) si la rampa de una unión supera la pendiente máxima del tipo; el texto sale en inglés y español.
**Premisa a verificar (lección de la 060)**: un test con terreno muy curvo debe dar en `main` un plano construible con rampa que supera el máximo. Si no se da, se descarta con el motivo escrito. El máximo viene de `data/`, no del código.

## Criterios de aceptación
- [x] CA-H072-1: terreno muy curvo con rampa de unión sobre el máximo del tipo → `NotBuildable` con la razón nueva (fallo inicial: construible). — `RoadPlanRampSlopeTests.Evaluate_ARampSteeperThanTheType_IsNotBuildable`
- [x] CA-H072-2: una rampa dentro del máximo no cambia; frontera en los dos lados. — `Evaluate_ARampWithinTheType_IsStillBuildable`, `TooSteep_AStraightRamp_IsSteepOnlyOverTheLimit` (5 360 y 5 361 décimas por celda), `TooSteep_TheRampAtTheEndOfAPiece_IsAlongTheSection`
- [x] CA-H072-3: la razón nueva tiene clave en `ReasonKeys` y texto en `data/locale/en/tools.po` y `es/tools.po` (el test que recorre todas las razones contra `ReasonKeys` sigue en verde). — `PlanMarkModelTests.EveryReasonCodeOfTheEvaluator_HasItsOwnKey`, `RoadToolInputReasonTextsTests.EveryReasonCodeOfTheEvaluator_HasATextInEachLanguage`
- [x] CA-H072-4: hash del día 1 sin cambios (`b8dd4e089ab7259d` a las 12:00). — SimCli Release `--seed 1 --days 1`

## Archivos
Producción (recontados contra `main`: 5): `src/Simulation/Roads/RoadPlanRamps.cs`, `src/Simulation/Roads/RoadPlanReasons.cs`, `src/Simulation/Roads/RoadPlanEvaluator.cs`, `src/Simulation/Roads/TerrainFollowingProfile.cs` (`RoadPlanElevation.MaxRiseOf`, para no duplicar el máximo del tipo y el límite del jugador; reclamado al empezar la implementación), `src/Presentation/Tools/PlanMarkModel.cs` (`ReasonKeys`). Datos aparte: `data/locale/en/tools.po` y `data/locale/es/tools.po`. Tests: `tests/Simulation.Tests/Roads/RoadPlanRampSlopeTests.cs` (nuevo) y `FixedGradeProfileTests.cs`.

## Fuera de alcance
Cambiar el máximo de pendiente de cada tipo (es de `data/`, otra decisión).

## Dependencias
- Depende de: 061 integrada (mismo `RoadPlanRamps.cs`).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (basta el punto del día 1).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Premisa (comprobada en `main`, 0bfb6477)
Sonda con el evaluador real (`RoadPlanRampSlopeTests`, antes del cambio): cruce de dos tramos de 24 m que siguen el terreno, en un valle `h = k·d²` a lo largo de x, con el cruce en el fondo (plataforma llana). El máximo es el de `max_slope_deg` = 15 del camino de tierra (`data/logistics/roads/types.jsonc:11`, 267 950 ppm; `SessionRoadRules.cs:74` lo convierte).
- k = 11 ‰/m: el plano sale **Buildable** sin razones y la franja publicada sube 7 407 décimas de mm en la última celda (370 350 ppm). k = 10: 336 650 ppm. k = 8: 269 300 ppm. k = 6: 202 000 ppm (dentro).
- El suelo bajo los brazos no pasa de 26,4 % y los perfiles cumplen `slope_too_steep` (`TerrainFollowingProfile.cs:180-188`), que mide solo el perfil, sin la rampa. La rampa (`RoadPlanRamps.Over`) mezcla el plano de la plataforma con el perfil en `junction_ramp_m` y su pendiente es la del perfil más la diferencia entre ambos repartida en la rampa: puede pasar del máximo.
- **No se comprueba en otro sitio**: `SlopeCheck.TooSteep` (`World/Terraforming/SlopeCheck.cs:9-21`) mide si el suelo aguanta la superficie nueva (ángulo del sustrato), no el máximo del tipo de camino; `JunctionPlatform.IsTooSteep` (`JunctionPlatform.cs:15-18`) solo mira el plano de la plataforma.

## Evidencias
**Fallo inicial** (`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~RoadPlanRampSlopeTests" -m:1`), con la razón y `RoadPlanRamps.TooSteep` solo como firmas (devuelve vacío):
```
Evaluate_ARampSteeperThanTheType_IsNotBuildable [FAIL]
  Expected: NotBuildable
  Actual:   Buildable   (2 de 2 partes)
TooSteep_AStraightRamp_IsSteepOnlyOverTheLimit(profileTenthMm: 21444, steep: True) [FAIL]
  Expected: [(3000, 11000)]  Actual: []
TooSteep_TheRampAtTheEndOfAPiece_IsAlongTheSection [FAIL]
  Expected: [(9000, 17000)]  Actual: []
Con error: 3, Superado: 2
```
Los dos que ya pasan protegen lo que no debe cambiar (CA-H072-2: rampa dentro del máximo y la frontera exacta). CA-H072-3 (`dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~PlanMarkModelTests|FullyQualifiedName~RoadToolInputReasonTextsTests" -m:1`):
```
PlanMarkModelTests.EveryReasonCodeOfTheEvaluator_HasItsOwnKey(code: "ramp_too_steep") [FAIL]
  Expected: "tools.reason.ramp_too_steep"  Actual: "tools.reason.unknown"
RoadToolInputReasonTextsTests.EveryReasonCodeOfTheEvaluator_HasATextInEachLanguage(code: "ramp_too_steep") [FAIL]
  'tools.reason.ramp_too_steep' has no text
```

El test del evaluador se corrigió en el commit de implementación: exigía `NotBuildable` en las dos partes, pero el tramo a lo largo de z va por el fondo llano del valle y su rampa no sube. Ahora exige el rechazo en el tramo 0, con las rampas `(0, 8000)` y `(16000, 24000)`, y que el tramo 1 siga construible y sin razones.

**Verde final** (sobre `aab26f46`): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~Roads&Category!=Slow" -m:1` → 797 pasan. `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1` → Simulation 8941 y Presentation 2041 pasan, 0 fallan. Lentas de `Roads`, `Content`, `Session` y `SimCli` (ha cambiado `data/locale`): 441 pasan. Build sin warnings; `dotnet format --verify-no-changes` OK. SimCli Release `--seed 1 --days 1`: 12:00 `b8dd4e089ab7259d`, 24:00 `85298827815ebb70`.

**Consecuencia en planos que antes se aceptaban**: `ramp_too_steep` rechaza planos que antes salían construibles. Se ve en `FixedGradeProfileTests.PlatformOfFixedGrades_IsNotBoundByTheTerrainAdjustment`: en una ladera de 27°, la plataforma queda limitada a 15° y el tercer brazo, de rasante fija, subía con el suelo (25,5 % a lo largo de él frente al 13,4 % del plano). Su rampa llegaba a unos 43 % y ahora se rechaza, que es lo que pide TD-494. Al test se le escribe la altura del nodo final de ese brazo para que suba con el plano, y sigue probando lo suyo: que la plataforma de las rasantes fijas no está atada al ajuste del terreno. Como el precio y las razones del plano entran en la huella de `BuildRoad` y `MoveNode` (`PlanEvaluation.Fingerprint`), una orden con esa rampa grabada antes de la 072 se rechaza ahora con `ResultChanged` y no se reproduce igual. En el repositorio no hay registros de órdenes con caminos (comprobado en la 071; esta rama no añade ninguno). El hash del día 1 no cambia: SimCli no traza caminos.

## Decisiones propias
- Código `ramp_too_steep` (la ficha proponía `ramp_slope`), en paralelo con `slope_too_steep`. Parámetros: desde y hasta a lo largo del tramo, en mm, de la rampa entera, no solo del trozo empinado. (`RoadPlanReasons.cs`)
- La rampa se lee cada 2 m (`GridResolve.CellSizeMm`, la celda en la que se publica la franja) y en sus dos extremos, con un margen de 1 décima de mm por redondeo de los niveles, como `SlopeCheck` (`RoundingUnits`). La frontera exacta, por tanto, es el máximo más una décima por celda: 5 360 décimas en 2 m pasan y 5 361 se rechazan. (`RoadPlanRamps.cs`, `IsSteeper` y `SamplesOf`)
- El máximo es el del tipo (`max_slope_deg` de `data/logistics/roads/types.jsonc`), o el que fija el jugador si es menor, igual que para el perfil (`RoadPlanElevation.MaxRiseOf`).
- Una pasarela no lleva rampas y no se comprueba. (`RoadPlanEvaluator.cs`, `RampFaultsOf`)
- Textos: en «The ramp to the junction is too steep for this road», es «La rampa hasta el cruce tiene demasiada pendiente para este camino».
- **La rampa se mide solo en el eje** — **resuelta (2026-12-21)**: el usuario decidió medir también los bordes; lo hace la historia 073 (`historia-073-la-rampa-se-mide-tambien-en-los-bordes.md`), que invirtió el test de abajo (ahora `TooSteep_APlatformTiltedAcross_IsReadOnItsEdgesToo`). Texto original (hallazgo m1 de la previa r544): El perfil depende solo de la distancia, pero el plano de la plataforma no: en los bordes, la diferencia plano-perfil que reparte la rampa cambia en `inclinación transversal × media anchura`, y el borde puede ir hasta `inclinación × media anchura / rampa` más empinado que el eje. Caso: cruce en ladera de 15° con un ramal por la curva de nivel, camino de 4 m y rampa de 8 m: el borde sube 0,536 m más que el eje, +6,7 puntos; un eje al 21 % pasa y el borde bajo llega al 27,7 % (> 26,8 %). Lo que puede fallar: un borde de la rampa algo más empinado que el tipo, solo con plataforma inclinada de través y como mucho esos puntos (con `junction_ramp_m` y anchuras actuales). Medir los bordes exige pasar la anchura y la normal de cada pieza hasta `RoadPlanRamps` (más que unas líneas). Lo fija `RoadPlanRampSlopeTests.TooSteep_APlatformTiltedAcross_IsReadOnTheAxisOnly` (eje al 21 % en esa ladera: construible); si el usuario elige medir los bordes, ese test se invierte primero.

## Para la principal
- **Glosario** (`docs/20-arquitectura/glosario-de-identificadores.md`, «Motivos, avisos y notas», l. 201-210; hallazgo m2 de la previa r544): fila propuesta `rampa_union` | `ramp_too_steep` | T — motivo del evaluador de planos: la rampa entre la plataforma de un cruce y el perfil del tramo supera la pendiente máxima del tipo (o el límite del jugador); parámetros: desde y hasta a lo largo del tramo, en mm. Clave de texto `tools.reason.ramp_too_steep`; en: «The ramp to the junction is too steep for this road»; es: «La rampa hasta el cruce tiene demasiada pendiente para este camino».
- La especificación de herramientas de trazado no lista los códigos de motivo uno a uno, así que no hace falta `/propagate-design-change`; basta la fila del glosario.

## Revisión de código
Autorrevisión de la sesión, tras el filtro sin modelo. Falta la revisión independiente previa, que reparte la principal.
- **Filtro**: `tools/comprobar-premisas.ps1 -Rama sesion/r543-072`, sin hallazgos. Batería rápida y lentas de lo tocado, en verde (Verde final).
- **Arquitectura y determinismo**: solo `Simulation/Roads` y la clave en `Presentation/Tools`, sin Godot. Aritmética entera (`Int128`, `Exact.Rounded`), sin colecciones sin orden; las rampas se recorren en el orden de `_pieces` (`SortedDictionary`).
- **Datos**: el máximo y el largo de la rampa salen de `data/` (`max_slope_deg`, `junction_ramp_m`). `RoundingUnits` y `PartsPerMillion` son valores técnicos, comentados.
- **Coste**: cada rampa son como mucho 5 muestras (8 m cada 2 m) y cada muestra recorre las piezas de su tramo (`Over`). `PointAt` busca la cuerda en orden, como el del perfil (TD-481), pero solo dentro de la pieza de la rampa. Es despreciable frente al perfil.
- **Menor, aceptado**: `RoadPlanEvaluator.cs` pasa de 378 a 390 líneas, ya por encima de las 300 (TD-497, abierta, con su historia). No se parte aquí porque excede el alcance.
- **Menor, aceptado**: `TooSteep` vuelve a montar la función de nivel (`Over`) que `SurfaceOf` también monta. Son dos llamadas por evaluación y reutilizarla exigiría guardar estado en `RoadPlanChecks`.
- Veredicto de la autorrevisión: sin defectos abiertos.

## Deuda (comprobar-deuda -Rama)
- EXACTA TD-494: la paga esta historia. Propuesta: cerrarla cuando la 072 pase a Hecha.
- EXACTA TD-481 (`TerrainFollowingProfile.cs`, rendimiento, «Medir»): no se paga aquí. Pide medir antes y tiene destino (`caminos/historia-010`); esta rama solo añade `MaxRiseOf` y no toca `PointAt` ni el perfil.
- EXACTA TD-493 (`RoadPlanEvaluator.cs`, en espera de decisión): no la toca este cambio.
- CARPETA (TD-465, 467, 495, 498, 499, 502, 526 y 529): ninguna ve cumplido su disparador; no tocan las rampas.

## Notas de cierre
**Cerrada**: 2026-12-24 (cierre en lote) · **Evidencias**: 2026-12-24-bateria.md (commit 61e283c5), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: usuario, 2026-12-24: cierra las de logica y datos con las decisiones de las sesiones tal como estan; acepta cerrar con hallazgos abiertos de la epica que no afectan a estas historias
