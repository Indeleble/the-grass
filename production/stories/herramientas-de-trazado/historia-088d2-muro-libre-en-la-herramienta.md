# Historia 088d2: La subherramienta Muro arma, evalúa y confirma la presa

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: En curso (sesión r1010-088d2; recuento del 2026-12-27: 4 archivos de producción, `TrenchMarks.cs` no hace falta)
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
- [ ] CA-H088d2-1: con Muro, los clics son la línea (sin cerrar) y el plano montado es `FreeWall`, `Line`, con `default_wall_material`, la altura de `WallOptions`, ancho = lado de la celda y `Level` 0. Test antes que la implementación (aserción que falla: el plano montado con un trazo de Muro no es `FreeWall`).
- [ ] CA-H088d2-2: la altura arranca en un paso (`height_step_m`) y sube y baja a pasos (`Raise`, `Lower`), cada cambio un paso de deshacer (`ToolPlan.Adjust`); no baja de un paso. No tiene tope: pasado el máximo del material, el plano sale No construible con `wall_too_high` y su texto. La altura vale para todo el muro, también para los trazos ya puestos, y todos comparten la coronación que sale del primer punto del primer trazo (088d, CA-1) (decisión cerrada). `WallOptions` da además la altura máxima del material, que usa la 088d3 para marcar los paños.
- [ ] CA-H088d2-3: un plano empezado con una subherramienta sigue siendo de esa clase al cambiar a la otra: se evalúa, se dibuja y se confirma como tal, y el controlador dice de qué clase es para que la 088d3 no le añada puntos con la otra. Un plano vacío toma la de la subherramienta elegida. `[PREGUNTA: aplicada la recomendada: un plano de terreno es de una sola clase hasta confirmar o descartar. Alternativa: plano mixto de zanjas y muros (la regla de «el plano se acumula»), historia aparte]`
- [ ] CA-H088d2-4: un plano rechazado que vuelve (regla 8) recupera su clase y su altura, y se deja elegida su subherramienta solo si el plano vuelto está solo; un plano vacío con algo que rehacer no deja muertas las demás subherramientas (M8 y M10 de la 088b).
- [ ] CA-H088d2-5: el dibujo en el suelo es una banda del ancho de una celda sobre la línea (reutiliza `TrenchMarks`, sin casillas, D37) y el texto junto al cursor es solo la altura («2,00 m»).
- [ ] CA-H088d2-6: el comando enviado es el de `CommandOf` de lo que se evaluó.
- [ ] CA-H088d2-7: los trazos del muro no nacen con el ancho ni la profundidad de la zanja: `WallOptions` registra su `StrokeRule(SubTool.Wall)` sin `Size` (historia 100; previa r922-100).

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
- `ItTakesTheDefaultMaterialAndItsTallestWall`: `Expected: Tuple (1, 30000) Actual: Tuple (0, 0)`.
- `TheHeight_GoesUpAndDownByTheStep`: `Expected: 5000 Actual: 0` (CA-2).
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (Las capturas son de la 088d3.)
- [ ] /revisar-codigo aprobado.
