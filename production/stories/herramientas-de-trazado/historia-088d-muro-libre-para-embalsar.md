# Historia 088d: Muro libre en la herramienta de terreno, para embalsar

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: Bloqueada (se rehacen cuando estén integradas la 098 y la 100b)
> **Capa**: Funcionalidad y Presentación
> **Tipo**: Lógica (con captura)
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-23 (r683: reutiliza el trazo, el dibujo y las teclas de la zanja)

## Contexto
**Origen**: plan del MVP, H3: «levanto un muro y se embalsa». La presa del MVP es un muro de terraformación, sin compuerta (`obras-hidraulicas`, regla 12; plan §3). Es la parte mínima de la historia 002 (muro libre en la herramienta): solo coronación «plana por arriba» y una altura (decisión del usuario, 2026-12-24); «sigue el terreno» y la pipeta siguen en la 002 y la 003.

**Decisiones del usuario (2026-12-24):**
- «Es importante que la herramienta para la presa mantenga la altura inicial y siempre bajar hasta el suelo. Que sea sencillo al jugador y entender a primera vista como va a funcionar la presa.»
- Un muro en oblicuo «sigue la línea que se dibuja» (historias de terraformación [050](../terraformacion/historia-050-cara-de-un-muro-oblicuo.md) y [050b](../terraformacion/historia-050b-el-muro-levantado-conserva-su-largo.md)). Por decisión del usuario del 2026-12-23 va después de la zanja y ya no espera al relleno (089b); el muro se dibuja en modo lineal (regla 18), así que reutiliza lo de la zanja: la entrada (`RoadToolInput` con `Terrain`/`Wall`, 088c), el dibujo (`TrenchMarks`, 088b3), el ajuste como paso (088b0), el controlador, el feed, el panel y los textos.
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
- [ ] Presa de coronación plana (decisión del usuario, 2026-12-24): C = suelo de la celda del primer punto + altura, la misma en todos los tramos (`FlatCrown`); cambiar la altura mueve C en todo el muro. Cada segmento va desde su suelo hasta C. Donde el suelo alcanza C no hay segmento (D101) y donde C − suelo pasa del máximo del material es `wall_too_high` con la zona marcada (D100). Test con una línea que baja a una vaguada y sube por encima de C.
- [ ] La vista previa lo enseña así antes de confirmar: coronación recta y muro apoyado en el suelo en todo su recorrido, sin huecos debajo, también sobre el terreno suavizado (con captura).
- [ ] Muro oblicuo (050): cada `WallLine` lleva el largo de su tramo dibujado (`LengthMm`); el coste del plano a 30° es el de la línea.
- [ ] CA-100 (evaluador): un `TerraformingPlan(FreeWall, Line, línea, …, material, 2 m)` en llano es un solo encargo con el muro, sin cortes ni rellenos, con su material y su trabajo en el coste. Test antes que la implementación (aserción que falla: `Assert.Single(command.Walls)` / sin área).
- [ ] Línea con quiebros: cada tramo recto de la polilínea es una `WallLine` con la cara perpendicular a ese tramo redondeada a la dirección más cercana de las ocho; la celda de un quiebro va a un solo tramo (el primero) y el comando pasa `CheckWalls`. `[PREGUNTA: aplicada la recomendada]` Test con una L y con un tramo a 30°.
- [ ] TD-512 (altura 0 o negativa, `wall_too_low`): lo paga la 088d0, que va antes; aquí el plano de un muro con altura 0 sale No construible con ese código y su texto (de la 088b3).
- [ ] Herramienta: con la subherramienta Muro, los clics son la línea (sin cerrar), la altura (sobre el suelo del primer punto) arranca en un paso (`height_step_m`) y sube y baja a pasos con AvPág y RePág (cada cambio, un `Adjust`); el material es `default_wall_material` de la 088a. Si la altura pasa del máximo del material, el plano es No construible con `wall_too_high` y su texto (088b3). Test en `Presentation.Tests` con la altura y su límite.
- [ ] Dibujo: la línea se ve como una banda del ancho de una celda centrada en el eje, que es lo que ocupa el muro (el plano lleva como ancho el lado de la celda, `GridResolve.CellSizeMm`, y el evaluador no lo usa para el muro), con el color de su clase; junto al cursor, la altura («2,00 m»).
- [ ] Mismos valores al confirmar: el comando que sale es el de `CommandOf` y, aplicado en modo de validación, el muro sale con las celdas, la cara y la altura evaluadas.
- [ ] **Test de cruce** (práctica 5; mide el riesgo del plan §3): en la partida de prueba de la 087, un muro de piedra de 2 m que cruza una rambla o el cauce aguas abajo de un tramo con agua, confirmado: tras 1 día de juego `[PREGUNTA: aplicada la recomendada]`, el nivel del agua aguas arriba del muro es mayor que sin muro y no pasa de la coronación sin rebosar por ella (nivel ≤ coronación + la tolerancia de agua de `pruebas.md` de hidrología). `[Trait("Category", "Slow")]`. El test anota el nivel y los pasos; si el embalse no se estabiliza, la sesión para y lo dice (no se arregla aquí).
- [ ] Captura (la revisa el usuario; con render 026): la línea del muro se ve como su forma, sin casillas (D37), con el color de su clase; tras confirmar, el muro levantado y el agua acumulándose detrás.

## Pendientes al rehacer
- El área y el muro se dibujan sobre la forma trazada, nunca en celdas (D37).
- Cerrado (decisión del 2026-12-24): la coronación es una sola, así que cambiar la altura a mitad de línea vale para todo el muro.
- M4, cerrado: el corte de la 100 es solo de la zanja lineal.
- M8, abierto: un plano vacío con algo que rehacer no debe dejar muertas las demás subherramientas.
- M10, abierto: un plano rechazado que vuelve (regla 8) debe conservar la subherramienta con que se envió.

## Archivos
Producción: 5 (≤ 5).
- src/Simulation/World/Terraforming/TerraformingPlanEvaluator.cs (rama del muro libre)
- src/Simulation/World/Terraforming/FreeWallLines.cs (nuevo: de la polilínea a `WallLine`)
- src/Presentation/Tools/WallOptions.cs (nuevo: altura a pasos y su límite por material, como `TrenchOptions`)
- src/Presentation/Tools/TerrainPlanController.cs (la subherramienta Muro da el plano del muro)
- src/Game/Tools/TerrainToolNode.cs (teclas y etiqueta de la altura con Muro)
La prueba de arquitectura gana `WallLine`. El dibujo reutiliza `TrenchMarks` sin cambios; si no bastara, sería el sexto archivo: se para y se consulta.
Tests: `tests/Simulation.Tests/World/Terraforming/FreeWallLinesTests.cs`, `TerraformingPlanEvaluatorTests.cs` (casos nuevos), `DamAcrossTheGullyTests.cs` (nuevo, el de cruce), `tests/Presentation.Tests/Tools/WallOptionsTests.cs` (nuevo) y `TerrainPlanControllerTests.cs` (casos nuevos).

## Fuera de alcance
- «Sigue el terreno» y pipeta de cota (002, 003), muro con desnivel (CA-72 a CA-73), elegir material en pantalla, esquinas en L o T con otro muro (D98), editar, apilar y demoler (005, 006), rotura del muro (fuera del MVP) y compuertas (obras hidráulicas, aplazada).
- El cambio en `Walls.cs` para el muro oblicuo (TD-482): lo hacen la 050 (va antes de esta) y la 050b (antes de cerrar esta).

## Deuda
- `comprobar-deuda.ps1`: TD-512 EXACTA, pagada en la 088d0. CARPETA en `World/Terraforming/`: TD-482, TD-483, TD-504 (segundo muro sobre uno terminado: hoy lo rechaza `CellAlreadyWalled`, código 10; la sesión comprueba si ya está cerrada y lo dice).

## Qué cambia en el hash, la huella y el soak
Nada en el estado (el arreglo de TD-512 es de la 088d0). Hash del día 1 12:00 sin cambio (SimCli no confirma encargos); sin soak.

## Dependencias
- Depende de: 088c (herramienta en el valle), 087 (evaluador), 088d0 (`wall_too_low`), 088a (`default_wall_material`, `height_step_m`); 097 (parte `TerrainToolNode.cs` y `ValleyView.cs`, va antes), terraformación 050 (`WallLine.LengthMm`).
- En serie, sin orden fijado, con: 089a (mismo evaluador) y 089b (mismo controlador y nodo).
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
