# Historia 042c: Un camino demasiado corto para bajar de la pasarela lo dice

> **Épica**: pasarelas (`production/epics/pasarelas.md`) · **MVP**: sí
> **Estado**: Hecha (2027-01-02)
> **Rama**: sesion/r1181-camino-corto
> **Capa**: Funcionalidad · **Tipo**: Lógica · **Estimación**: S · **Cambia la simulación**: sí (solo el motivo)
> **Versión del manifiesto**: 2026-12-12b · **Última actualización**: 2026-12-30
> **Especificación**: `logistica/caminos` (aprobada), reglas 5 y 9; `interfaz/herramientas-de-trazado` (aprobada), regla 3 · **ADR**: ADR-0016 D8, ADR-0026, ADR-0027 (aprobados)

## Criterios de aceptación
- [x] CA-H042c-1: un camino de 3 m desde un extremo a 1,00 m, en llano, no es construible con `access_too_short`, y no lleva además `slope_too_steep`. *(Road_TooShortToComeDown_SaysSoAndHowLongItHasToBe)*
- [x] CA-H042c-2: sus dos parámetros son los milímetros que tiene y los que necesita, redondeados hacia arriba (3 000 y 3 733, ± 1). *(el anterior y Road_TooShortOverFallingGround_NeedsTheLengthThatGroundAsksFor)*
- [x] CA-H042c-3: si el camino no puede tocar el suelo en su recorrido porque el terreno baja tanto como la rampa, sale el mismo motivo y el segundo parámetro es 0. *(Road_OverGroundThatFallsAsFastAsTheRamp_NeedsNoLengthThatWouldDo)*
- [x] CA-H042c-4: el motivo tiene texto propio en los dos idiomas: «El camino es corto para bajar de la pasarela al suelo: alárgalo» / «The road is too short to come down from the footbridge: make it longer». Cuando el segundo parámetro es 0 (ninguna longitud serviría), el texto es otro: «El terreno baja demasiado deprisa: por aquí el camino no llega al suelo» / «The ground falls away too fast: the road cannot reach it this way» (`tools.reason.access_off_ground`). [PREGUNTA: aplicada la recomendada: estos dos textos, que hablan de bajar, también cuando la rampa sube.] *(TheShortAccess_HasItsTexts, TheShortAccess_AsksForALongerRoad_OnlyIfALengthWouldDo)*
- [x] CA-H042c-5: vista previa y orden dan el mismo motivo y la misma huella. *(Order_OfARoadTooShort_HasTheReasonAndTheFingerprintOfThePreview)*

## Fallo esperado
CA-H042c-1: `Assert.Contains() Failure: Filter not matched`, con `slope_too_steep` en la colección. En Presentation, `EveryReasonCodeOfTheEvaluator_HasItsOwnKey(access_too_short)`: se obtiene `tools.reason.unknown`.

## Archivos (6 de producción)
`src/Simulation/Roads/RoadPlanReasons.cs`, `src/Simulation/Roads/RoadPlanElevation.cs` (nace en la 042), `src/Simulation/Roads/ShortAccess.cs` (nuevo, por la revisión), `src/Presentation/Tools/PlanMarkBuilder.cs`, `data/locale/en/tools.po`, `data/locale/es/tools.po`.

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

**Verde final** (2026-12-30):
- Build sin warnings; `dotnet format --verify-no-changes` sin cambios.
- Rápidas (`Category!=Slow`): Presentation 3805 pasan; Simulation 11966 pasan, 1 omitida; 0 fallan.
- Lentas en Release: `Roads` 159 pasan; `Session` y `SimCli` 69 pasan.
- `FootbridgeAccessTests` tras quitar el último `using`: 244 pasan.
- SimCli `--seed 1 --days 1` (Release, 8 hilos): día 1 12:00 `53c88b320adbd892`, el de referencia; 24:00
  `0c6d60f624eafa2c`. Sin soak: el hash de referencia no cambia.

**Arreglos de la revisión** (`previa-r1181-camino-corto.md`, 2026-12-30):
- Fallo inicial: `Assert.DoesNotContain() Failure: Item found in collection`, `["joined_node", "access_too_short"]`, en
  talud (4 casos), rampa que sube y desnivel (2), tramo que sigue (2) y T o cruce del plano (4); y la propiedad del
  «necesita», `Filter matched in collection`, `(-10000, -40000, 3250, 2371)`. 13 casos en total.
- Verde: sobre `0f8dc3da9`, rápidas: Presentation 3805 y Simulation 11979 pasan, 1 omitida; lentas de `Roads` en
  Release: 162 pasan; SimCli `--seed 1 --days 1`: `53c88b320adbd892` a las 12:00 y `0c6d60f624eafa2c` a las 24:00, sin
  cambios. Las lentas de `Session` y `SimCli` no se han repetido tras los arreglos.

**Hallazgo 4 de la revisión** (texto propio con «necesita» 0; vía corta):
- Fallo inicial: `Assert.Equal() Failure: Strings differ`, `Expected: "tools.reason.access_off_ground"`,
  `Actual: "tools.reason.access_too_short"`; y el texto de la clave nueva, `Actual: null` en los dos idiomas.
- Verde: `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~PlanMark|FullyQualifiedName~ReasonTexts" -m:1`.
  La simulación y el hash no cambian.

**Decisiones propias** (marcadas en el código con `[PREGUNTA: aplicada la recomendada]`):
1. El «necesita» supone que, pasado el extremo, el suelo sigue en línea recta como del tablero al extremo dibujado.
2. Solo da `access_too_short` el camino de un solo extremo en pasarela cuyos demás puntos no imponen altura ni son de
   otro tramo del mismo plano. El que acaba en un nodo, cruza un camino (de la red o del plano) antes de llegar al
   suelo, o sigue en otro tramo del plano, queda con `slope_too_steep`; igual entre dos pasarelas.
3. Un «necesita» que no quepa en un parámetro (suelo casi tan empinado como la rampa) se recorta a `int.MaxValue`.

## Revisión de código
Repaso de la propia sesión sobre el diff (no sustituye a la revisión independiente), hasta `144d82da6`.
- Sin defectos conocidos. Premisas sin hallazgos; deuda afectada solo de CARPETA, sin disparador cumplido.
- Hallazgo 1 (talud): el motivo solo sale si el último paso va hacia el mismo lado que la rampa, medido en el perfil.
  Vale también para la rampa que sube y se encuentra un desnivel. Propiedad: el «necesita» es 0 o mayor que la longitud.
- Hallazgo 2 (tramos del plano): un punto compartido con otro tramo, o repetido en el mismo, no deja libre el extremo.
  Se aplica también a los cruces intermedios.
- Hallazgo 3: `ShortAccess.cs` sale de `RoadPlanElevation.cs` (de 361 a 322 líneas) en un `refactor` previo.
- CA-H042c-5: la orden solo devuelve `NotBuildable`; que no devuelva `PlanChanged` prueba la misma huella, y el
  motivo sale del mismo evaluador.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2027-01-02 (cierre en lote) · **Evidencias**: 2027-01-02-bateria-b.md (commit 31b8430a8), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Captura de caminos 046 aceptada por el usuario (2027-01-02) como estado actual de las pasarelas; el canto queda en 042d
