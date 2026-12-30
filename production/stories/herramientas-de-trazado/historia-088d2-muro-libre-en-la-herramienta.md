# Historia 088d2: La subherramienta Muro arma, evalúa y confirma la presa

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: Hecha (2026-12-30)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r1010-088d2
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-25 (r776: parte 2 de 3 de la 088d)

## Contexto
La entrada, el controlador, el feed, el panel y los textos de la zanja se reutilizan. Decisión del usuario (2026-12-24): la presa mantiene la altura inicial y baja siempre hasta el suelo, sencilla y entendible a primera vista.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 6, 18 y 23, y «cambiar de subherramienta» (Estados y transiciones). **Requisitos**: TR-trazado-003, TR-trazado-010. **ADR**: ADR-0016 (aprobado), D2, D7 y D8.
**Ensamblado**: Presentation · **APIs de Godot**: ninguna

### Qué hay hoy (`5ca75e99c`)
`TerrainTool.PlanOf` (`TerrainPlanController.cs:37-47`) da Rellenar o Excavar según el trazo tenga nivel; `TrenchSight` solo dibuja esas dos (`:104-106`). Cada subherramienta registra su `StrokeRule` en el plano (`TrenchOptions.cs:39`, `FillOptions.cs:37`), cada `PlanStroke` lleva su `SubTool` y `ToolPlan.SubTool` dice la clase del plano. La confirmación y la cola están en `TerrainConfirmation.cs`. `TerraformingPlan` ya admite `FreeWall` con `WallMaterial` y `WallHeight`; `default_wall_material` y `wall_too_high` existen. `ToolSelector` ya ofrece Muro y el panel tiene su botón. `TerrainToolKeys.cs:16` solo escucha Excavar y Rellenar (teclas del muro: 088d3).

## Criterios de aceptación
- [x] (`TheClicks_AreAnOpenLine_AndThePlanIsAFreeWall`; el `default_wall_material` llega ya resuelto como índice, ver Decisiones) CA-H088d2-1: con Muro, los clics son la línea (sin cerrar) y el plano montado es `FreeWall`, `Line`, con `default_wall_material`, la altura de `WallOptions`, ancho = lado de la celda y `Level` 0. Test antes que la implementación (aserción que falla: el plano montado con un trazo de Muro no es `FreeWall`).
- [x] (`WallOptionsTests`, `TheHeight_IsThatOfEveryStroke_AlsoThoseAlreadyPlaced`, `TheReasonWallTooHigh_IsShownWithItsText`, que solo prueba el texto, con el motivo dado por un lector falso: la regla la prueba la 088d) CA-H088d2-2: la altura arranca en un paso (`height_step_m`) y sube y baja a pasos (`Raise`, `Lower`), cada cambio un paso de deshacer (`ToolPlan.Adjust`); no baja de un paso. No tiene tope: pasado el máximo del material, el plano sale No construible con `wall_too_high` y su texto. La altura vale para todo el muro, también para los trazos ya puestos, y todos comparten la coronación que sale del primer punto del primer trazo (088d, CA-1) (decisión cerrada). `WallOptions` da además la altura máxima del material, que usa la 088d3 para marcar los paños.
- [x] (`AWall_WithAnotherSubToolChosen_IsStillEvaluatedAndSentAsAWall`, `ATrench_WithWallChosen_IsStillATrench`, `AnEmptyPlan_IsOfTheSubToolChosen`, `WithAnotherSubTool_TheWallStays_AndItsGhostAndLabelGo`) CA-H088d2-3: un plano empezado con una subherramienta sigue siendo de esa clase al cambiar a la otra: se evalúa, se dibuja y se confirma como tal, y el controlador dice de qué clase es para que la 088d3 no le añada puntos con la otra. Un plano vacío toma la de la subherramienta elegida. `[PREGUNTA: aplicada la recomendada: un plano de terreno es de una sola clase hasta confirmar o descartar. Alternativa: plano mixto de zanjas y muros (la regla de «el plano se acumula»), historia aparte]`
- [x] (`ARejectedWall_*`, `AWallUndoneToNothing_LetsATrenchStart`, `AWallUndoneAndRedoneWithExcavateChosen_ComesBackAsAWall`) CA-H088d2-4: un plano rechazado que vuelve (regla 8) recupera su clase y su altura, y se deja elegida su subherramienta; vuelve siempre solo, con la herramienta vacía ([088d2b](historia-088d2b-la-altura-del-muro-viaja-con-su-plano.md)); un plano vacío con algo que rehacer no deja muertas las demás subherramientas (M8 y M10 de la 088b).
- [x] (`TrenchSightWallTests`; en pantalla se ve con la 088d3) CA-H088d2-5: el dibujo en el suelo es una banda del ancho de una celda sobre la línea (reutiliza `TrenchMarks`, sin casillas, D37) y el texto junto al cursor es solo la altura («2,00 m»).
- [x] (`TheCommandSent_IsThatOfWhatWasEvaluated`) CA-H088d2-6: el comando enviado es el de `CommandOf` de lo que se evaluó.
- [x] (`AWallStroke_HasNoSizeOfATrench_AndIsKeptAsALine`) CA-H088d2-7: los trazos del muro no nacen con el ancho ni la profundidad de la zanja: `WallOptions` registra su `StrokeRule(SubTool.Wall)` sin `Size` (historia 100; previa r922-100).

## Archivos
Producción: 4 (≤ 5).
- src/Presentation/Tools/WallOptions.cs (nuevo, como `TrenchOptions`)
- src/Presentation/Tools/TerrainPlanController.cs (clase del plano; `TerrainTool` gana `WallOptions? Wall` como propiedad `init`, para no romper `ValleyView`)
- src/Presentation/Tools/TrenchSight.cs (plano de muro y etiqueta de altura)
- src/Presentation/Tools/TerrainConfirmation.cs (la altura de un plano enviado se guarda junto a sus trazos en cola y vuelve con ellos, CA-4; la clase ya la lleva cada trazo)

Si la banda no sale con `TrenchMarks.cs` tal como está, sería el quinto. Tests: `WallOptionsTests.cs` (nuevo), `TerrainPlanControllerTests.cs`, `TrenchSightTests.cs`.

## Fuera de alcance
Montarlo en el valle, teclas y el perfil de la presa en pantalla ([088d3](historia-088d3-muro-libre-en-el-valle.md)).

## Dependencias
- Depende de: [088d](historia-088d-muro-libre-para-embalsar.md), 098, 099, 100 y **100b** (mismos archivos). En serie con 096, 088e y 089b.
- Desbloquea: 088d3.
**Series por archivo (cruce r796, con las fichas sin cerrar)**: `TerrainPlanController.cs`: 088e, 089b, 092, 096, 099, 100, 100b, 104, 105 y 106; `TrenchSight.cs`: 096, 098, 099 y 100b; `TrenchMarks.cs` (si se toca): 089b, 098, 099 y 100b.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial**: `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~Wall" -m:1`, con firmas inertes. 18 fallan, 24 pasan (los que ya valían). Las aserciones:
- `TheClicks_AreAnOpenLine_AndThePlanIsAFreeWall`: `Assert.Equal() Failure: Expected: Tuple (FreeWall, Line) Actual: Tuple (Excavate, Line)` (CA-1).
- `ItTakesTheDefaultMaterialAndItsTallestWall` (renombrado después a `ItTakesTheMaterialAndItsTallestWall`): `Expected: Tuple (1, 30000) Actual: Tuple (0, 0)`.
- `TheHeight_GoesUpAndDownByTheStep`: `Expected: 5000 Actual: 0` (CA-2).
**Verde final** (2026-12-27): `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Presentation 3213 pasan; Simulation 10965 pasan, 1 omitido, 0 fallan. Lentas de `Tools` en Release (`Category=Slow&FullyQualifiedName~Tools`): 5 pasan. Build sin warnings y `dotnet format --verify-no-changes` sin cambios. Después solo se quitaron dos `using` de los tests (los 43 de muro siguen pasando). Sin soak: no cambia la simulación ni `data/`.

## Decisiones propias
- `[PREGUNTA: aplicada la recomendada]` Muro **sigue apagado** en `ToolSelector` (la ficha decía que ya lo ofrecía; está en `NotMadeYet`, historia 152). Encenderlo sin que el valle lo monte dejaría un botón sin efecto. Los tests lo eligen poniendo la subherramienta. Lo enciende la 088d3.
- `[PREGUNTA: aplicada la recomendada]` Solo el muro elige su subherramienta al volver solo. Zanja y relleno dejan la del jugador, como exige CA-H089b2-6.
- `[PREGUNTA: aplicada la recomendada]` Un muro devuelto espera a que la herramienta esté vacía, también si lo que hay es un muro: no se une a él (088d2b; sustituye a «toma la altura del que hay»). Se aparta de la regla 8.
- `WallLimits` recibe el índice del material y su altura máxima en metros, no el id ni `WallMaterialParameters`: Presentation no puede nombrar estado de trabajo de la simulación (`Presentation_ReadsNoWorkingStateOfTheSimulation`). Quien monte (088d3) resuelve `default_wall_material`.
- El plano dice su clase en `TerrainPlanController.PlanSubTool`.

## Archivos (reales)
`src/Presentation/Tools/WallOptions.cs` (nuevo), `TerrainPlanController.cs`, `TrenchSight.cs`, `TerrainConfirmation.cs`. Tests: `WallOptionsTests.cs`, `TerrainPlanControllerWallTests.cs`, `TrenchSightWallTests.cs`, `TerrainPlanControllerHarness.cs`.

## Para la 088d3
Además de sus 5 archivos necesita `ToolSelector.cs` (quitar `Wall` de `NotMadeYet`, con `ToolSelectorTests`) y `TerrainToolKeys.cs` (AvPág y RePág: hoy solo escucha Excavar y Rellenar, y de `Keys.Listens` depende la etiqueta de altura). Son 7: hay que partirla. `TerrainToolNode.cs` añade `SubTool.Wall` a su `DrawingTarget`.

## Revisión de código
Repaso propio de la sesión que la escribió (no es la revisión independiente, que queda pendiente), commits `c82b09c4b`..`4caf7776b`. Comprobado: la zanja y el relleno no cambian (el fantasma de la zanja ahora lleva su `SubTool`, que se evalúa igual); no hay plano de muro sin `WallOptions`, porque solo ellas registran su regla; premisas y deuda sin hallazgos. Sin defectos abiertos conocidos.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (Las capturas son de la 088d3.)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: lo visible, dado por bueno sin verlo (los defectos saldran al jugar); decisiones menores de las sesiones sin recopilar; soak de 10 dias no repetido desde obras 010 y caminos 041
