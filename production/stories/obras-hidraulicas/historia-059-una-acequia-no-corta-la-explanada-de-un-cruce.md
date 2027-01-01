# Historia 059: Una acequia no corta la explanada de un cruce

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), arreglo de la revisión de módulo
> **Arreglo de**: modulo-obras-hidraulicas-2027-01-01.md, M3 (medio)
> **Estado**: Hecha (2027-01-01)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r1325-059
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
La plataforma de un cruce llano sobresale de las franjas y una acequia puede cortarla; en el orden contrario se rechaza. Detalle: [revisión](../../informes/revisiones/modulo-obras-hidraulicas-2027-01-01.md), M3. El usuario decidió arreglarlo con las piezas que guarda la red ([052a](../herramientas-de-trazado/historia-052a-la-red-guarda-sus-piezas.md), hecha): no se recalculan.
**Especificación**: `agua/obras-hidraulicas` (aprobada).
**ADR**: ADR-0020 (aprobado).
**Ensamblados**: Simulation

## Criterios de aceptación
- [x] Un trazo de acequia por las celdas de la plataforma de un cruce vivo se rechaza con `on_ditch` o el motivo de camino que corresponda, igual en la vista previa y en el comando. Test antes. (`SessionDitchOverJunctionTests`: `Build_…_DigsNothing`, `Preview_…_SaysTheRoadIsThere`, guarda `Build_ADitchWhereAJunctionWas_IsDug`)
- [x] El resultado no depende de qué se construye primero. (acequia después: los tests de arriba; camino después: `SessionRoadOverDitchTests.Evaluate_AJunctionWhosePlatformReachesACellWithACanal_IsNotBuildable` y, si lo que llega es una pasarela, `Evaluate_AFootbridgeWhoseJunctionReachesACellWithACanal_IsNotBuildable`)
- [x] Si la red guardada no bastara para saber esas celdas, se para y se explica. (Basta: el comando lee `RoadNetwork.Pieces()`. La captura no las publica todavía: ver «Decisiones».)

## Archivos
Producción: 4 (≤ 5).
- src/Simulation/Roads/RoadFootprints.cs
- src/Simulation/HydraulicWorks/DitchFaceUse.cs
- src/Simulation/Preview/DitchPlanEvaluator.cs
- src/Simulation/Roads/RoadPlanEvaluator.cs (arreglo de la revisión)

Tests: `tests/Simulation.Tests/Session/SessionDitchOverJunctionTests.cs` (nuevo), `SessionRoadOverDitchTests.cs` y `SessionTerrainPlanningTests.cs` (`CaptureAround` lleva también las acequias).

## Qué cambia en el hash, la huella y el soak
Puede cambiar el hash: hash con río; soak si cambia.

## Dependencias
- Depende de: 057 y 058a (comparten `DitchPlanEvaluator.cs`).

## Evidencias
**Fallo inicial** (2027-01-01): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~SessionDitchOverJunctionTests" -m:1` → 2 con error, 1 superado (la guarda: sin cruce, la acequia se excava).
- `Build_ADitchOverThePlatformOfAJunction_DigsNothing`: `Assert.Empty() Failure: Collection was not empty. Collection: [DitchId { Value = 1 }]`.
- `Preview_ADitchOverThePlatformOfAJunction_SaysTheRoadIsThere`: `Assert.Contains() Failure: Filter not matched in collection. Collection: []`.

**Fallo inicial de los arreglos de la revisión** (2027-01-01): 2 con error, 14 superados.
- `Preview_AskedAgainOverTheSameNetwork_WorksItsPiecesOutOnce`: `Assert.Equal() Failure: Values differ. Expected: 2, Actual: 4`.
- `Evaluate_AFootbridgeWhoseJunctionReachesACellWithACanal_IsNotBuildable(hasCanal: True)`: `Assert.Equal() Failure: Values differ. Expected: True, Actual: False`.
- Salen en verde desde el principio, porque fijan decisiones ya escritas: `Build_ADitchOverThePlatformOfAJunctionWithAFootbridge_DigsNothing`, `Build_ADitchOverTheCornerOfABend_IsDug` y `Preview_AfterTheNetworkChanges_WorksItsPiecesOutAgain`.

**Verde final** (2027-01-01, tras los arreglos):
- `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Presentation 4171, Simulation 12441 superados, 1 omitido, 0 fallan.
- Lentas en Release (Roads, HydraulicWorks, Preview, Session y SimCli juntas): 232 superados, 0 fallan.
- `dotnet format --verify-no-changes` limpio.
- SimCli Release con río, semilla 1, día 1: 12:00 `535b9d6f9013378b` (el esperado, sin cambio); 24:00 `4196cf8193ad2ac0`. Soak: no se pasa, el hash no cambia.
- `comprobar-deuda.ps1`: una EXACTA, TD-497 (tamaño de `RoadPlanEvaluator.cs`, esfuerzo M), que ya tiene la historia 090 de herramientas-de-trazado; las 9 de CARPETA (`src/Simulation/Roads`) no cumplen su disparador con este cambio.

## Decisiones
- `[PREGUNTA: aplicada la recomendada]` La captura no publica las piezas (052b sin hacer): la vista previa las calcula de los tramos publicados con `RoadPlanPieces.OfNetwork`, lo mismo que usa la red. Las guarda por red publicada, así que se paga una vez por cambio de la red y no en cada evaluación. La 052b quita también esa vez al publicarlas.
- Solo las piezas `Junction` (3 ramas o más) son plataforma; un quiebro (`Bend`) no, igual que en la regla del camino.
- La plataforma cuenta aunque las obras del cruce no hayan empezado, y también si una de sus ramas es una pasarela, en los dos órdenes: de la pasarela solo se libra su tablero.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Revisión de código
Revisión independiente: `production/informes/revisiones/previa-r1325-059.md` (en `main`), 3 hallazgos sobre `ae070ae83`. Corregidos los 3 en esta rama; pendiente el repaso del revisor.
1. La vista previa rehacía las plataformas de toda la red en cada evaluación: se guardan por red publicada.
2. Una pasarela no miraba la plataforma del cruce que forma: ahora sí, sin su franja.
3. Tests de la rama de pasarela y del quiebro.

## Notas de cierre
**Cerrada**: 2027-01-01 (cierre en lote) · **Evidencias**: 2027-01-01-bateria-b.md (commit 83dfdbe29), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2027-01-01: solo logica; el usuario pide cerrar lo que se pueda.
