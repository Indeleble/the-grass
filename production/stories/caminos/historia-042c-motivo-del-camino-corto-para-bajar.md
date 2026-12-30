# Historia 042c: Un camino demasiado corto para bajar de la pasarela lo dice

> **Épica**: pasarelas (`production/epics/pasarelas.md`) · **MVP**: sí
> **Estado**: En curso
> **Rama**: sesion/r1181-camino-corto
> **Capa**: Funcionalidad · **Tipo**: Lógica · **Estimación**: S · **Cambia la simulación**: sí (solo el motivo)
> **Versión del manifiesto**: 2026-12-12b · **Última actualización**: 2026-12-30
> **Especificación**: `logistica/caminos` (aprobada), reglas 5 y 9; `interfaz/herramientas-de-trazado` (aprobada), regla 3 · **ADR**: ADR-0016 D8, ADR-0026, ADR-0027 (aprobados)

## Criterios de aceptación
- [ ] CA-H042c-1: un camino de 3 m desde un extremo a 1,00 m, en llano, no es construible con `access_too_short`, y no lleva además `slope_too_steep`.
- [ ] CA-H042c-2: sus dos parámetros son los milímetros que tiene y los que necesita, redondeados hacia arriba (3 000 y 3 733, ± 1).
- [ ] CA-H042c-3: si el camino no puede tocar el suelo en su recorrido porque el terreno baja tanto como la rampa, sale el mismo motivo y el segundo parámetro es 0.
- [ ] CA-H042c-4: el motivo tiene texto propio en los dos idiomas: «El camino es corto para bajar de la pasarela al suelo: alárgalo» / «The road is too short to come down from the footbridge: make it longer».
- [ ] CA-H042c-5: vista previa y orden dan el mismo motivo y la misma huella.

## Fallo esperado
CA-H042c-1: `Assert.Contains() Failure: Filter not matched`, con `slope_too_steep` en la colección. En Presentation, `EveryReasonCodeOfTheEvaluator_HasItsOwnKey(access_too_short)`: se obtiene `tools.reason.unknown`.

## Archivos (5 de producción)
`src/Simulation/Roads/RoadPlanReasons.cs`, `src/Simulation/Roads/RoadPlanElevation.cs` (nace en la 042), `src/Presentation/Tools/PlanMarkBuilder.cs`, `data/locale/en/tools.po`, `data/locale/es/tools.po`.

## Dependencias
042.

## Evidencias
**Fallo inicial** (con solo la constante `AccessTooShort`):
- `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~FootbridgeAccessTests"`: 9 fallan, 235 pasan.
  `Road_ThatEndsBeforeTheGround_IsNotBuildable`: `Assert.Contains() Failure: Item not found in collection`,
  `["joined_node", "slope_too_steep"]`, no está `"access_too_short"`; en `FootbridgeAccessTests.TooShort.cs`,
  `Assert.DoesNotContain() Failure: Item found in collection`, `"slope_too_steep"`.
- `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~PlanMark|FullyQualifiedName~ReasonTexts"`:
  4 fallan. `EveryReasonCodeOfTheEvaluator_HasItsOwnKey(access_too_short)`: `Expected:
  "tools.reason.access_too_short"`, `Actual: "tools.reason.unknown"`.

**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
