# Historia 088d2b: La altura del muro viaja con su plano

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: Hecha (2026-12-30)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r1010-088d2
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-27 (arreglo de `previa-r1010-088d2.md`, hallazgos 1 y 2)

## Contexto
La revisión previa de la [088d2](historia-088d2-muro-libre-en-la-herramienta.md) halló que la altura, una sola variable de `WallOptions` fuera del contenido del plano, podía no ser la misma al rehacer un muro, y que un muro rechazado que se unía a otro cambiaba de altura y de coronación.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 6, 8 y 9. **Requisitos**: TR-trazado-003, TR-trazado-010. **ADR**: ADR-0016 (aprobado), D2 y D8.
**Ensamblado**: Presentation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [x] (`AWallDoneAgain_HasTheHeightItHad_NotTheOneChosenSince`, `APointSteppedBackAndDoneAgain_HasTheHeightItHad`, `UndoingTheEndOfADroppedStroke_GivesBackTheHeightItHad`, `ARejectedWall_UndoneAndRedone_KeepsTheHeightItWasSentWith`) CA-H088d2b-1: un muro deshecho hasta vaciar el plano y vuelto a poner (rehacer, o deshacer el fin de un trazo descartado) tiene la altura que tenía, también si es un muro devuelto, aunque entre medias se haya elegido otra.
- [x] (`ATrenchDoneAgain_LeavesTheHeightOfTheWallAlone`) CA-H088d2b-2: rehacer un plano de otra clase no toca la altura del muro.
- [x] (`ARejectedWall_WaitsWhileThePlayerHasAWall_AndThenComesBackWithItsHeight`, `TwoRejectedWalls_ComeBackOneByOne_EachWithItsHeight`, `ARejectedWall_WaitingForATrench_ComesBackWithItsHeight`) CA-H088d2b-3: un muro devuelto espera a que la herramienta esté vacía, tenga lo que tenga, y vuelve con su altura y su subherramienta. `[PREGUNTA: aplicada la recomendada: se aparta de la regla 8 («se añade a él») porque un plano de muro tiene una sola altura y una sola coronación. Alternativa: unirlo y que tome las del muro que hay]`

## Archivos
Producción: 4 (≤ 5).
- src/Presentation/Tools/PlanHistory.cs (el paso que vacía el plano guarda la opción de su subherramienta y la devuelve al volver a llenarlo)
- src/Presentation/Tools/ToolPlan.cs (`Keep`, por donde una subherramienta entrega su opción)
- src/Presentation/Tools/WallOptions.cs (entrega la altura)
- src/Presentation/Tools/TerrainConfirmation.cs (el muro espera a la herramienta vacía)

Tests: `WallOptionsTests.cs`, `TerrainPlanControllerWallTests.cs`.

## Fuera de alcance
Montarlo en el valle (088d3a y 088d3b).

## Dependencias
- Depende de: 088d2 (misma rama). Desbloquea: 088d3b.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial**: `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~Wall" -m:1`, 6 fallan y 43 pasan. Aserciones: `AWallDoneAgain_…` `Expected: 2500 Actual: 10000`; `APointSteppedBack…` `Expected: 5000 Actual: 7500`; `UndoingTheEndOfADroppedStroke…` `Expected: 2500 Actual: 5000`; `ARejectedWall_UndoneAndRedone…` `Expected: (1, 5000) Actual: (1, 7500)`; `ARejectedWall_Waits…` `Expected: (1, 7500) Actual: (2, 7500)`; `TwoRejectedWalls…` `Expected: (1, 5000) Actual: (2, 5000)`. `ATrenchDoneAgain_…` es de guarda: ya pasaba.
**Verde final** (2026-12-27): `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Presentation 3219 pasan; Simulation 11005 pasan, 1 omitido, 0 fallan. Lentas de `Tools` en Release: 5 pasan. Sin soak: no cambia la simulación ni `data/`.

## Revisión de código
Repaso propio de la sesión que la escribió; queda el repaso del revisor de `previa-r1010-088d2.md`. Comprobado: sin `Keep` (caminos, zanja, relleno) el historial hace lo mismo que antes; la opción se guarda en el paso que vacía el plano, así que `LevelChanged` y `OptionAdjusted` no cambian; zanja y relleno devueltos se siguen uniendo a los de su clase.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (Las capturas son de la 088d3b.)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: lo visible, dado por bueno sin verlo (los defectos saldran al jugar); decisiones menores de las sesiones sin recopilar; soak de 10 dias no repetido desde obras 010 y caminos 041
