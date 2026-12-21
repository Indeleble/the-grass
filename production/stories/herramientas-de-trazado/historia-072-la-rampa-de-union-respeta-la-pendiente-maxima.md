# Historia 072: La rampa de unión respeta la pendiente máxima del tipo

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: En curso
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
- [ ] CA-H072-1: terreno muy curvo con rampa de unión sobre el máximo del tipo → `NotBuildable` con la razón nueva (fallo inicial: construible).
- [ ] CA-H072-2: una rampa dentro del máximo no cambia; frontera en los dos lados.
- [ ] CA-H072-3: la razón nueva tiene clave en `ReasonKeys` y texto en `data/locale/en/tools.po` y `es/tools.po` (el test que recorre todas las razones contra `ReasonKeys` sigue en verde).
- [ ] CA-H072-4: hash del día 1 sin cambios (`b8dd4e089ab7259d` a las 12:00).

## Archivos
Producción (a recontar contra `main`, ≤ 5): `src/Simulation/Roads/RoadPlanRamps.cs`, `src/Simulation/Roads/RoadPlanReasons.cs`, `src/Simulation/Roads/RoadPlanEvaluator.cs`, `src/Presentation/Tools/PlanMarkModel.cs` (`ReasonKeys`). Datos aparte: `data/locale/en/tools.po` y `data/locale/es/tools.po`.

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
