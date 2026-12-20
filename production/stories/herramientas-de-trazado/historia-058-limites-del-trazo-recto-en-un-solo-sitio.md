# Historia 058: Los límites del trazo recto se construyen en un solo sitio

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Implementada
> **Capa**: Presentación (con un miembro nuevo en el lector de reglas de la simulación)
> **Tipo**: Lógica
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-20

## Contexto
**Origen**: deuda TD-527 y hallazgo M2 de la previa de la 040 (`production/informes/revisiones/previa-r464-caminos-040.md`). La construcción de `StraightStrokeLimits` (radio mínimo, tolerancia, anchura y tipo del trazo) está copiada tres veces: `RoadPlanLimits.cs` (simulación), `RoadPlanController.cs` (ensamblador) y `PlanMarkModel.PieceCutter` (colores de la 040). La prueba de arquitectura no deja a Presentación usar `RoadPlanLimits`. Si una copia cambia, se colorearía una geometría distinta de la evaluada y construida.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla de «lo que se ve es lo que se evalúa y se construye». **ADR**: ADR-0017 D9.
**Ensamblado**: Presentation y Simulation.

## Criterios de aceptación
- [x] CA-H058-1: un único miembro de `IRoadRulesReader` (en `src/Simulation/Roads/RoadPlan.cs`) entrega los `StraightStrokeLimits` de un tipo de camino; lo implementa la simulación sobre las reglas de `data/`. Test: para cada tipo de camino de `data/`, el valor es el mismo que el que ya usaba `RoadPlanLimits`.
- [x] CA-H058-2: el controlador, el ensamblador y `PlanMarkModel` obtienen los límites de ese miembro y no construyen ninguno por su cuenta. Test de arquitectura o de búsqueda que falle si `new StraightStrokeLimits(` aparece fuera del implementador.
- [x] CA-H058-4 (deuda TD-369, disparador cumplido por la 040): los tests de arquitectura de `tests/Simulation.Tests/ArchitectureTests.cs` y de `tests/Simulation.Tests/Architecture/` quedan en un solo sitio, en un commit `refactor` aparte, sin cambiar ninguna aserción.
- [x] CA-H058-3: ninguna regla de comportamiento cambia: los tests de 039 y 040 pasan sin tocarlos; el hash del día 1 no cambia.

## Archivos
Producción: 4 (recontados contra `main`; la ruta de la ficha original, `src/Presentation/Tools/RoadPlan.cs`, era errónea: `IRoadRulesReader` vive en la simulación).
- src/Simulation/Roads/RoadPlan.cs (miembro nuevo `StrokeLimitsOf(int typeId)` de `IRoadRulesReader`, con implementación por defecto: único sitio que construye `StraightStrokeLimits`)
- src/Simulation/Roads/RoadPlanLimits.cs (pierde su copia privada y lee el miembro)
- src/Presentation/Tools/RoadPlanController.cs
- src/Presentation/Tools/PlanMarkModel.cs
No hace falta tocar la raíz de composición: `RoadPlanRules` hereda la implementación por defecto.
Tests: `tests/Simulation.Tests/Roads/StraightStrokeLimitsSourceTests.cs` (nuevo) y `tests/Simulation.Tests/ArchitectureTests.cs` → `tests/Simulation.Tests/Architecture/ArchitectureTests.cs` (CA-H058-4).

## Fuera de alcance
Cambiar valores de `data/`, el modo curva (051), nuevos límites.

## Dependencias
- Depende de: 040 integrada (la copia de `PlanMarkModel` nace allí).
- En serie por `RoadPlanController.cs` con 041, 050 y 051; conviene antes de la 051 (disparador de TD-527).

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (hash del día 1 sin cambio)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Evidencias
**Exigido**: test xUnit antes que la implementación para CA-H058-1 y 2; CA-H058-3 por los tests existentes de 039 y 040 sin tocar y el hash del día 1; CA-H058-4 por el commit `refactor` con los mismos tests en verde.

**Fallo inicial** (`da3961bf`, firma que compila: `StrokeLimitsOf` devolvía `default`; `StraightStrokeLimitsSourceTests`, 2 de 2 con error):
- CA-H058-1: `StrokeLimitsOf_EveryTypeOfData_IsTheRadiusOfTheTypeWithTheJunctionLimits` en `Assert.Equal`: esperado `Curve = { MinRadiusMm = 3000, ToleranceMm = 1 }, MaxBranches = 5, MinNodeSpacingMm = 2000…`, real `Curve = { MinRadiusMm = 0, ToleranceMm = 0 }, MaxBranches = 0…`.
- CA-H058-2: `StraightStrokeLimits_AreBuiltOnlyByTheRulesReader` en `Assert.Equal`: «Collections differ at index 0», esperado `src/Simulation/Roads/RoadPlan.cs`, real `src/Presentation/Tools/PlanMarkModel.cs` (y las otras dos copias).

**Implementación**: `0014d832` (los cuatro archivos), después del test. **Refactor** CA-H058-4: `0ca557bb` (solo mueve el archivo y cambia su espacio de nombres a `TheGrass.Simulation.Tests.Architecture`; ninguna aserción cambia; se conserva el nombre de clase para que las referencias existentes, como el comentario de `ValleyTerrainFeed.cs:44`, sigan valiendo).

**Verde final** (en `0ca557bb`): `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Simulation **8860 correctas, 0 con error, 0 omitidas** (1 m 28 s); Presentation **1947 correctas, 0 con error, 0 omitidas** (11 s). Durante la iteración: `Roads|Geometry` 1522 correctas; `Presentation.Tests` `Tools` 286 correctas; `Architecture` 494 correctas tras el movimiento. No cambia `data/`. `dotnet format TheGrass.sln --verify-no-changes` limpio; `comprobar-premisas.ps1` (`src/Simulation/Roads`, `src/Presentation/Tools`) sin hallazgos. Hash: SimCli `--seed 1 --days 1` → `day=1 time=12:00 step=360 total=b8dd4e089ab7259d`, igual que `main`; sin soak (no cambia el comportamiento ni la composición).

## Revisión de código
Autorrevisión tras el filtro sin modelo (premisas sin hallazgos; batería rápida arriba). La independiente previa a integrar la reparte la principal.
- **Archivos de producción: 4**, los de la lista de arriba.
- **Miembro por defecto en la interfaz:** `StrokeLimitsOf` se construye con `Types`, `JunctionShape` y `JunctionLimits` del propio lector, así que todo implementador (`RoadPlanRules` y los dobles de los tests) da lo mismo sin repetir código. Una clase que lo sobrescribiera con `=> new(` o `{ return new(` en otro archivo haría fallar el test de búsqueda.
- **Test de búsqueda:** mira `src/` entero (sin `bin`, `obj` ni `.godot`) y las tres formas de construir: `new StraightStrokeLimits(`, `StraightStrokeLimits x = new(` y un miembro que la devuelve con `new(`. No vigila `tests/`, donde los tests de geometría construyen límites a mano a propósito.
- **Comportamiento:** las tres copias eran idénticas; el controlador y `PlanMarkModel` siguen usando el tipo 0 (la `[PREGUNTA]` aplicada de la 039/040 no cambia).
- **Deuda** (`comprobar-deuda.ps1 -Archivos`): EXACTA **TD-527** la paga esta historia; EXACTA **TD-529** (`RoadPlanLimits.cs`) sigue en «Espera»: su disparador es la 051 o tocar `StraightStroke.cs`, que no se cumple. **TD-369** la paga CA-H058-4. Las CARPETA de `src/Simulation/Roads` no se ven afectadas (ninguna toca los límites del trazo).

