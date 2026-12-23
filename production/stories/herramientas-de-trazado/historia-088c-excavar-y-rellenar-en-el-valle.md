# Historia 088c: Excavar y rellenar en el valle: dibujar el área, verla y confirmarla

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: Lista (tras 088b; captura tras render 026)
> **Capa**: Presentación
> **Tipo**: Visual (con lógica de cableado probada en `Presentation`)
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-23 (r680)

## Contexto
**Origen**: plan del MVP, H3: «excavo una zanja desde el río y veo llegar el agua». Es la historia de cableado de la herramienta (práctica 4 de épica, cableado pronto): la deja en el valle con lo mínimo jugable, obra al instante y sin colonos. El agua sigue sola al terreno: los cambios de cota ya llegan al agua (`src/Simulation/Water/WaterProcesses.cs:517-525`, `WaterElevationEdits.cs`) y el relieve dibujado se vuelve a subir por trozos sucios (render 017, 031, 037).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 3, 4, 5, 7, 17-19; «Requisitos visuales y sonoros» (la rejilla nunca se ve, D37; vista previa en vivo; fantasma del área); `interfaz/camara-y-controles` (aprobada), regla 15.
**Pruebas**: CA-56c, CA-03d (la parte del terreno), CA-97 (solo el plano sin confirmar y el resultado), y la captura de H3.
**Requisitos**: TR-trazado-010.
**ADR**: ADR-0016 (aprobado), D6 y D7; ADR-0017 (aprobado), dibujo sobre el terreno; ADR-0010 y ADR-0011 (aprobados); ADR-0029 (aprobado), raíz de composición.
**Ensamblados**: Game · **APIs de Godot**: `Node3D`, `MeshInstance3D`/`ImmediateMesh` (o la que use `PlanDrawing`), `_UnhandledInput`

### Qué hay hoy (leído en el código, `bb8ae57a`)
- `ValleyView` crea `RoadToolNode` en código (`src/Game/Valley/ValleyView.cs:59-60`), monta `RoadToolFeed` (`:182-192`) y `RoadToolSession` (`:161`) y ya da al selector un `ToolPlan` propio para el terreno (`:195-198`).
- `ToolSelectorBar` y `ToolPanel` ya ofrecen la herramienta de terreno y sus seis subherramientas (`ToolPanel.cs:66-71`); el panel es uno solo para las dos herramientas y `RoadToolSession.Frame` (`RoadToolSession.cs:31-46`) le escribe su estado también con la herramienta de caminos cerrada.
- `RoadToolNode` (`src/Game/Tools/RoadToolNode.cs`, 285 líneas) es el patrón de entrada (clic, `TerrainPicker`, Intro) y `PlanDrawing` (325 líneas) el del dibujo de caminos.

## Criterios de aceptación
- [ ] Cableado (por captura: `tests/` no tiene `Game.Tests` y el nodo usa Godot; la lógica comprobable está en 088b y 088b2): con la herramienta de terreno y Excavar, cada clic sobre el terreno coloca un punto del área en el `ToolPlan` del terreno (también sobre un camino o un encargo existente, CA-56c); AvPág y RePág suben y bajan la cota (acciones de la 088a); Intro y el botón «Confirmar» del panel confirman; deshacer, rehacer y descartar del panel actúan sobre el plano de terreno.
- [ ] El panel muestra solo el estado del plano de la herramienta abierta y sus botones van a ella: la decisión está en `ActivePanelSource` (088b2, con su test); aquí `TerrainToolSession` la usa y se comprueba por captura (con la de terreno, el resumen y el contador de terreno; «Confirmar» confirma el terreno; un cambio en la cola de caminos no le pisa el panel).
- [ ] CA-03d (terreno): con un plano de caminos pendiente y la de terreno activa, el clic dibuja el área de terreno y no cambia el de caminos.
- [ ] Dibujo (captura, la revisa el usuario): el área se ve como su forma dibujada, cerrada hasta el cursor mientras se dibuja, con relleno y contorno del color de su clase (Construible, No construible) sobre el terreno, y la cota objetivo junto al cursor como cota absoluta en metros. Sin casillas ni rejilla (D37, CA-97). `[PREGUNTA: aplicada la recomendada: la cota se ve junto al cursor y no en la barra de opciones, que no existe aún para el terreno]` `TerrainPlanDrawing` dibuja también una línea abierta (contorno sin cerrar, con su ancho de una celda), que usará el muro libre de la 088d: test o muestra con una línea de tres puntos.
- [ ] Captura de H3 (la revisa el usuario; necesita render 026 integrada): en el valle, semilla 1, una zanja de unos 4 × 40 m desde la orilla del río hacia fuera, con la cota 0,5 m por debajo de la lámina: antes de confirmar, el plano Construible; tras confirmar, la zanja excavada en el paso siguiente y el agua entrando hasta llenarla. Otra con Rellenar: un relleno en la orilla que sube el terreno. Qué debe mirar el usuario: el relleno sale con el primer sustrato del mapa (`SessionTerraforming.cs:174`, `[PREGUNTA]` ya aplicada en terraformación), así que su color puede no ser el del suelo de alrededor; no es un defecto de la herramienta.
- [ ] Medida (riesgo (b) del plan, la anota la sesión si puede y, si no, queda pendiente en reposo): tiempo del fotograma en el que llegan juntos el relieve y la lámina tras confirmar la zanja de 40 m, con el presupuesto de render de `docs/20-arquitectura/rendimiento.md`.

## Archivos
Producción: 4 (≤ 5).
- src/Game/Tools/TerrainToolNode.cs (nuevo: entrada y cota junto al cursor; creado en código desde `ValleyView`, sin tocar `Valley.tscn`)
- src/Game/Tools/TerrainPlanDrawing.cs (nuevo: la forma del área por clase)
- src/Game/Tools/TerrainToolSession.cs (nuevo: como `RoadToolSession`)
- src/Game/Valley/ValleyView.cs (monta `TerrainToolFeed` encadenado con `RoadToolFeed`, el nodo y la sesión; el evaluador con `game.Session.RoadPlanning.ReadersOf`, que ya da la captura con los parámetros de terraformación)
`RoadToolSession.cs` y el panel van en la 088b2. Sin tests nuevos: la lógica comprobable está en 088b y 088b2; esta se verifica por captura.

## Fuera de alcance
- Lo de «Fuera de alcance» de la 088b; el muro libre (088d); la ficha del encargo y Ctrl+clic (regla 26); marcas del encargo confirmado (en modo de validación se aplica en el paso siguiente).
- Excavar dentro del cauce: los cortes con agua esperan Bajo agua (terraformación, regla 14; `UnderwaterProcess.cs:48`), también en modo de validación, y no se aplican nunca solos. La zanja se dibuja hasta la orilla. `[PREGUNTA: aplicada la recomendada: terraformación 018 (la conexión que abre los cortes bajo agua) queda fuera de H3; si el usuario quiere dibujar dentro del río, se hace la 018]`

## Deuda
- `comprobar-deuda.ps1`: CARPETA TD-519 en `src/Game/Tools/` (valores de la marca de la órbita en código): su disparador no se cumple aquí; los colores de la clase salen de donde los lee `PlanDrawing` hoy, sin números nuevos en código.

## Qué cambia en el hash, la huella y el soak
Nada en la simulación: la herramienta envía un comando que ya existe. Sin soak; la sesión comprueba el punto del día 1 12:00 si toca la raíz.

## Dependencias
- Depende de: 088b, 088b2 y 088b3 (textos de los motivos); **render 020a integrada** (comparte `ValleyView.cs`; en serie); render 026 integrada para la captura del agua (sin ella, la historia queda `Implementada` con la captura pendiente).
- Desbloquea: 088d (la herramienta en pantalla).
- En serie con: cualquier historia que toque `ValleyView.cs` o `RoadToolSession.cs`.

## Evidencias
**Tipo**: Visual · **Exigido**: captura con godot-mcp-runtime revisada por el usuario (la lógica del panel y del controlador ya lleva sus tests en 088b y 088b2).
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):
**Capturas** (las anota la sesión; las sesiones sin ventana lo dicen aquí y no las dan por hechas):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
