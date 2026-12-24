# Historia 088d: Muro libre en la herramienta de terreno, para embalsar

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: Lista (tras 088c y 088d0)
> **Capa**: Funcionalidad y Presentación
> **Tipo**: Lógica (con captura)
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24 (r683: reutiliza el trazo, el dibujo y las teclas de la zanja; r743, aviso de la previa r745: el muro no corta al cambiar la altura y de dónde sale el `Size` del plano)

## Contexto
**Origen**: plan del MVP, H3: «levanto un muro y se embalsa». La presa del MVP es un muro de terraformación, sin compuerta (`obras-hidraulicas`, regla 12; plan §3). Es la parte mínima de la historia 002 (muro libre en la herramienta): solo «sigue el terreno» y una altura; la coronación plana y la pipeta siguen en la 002 y la 003. Por decisión del usuario del 2026-12-23 va después de la zanja y ya no espera al relleno (089b); el muro se dibuja en modo lineal (regla 18), así que reutiliza lo de la zanja: la entrada (`RoadToolInput` con `Terrain`/`Wall`, 088c), el dibujo (`TrenchMarks`, 088b3), el ajuste como paso (088b0), el controlador, el feed, el panel y los textos.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 18 (muro solo lineal) y 23 («Muro libre», D87, D93, D95, D97); `mundo/terraformacion` (aprobada), reglas 9 y 9a.
**Pruebas**: CA-100; `mundo/terraformacion`, CA-117 (la parte de «sigue el terreno»).
**Requisitos**: TR-terra-011 (resto), TR-trazado-010.
**ADR**: ADR-0016 (aprobado), D5 (resolución de una línea a celdas), D8 y D9; ADR-0003 (aprobado), D7.
**Ensamblados**: Simulation, Presentation, Game · **APIs de Godot**: ninguna nueva (las de la 088c)

### Qué hay hoy (leído en el código, `bb8ae57a`, repasado en `7ce90638`)
- `WallLine(Cells, Facing, Material, HeightUnits, FlatCrown)` (`src/Simulation/World/Terraforming/Walls.cs`): una línea de celdas con una sola cara (`StepDirection`); el comando admite un encargo sin área y solo con muros, y rechaza una celda en dos muros (`ConfirmWorkOrder.cs`).
- `GridResolve.PolylineCells` (`src/Simulation/Geometry/GridResolve.cs:59`) resuelve una polilínea a celdas.
- Un muro terminado cuenta como suelo hasta su coronación para todo lo que lee el terreno, también el agua (`ApplySegmentHandler.cs`, `TerrainEdit.ObstacleRise`). Los muros y rellenos con agua encima se aplican (solo los cortes esperan Bajo agua): un muro que cruza el cauce se levanta en modo de validación.

## Criterios de aceptación
- [ ] CA-100 (evaluador): un `TerraformingPlan(FreeWall, Line, línea, …, material, 2 m)` en llano es un solo encargo con el muro, sin cortes ni rellenos, con su material y su trabajo en el coste. Test antes que la implementación (aserción que falla: `Assert.Single(command.Walls)` / sin área).
- [ ] Línea con quiebros: cada tramo recto de la polilínea es una `WallLine` con la cara perpendicular a ese tramo redondeada a la dirección más cercana de las ocho; la celda de un quiebro va a un solo tramo (el primero) y el comando pasa `CheckWalls`. `[PREGUNTA: aplicada la recomendada]` Test con una L y con un tramo a 30°.
- [ ] TD-512 (altura 0 o negativa, `wall_too_low`): lo paga la 088d0, que va antes; aquí el plano de un muro con altura 0 sale No construible con ese código y su texto (de la 088b3).
- [ ] Herramienta: con la subherramienta Muro, los clics son la línea (sin cerrar), la altura arranca en un paso (`height_step_m`) y sube y baja a pasos con AvPág y RePág (cada cambio, un `Adjust`); el material es `default_wall_material` de la 088a. Si la altura pasa del máximo del material, el plano es No construible con `wall_too_high` y su texto (088b3). Test en `Presentation.Tests` con la altura y su límite.
- [ ] Sin corte al cambiar la altura (historia [100](historia-100-cambiar-el-ancho-o-la-profundidad-solo-afecta-a-lo-nuevo.md), que deja esta decisión a la 088d): con la subherramienta Muro activa el plano **no tiene fuente de `Size`** (como Rellenar en la 089b), así que no corta nunca: P1, P2 con 2 m de altura, AvPág y P3 dan un solo trazo en curso (P1, P2, P3), ningún trazo terminado, y la altura nueva vale para todo el muro pendiente, también para los trazos ya terminados (la altura y el material siguen siendo del plano: `WallHeight` y `WallMaterial`, 099). Al volver a la subherramienta de zanja, la fuente vuelve a ser `TrenchOptions`. Lo decide `TerrainPlanController` al cambiar de subherramienta. El ancho con que se dibuja la banda no sale de `Size` ni de `TrenchOptions`: el controlador pone en cada trazo del muro el lado de la celda (`GridResolve.CellSizeMm`; `WidthMm` del trazo si la 099 ya está integrada, el ancho del plano si no). Test en `TerrainPlanControllerTests`, antes que la implementación (aserción que falla: ningún trazo terminado tras AvPág y P3). Si la 088d se hace antes que la 100, no hay fuente que quitar: el test de que no corta queda igual y la 100 cuenta al empezar con que Muro no da valor. `[PREGUNTA: aplicada la recomendada: el muro no corta al cambiar valores y su altura es una para todo el plano pendiente. La decisión del usuario del 2026-12-24 («solo afecta a lo nuevo») habla del ancho y la profundidad de la zanja; una presa quiere una sola coronación, y la altura por trazo pediría `TerraformingStroke` y el evaluador (099, 100b), fuera de los 5 archivos. Si el usuario quiere el muro también por trazo, es una historia nueva tras la 100b]`
- [ ] Dibujo: la línea se ve como una banda del ancho de una celda centrada en el eje, que es lo que ocupa el muro (el plano lleva como ancho el lado de la celda, `GridResolve.CellSizeMm`, y el evaluador no lo usa para el muro), con el color de su clase; junto al cursor, la altura («2,00 m»).
- [ ] Mismos valores al confirmar: el comando que sale es el de `CommandOf` y, aplicado en modo de validación, el muro sale con las celdas, la cara y la altura evaluadas.
- [ ] **Test de cruce** (práctica 5; mide el riesgo del plan §3): en la partida de prueba de la 087, un muro de piedra de 2 m que cruza una rambla o el cauce aguas abajo de un tramo con agua, confirmado: tras 1 día de juego `[PREGUNTA: aplicada la recomendada]`, el nivel del agua aguas arriba del muro es mayor que sin muro y no pasa de la coronación sin rebosar por ella (nivel ≤ coronación + la tolerancia de agua de `pruebas.md` de hidrología). `[Trait("Category", "Slow")]`. El test anota el nivel y los pasos; si el embalse no se estabiliza, la sesión para y lo dice (no se arregla aquí).
- [ ] Captura (la revisa el usuario; con render 026): la línea del muro se ve como su forma, sin casillas (D37), con el color de su clase; tras confirmar, el muro levantado y el agua acumulándose detrás.

## Archivos
Producción: 5 (≤ 5), recontados el 2026-12-24 (r743): el criterio «Sin corte» cabe en `TerrainPlanController.cs`, sin archivo nuevo.
- src/Simulation/World/Terraforming/TerraformingPlanEvaluator.cs (rama del muro libre)
- src/Simulation/World/Terraforming/FreeWallLines.cs (nuevo: de la polilínea a `WallLine`)
- src/Presentation/Tools/WallOptions.cs (nuevo: altura a pasos y su límite por material, como `TrenchOptions`)
- src/Presentation/Tools/TerrainPlanController.cs (la subherramienta Muro da el plano del muro)
- src/Game/Tools/TerrainToolNode.cs (teclas y etiqueta de la altura con Muro)
La prueba de arquitectura gana `WallLine`. El dibujo reutiliza `TrenchMarks` sin cambios; si no bastara, sería el sexto archivo: se para y se consulta.
Tests: `tests/Simulation.Tests/World/Terraforming/FreeWallLinesTests.cs`, `TerraformingPlanEvaluatorTests.cs` (casos nuevos), `DamAcrossTheGullyTests.cs` (nuevo, el de cruce), `tests/Presentation.Tests/Tools/WallOptionsTests.cs` (nuevo) y `TerrainPlanControllerTests.cs` (casos nuevos).

## Fuera de alcance
- Coronación plana, pipeta de cota (002, 003), muro con desnivel (CA-72 a CA-73), elegir material en pantalla, esquinas en L o T con otro muro (D98), editar, apilar y demoler (005, 006), rotura del muro (fuera del MVP) y compuertas (obras hidráulicas, aplazada).
- TD-482 (la cara de cada celda sale del lado alto y no del trazo: en un muro oblicuo el trabajo y el material no coinciden con la línea): está en `Walls.cs`, fuera del presupuesto; en modo de validación no cambia lo que se ve, solo el coste del resumen. La sesión lo dice en su informe.

## Deuda
- `comprobar-deuda.ps1`: TD-512 EXACTA, pagada en la 088d0. CARPETA en `World/Terraforming/`: TD-482, TD-483, TD-504 (segundo muro sobre uno terminado: hoy lo rechaza `CellAlreadyWalled`, código 10; la sesión comprueba si ya está cerrada y lo dice).

## Qué cambia en el hash, la huella y el soak
Nada en el estado (el arreglo de TD-512 es de la 088d0). Hash del día 1 12:00 sin cambio (SimCli no confirma encargos); sin soak.

## Dependencias
- Depende de: 088c (herramienta en el valle), 087 (evaluador), 088d0 (`wall_too_low`), 088a (`default_wall_material`, `height_step_m`); 097 (parte `TerrainToolNode.cs` y `ValleyView.cs`, va antes).
- En serie, sin orden fijado, con: 089a (mismo evaluador) y 089b (mismo controlador y nodo); también con 099 y 100b (`TerrainPlanController.cs` y el evaluador), que recomiendan ir antes que esta.
- Desbloquea: 002 y 003, que pasan a construirse sobre esta (propuesta en el informe r680; 002 se solapa en el muro libre, CA-100: la principal decide si queda como coronación plana).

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
