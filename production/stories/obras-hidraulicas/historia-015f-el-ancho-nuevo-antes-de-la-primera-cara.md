# Historia 015f: El tamaño nuevo antes de la primera cara vale para toda la acequia

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`); extensión de trazado, reglas 31 y 32
> **Estado**: Hecha (2027-01-01)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r1228-015
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (creada e implementada como arreglo de la 015)

## Contexto
**Origen**: hallazgo 2 de `production/informes/revisiones/previa-r1228-015.md`. Va aparte porque toca `ToolPlan.cs` y `PlanHistory.cs`, compartidos con caminos y terreno, y con ellos la 015 pasaba de 6 archivos.
**Especificación**: `interfaz/herramientas-de-trazado/extension.md` (aprobada), reglas 31 y 32; base (aprobada), regla 6.
**Pruebas** (`pruebas-extension.md`): CE-21.
**Requisitos**: TR-trazado-009.
**ADR**: ADR-0016 (aprobado), D3.
**Ensamblados**: Presentation · **APIs de Godot**: ninguna

El jugador ponía dos puntos en la misma celda, cambiaba la toma y el ancho y seguía. El corte dejaba en el plano un trozo sin ninguna cara, que no se evalúa ni se envía, y ese trozo se llevaba la toma elegida.

## Criterios de aceptación
- [x] Test antes: el plano queda con un trozo sin caras y la acequia enviada no lleva la toma elegida. · Test: `ANewSizeOnAStrokeWithoutFaces_SendsOneDitchWithTheIntakeChosen`
- [x] Si al terminarlo el trazo en curso se descartaría (CE-21), un clic con otro ancho u hondo no lo corta: el tamaño nuevo vale para todo el trazo, que conserva sus puntos, su toma y su pendiente, como ya pasaba con un solo punto. También con una curva de dos arcos. · Test: `ANewSizeWithNoFaceYet_SizesTheWholeStroke_AndUndoGivesTheSizeBack`, `ANewSizeWithNoFaceYet_WithACurveOfTwoArcs_IsStillOneStrokeAndOneStep`
- [x] Es un solo paso: deshacer, rehacer y «volver» devuelven el tamaño que tenía. · Test: los dos anteriores
- [x] Lo mismo con el trozo que empieza un corte: el siguiente cambio de tamaño no deja un hueco entre las dos acequias. · Test: `ASecondNewSize_WithThePieceOfTheCutStillWithoutFaces_LeavesNoGap`
- [x] En ninguna secuencia corta de acciones queda en el plano un trazo que terminarlo descartaría. · Test: `AfterAnySequence_EachStrokeHasItsOwnIntakeAndSlope`, con clics a 1 m
- [x] Caminos y terreno no cambian: sus trazos de dos puntos o más se conservan siempre, así que se cortan como antes. · Test: los de `Tools`, sin tocar

## Archivos
Producción: 2 (≤ 6).
- src/Presentation/Tools/ToolPlan.cs
- src/Presentation/Tools/PlanHistory.cs

Tests: `DitchPlanControllerTests.cs`, `DitchOptionsTests.cs` y `DitchOptionsCombinationsTests.cs`, en `tests/Presentation.Tests/Tools/`.

## Fuera de alcance
- `[PREGUNTA]` Si el trozo que termina un corte tiene caras pero está **entero dentro de un hueco** (empezar dentro de una zanja, cambiar el ancho y salir), se conserva y se lleva la toma elegida; la acequia que sale del hueco toma la de su hondo. El plano no conoce el terreno, y es lo ya decidido para un corte (015d): el botón de la toma enseña el valor nuevo. Queda para la 016, al probarlo en el valle.

## Qué cambia en el hash, la huella y el soak
Nada.

## Dependencias
- Depende de: 015d y 015 (misma rama).
- Desbloquea: 016.

## Evidencias
**Tipo**: Lógica · **Exigido**: tests en verde; el test antes que la implementación.
**Fallo inicial** (`78a530c27`): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~Tools.Ditch" -m:1`
- `ANewSizeOnAStrokeWithoutFaces_SendsOneDitchWithTheIntakeChosen`: `Assert.Equal() Failure`, Expected `(60, 40200)`, Actual `(60, 41800)`
- `ANewSizeWithNoFaceYet_SizesTheWholeStroke_AndUndoGivesTheSizeBack`: `Assert.Empty() Failure: Collection was not empty`
- `ASecondNewSize_WithThePieceOfTheCutStillWithoutFaces_LeavesNoGap`: `Assert.Equal() Failure`, la segunda empieza en 49800 y no en 48200
- `AfterAnySequence_…` (clics a 1 m): 38 secuencias con «a finished stroke has no faces»

**Verde final** (`5e69d27bb`): `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Presentation 3975 pasan, 0 fallan; Simulation 12254 pasan, 0 fallan, 1 omitido. Lentas en Release: `Content` 381 y `Presentation.Tests/Tools` 5, en verde. `dotnet format --verify-no-changes` sin cambios. Soak y lentas de `Session` y `SimCli`: N/A (de `data/` solo cambian textos).

## Revisión de código
Pendiente del repaso del revisor de `previa-r1228-015.md`.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (Con la 016.)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2027-01-01 (cierre en lote) · **Evidencias**: 2027-01-01-bateria-b.md (commit 83dfdbe29), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote del 2027-01-01: el usuario acepta las decisiones propias (trazado, huecos, plano que cambia, sentido, a nivel, escalon al continuar, cambio de ancho u hondo). El sentido del agua es reversible (regla 3). 017h aceptada por ahora.
