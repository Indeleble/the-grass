# Historia 088d: Muro libre en la herramienta de terreno, para embalsar

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: Lista (tras 088c)
> **Capa**: Funcionalidad y Presentación
> **Tipo**: Lógica (con captura)
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-23 (r680)

## Contexto
**Origen**: plan del MVP, H3: «levanto un muro y se embalsa». La presa del MVP es un muro de terraformación, sin compuerta (`obras-hidraulicas`, regla 12; plan §3). Es la parte mínima de la historia 002 (muro libre en la herramienta): solo «sigue el terreno» y una altura; la coronación plana y la pipeta siguen en la 002 y la 003.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 18 (muro solo lineal) y 23 («Muro libre», D87, D93, D95, D97); `mundo/terraformacion` (aprobada), reglas 9 y 9a.
**Pruebas**: CA-100; `mundo/terraformacion`, CA-117 (la parte de «sigue el terreno»).
**Requisitos**: TR-terra-011 (resto), TR-trazado-010.
**ADR**: ADR-0016 (aprobado), D5 (resolución de una línea a celdas), D8 y D9; ADR-0003 (aprobado), D7.
**Ensamblados**: Simulation, Presentation · **APIs de Godot**: ninguna nueva (el dibujo es el de la 088c)

### Qué hay hoy (leído en el código, `bb8ae57a`)
- `WallLine(Cells, Facing, Material, HeightUnits, FlatCrown)` (`src/Simulation/World/Terraforming/Walls.cs:19-24`): una línea de celdas con una sola cara (`StepDirection`); el comando admite un encargo sin área y solo con muros, y rechaza una celda en dos muros (`ConfirmWorkOrder.cs:66-112`).
- `GridResolve.PolylineCells` (`src/Simulation/Geometry/GridResolve.cs:59`) resuelve una polilínea a celdas.
- Un muro terminado cuenta como suelo hasta su coronación para todo lo que lee el terreno, también el agua (`ApplySegmentHandler.cs:192-211`, `TerrainEdit.ObstacleRise`). Los muros y rellenos con agua encima se aplican (solo los cortes esperan Bajo agua, `UnderwaterProcess.cs:48`): un muro que cruza el cauce se levanta en modo de validación.
- `CrownHeightField` (`src/Presentation/Tools/CrownHeightField.cs`, historia 001) ya lleva la altura de un muro libre «sigue el terreno».

## Criterios de aceptación
- [ ] CA-100 (evaluador): un `TerraformingPlan(FreeWall, línea, material, 2 m)` en llano es un solo encargo con el muro, sin cortes ni rellenos, con su material y su trabajo en el coste. Test antes que la implementación (aserción que falla: `Assert.Single(command.Walls)` / sin área).
- [ ] Línea con quiebros: cada tramo recto de la polilínea es una `WallLine` con la cara perpendicular a ese tramo redondeada a la dirección más cercana de las ocho; la celda de un quiebro va a un solo tramo (el primero) y el comando pasa `CheckWalls`. `[PREGUNTA: aplicada la recomendada]` Test con una L y con un tramo a 30°.
- [ ] TD-512 (deuda EXACTA, su disparador se cumple: es la interfaz que pide la altura): `WorkOrderValidation.Evaluate` da no construible un muro de altura 0 o negativa con un código nuevo `WorkOrderRejections.WallTooLow` (`wall_too_low`, el del glosario; su texto ya lo pone la 088b), igual que lo rechaza la forma del comando; commit `fix(...)` con su test antes, aparte del resto.
- [ ] Herramienta: con la subherramienta Muro, los clics son la línea (sin cerrar), la altura arranca en un paso (`height_step_m`) y sube y baja a pasos con AvPág y RePág (cada cambio, un paso de deshacer); el material es `default_wall_material` de la 088a. Si la altura pasa del máximo del material, el plano es No construible con `wall_too_high` y su texto (de la 088b).
- [ ] Mismos valores al confirmar: el comando que sale es el de `CommandOf` y, aplicado en modo de validación, el muro sale con las celdas, la cara y la altura evaluadas.
- [ ] Test de cruce (práctica 5; mide el riesgo del plan §3): en la partida de prueba de la 087, un muro de piedra de 2 m que cruza una rambla o el cauce aguas abajo de un tramo con agua, confirmado: tras 1 día de juego `[PREGUNTA: aplicada la recomendada]`, el nivel del agua aguas arriba del muro es mayor que sin muro y no baja de la coronación sin rebosar por ella (nivel ≤ coronación + la tolerancia de agua de `pruebas.md` de hidrología). `[Trait("Category", "Slow")]`. El test anota el nivel y los pasos; si el embalse no se estabiliza, la sesión para y lo dice (no se arregla aquí).
- [ ] Captura (la revisa el usuario; con render 026): la línea del muro se ve como su forma, sin casillas (D37), con el color de su clase; tras confirmar, el muro levantado y el agua acumulándose detrás.

## Archivos
Producción: 5 (≤ 5).
- src/Simulation/World/Terraforming/TerraformingPlanEvaluator.cs (rama del muro libre)
- src/Simulation/World/Terraforming/FreeWallLines.cs (nuevo: de la polilínea a `WallLine`)
- src/Simulation/World/Terraforming/WorkOrderValidation.cs (TD-512)
- src/Simulation/World/Terraforming/ConfirmWorkOrder.cs (`WorkOrderRejections.WallTooLow`)
- src/Presentation/Tools/TerrainPlanController.cs (subherramienta Muro: línea, altura, material)
El dibujo de la línea abierta ya lo deja la 088c (`TerrainPlanDrawing.cs`); si no bastara, sería el sexto archivo: se para y se consulta.
Tests: `tests/Simulation.Tests/World/Terraforming/FreeWallLinesTests.cs`, `TerraformingPlanEvaluatorTests.cs` (casos nuevos), `DamAcrossTheGullyTests.cs` (nuevo, el de cruce), `tests/Presentation.Tests/Tools/TerrainPlanControllerTests.cs` (casos nuevos).

## Fuera de alcance
- Coronación plana, pipeta de cota (002, 003), muro con desnivel (CA-72 a CA-73), elegir material en pantalla, esquinas en L o T con otro muro (D98), editar, apilar y demoler (005, 006), rotura del muro (fuera del MVP) y compuertas (obras hidráulicas, aplazada).
- TD-482 (la cara de cada celda sale del lado alto y no del trazo: en un muro oblicuo el trabajo y el material no coinciden con la línea): está en `Walls.cs`, fuera del presupuesto; en modo de validación no cambia lo que se ve, solo el coste del resumen. La sesión lo dice en su informe.

## Deuda
- `comprobar-deuda.ps1`: **TD-512** EXACTA (se paga aquí, criterio 3). CARPETA en `World/Terraforming/`: TD-482, TD-483, TD-504 (segundo muro sobre uno terminado: hoy lo rechaza `CellAlreadyWalled`, código 10; la sesión comprueba si ya está cerrada y lo dice).

## Qué cambia en el hash, la huella y el soak
El arreglo de TD-512 añade un código de motivo (no cambia el formato del comando ni su versión) y cambia la validación de un caso que no sale en ninguna partida de hoy (nadie pide un muro de altura 0). Hash del día 1 12:00 sin cambio (SimCli no confirma encargos); sin soak.

## Dependencias
- Depende de: 088c (herramienta en el valle) y 087 (evaluador).
- Desbloquea: 002 y 003, que pasan a construirse sobre esta (propuesta en el informe r680).

## Evidencias
**Tipo**: Lógica (con captura) · **Exigido**: test xUnit escrito antes que la implementación y en verde; captura revisada por el usuario.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):
**Capturas**:

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A: ver «hash»)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
