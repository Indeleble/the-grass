# Historia 088c: Trazar una zanja en el valle: dibujarla, verla y confirmarla

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: Hecha (2026-12-26)
> **Capa**: Presentación
> **Tipo**: Visual (la lógica comprobable está en 088b, 088b2 y 088b3)
> **Estimación**: M
> **Rama**: sesion/r734-terreno-088c
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-23 (r723, previa r724: separación de puntos y teclas con el diálogo abierto)

## Contexto
**Origen**: plan del MVP, H3 («excavo una zanja desde el río y veo llegar el agua») y decisión del usuario del 2026-12-23 (la zanja se traza como un camino). Es la historia de cableado de la herramienta (práctica 4 de épica): con ella la zanja es **jugable**, con obra al instante y sin colonos. El agua sigue sola al terreno: los cambios de cota ya llegan al agua (`src/Simulation/Water/WaterProcesses.cs`, `WaterElevationEdits.cs`) y el relieve dibujado se vuelve a subir por trozos sucios (render 017, 031, 037).
**Qué se reutiliza de caminos, tal cual**: `RoadToolInput` (clic que coloca punto, doble clic que termina el trazo, Intro que confirma; `src/Presentation/Tools/RoadToolInput.cs:15-67`), con un parámetro nuevo para la herramienta y subherramienta en que dibuja (hoy fijo en `Roads`/`Draw`, `:104`); `TerrainPicker` y el rayo de la cámara (como `RoadToolNode.GroundUnder`, `RoadToolNode.cs:247-256`); `PlanDrawing` (una instancia propia con `TrenchMarks`, 088b3); el botón Confirmar, Deshacer, Rehacer y Descartar del panel (088b2); Esc y clic derecho para volver, que ya hace `ToolSelector` con el plano de la herramienta activa (`ToolSelector.cs:123`).
**Qué no, en H3**: el imán (`RoadMagnetCursor` y `MagnetMarker` leen la red de caminos y su anuncio de uniones) y, con él, el segundo clic sobre el último punto para confirmar (regla 4) `[PREGUNTA: aplicada la recomendada: la zanja confirma con Intro y con el botón; el imán a sus propios puntos y el segundo clic, en una historia aparte después de H3]`.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 2, 3, 4, 5, 6, 7, 17-19; «Requisitos visuales y sonoros» (la rejilla nunca se ve, D37; vista previa en vivo; fantasma); `interfaz/camara-y-controles` (aprobada), regla 15.
**Pruebas**: CA-56c, CA-03d (la parte del terreno), CA-97 (solo el plano sin confirmar y el resultado) y la captura de H3.
**Requisitos**: TR-trazado-010.
**ADR**: ADR-0016 (aprobado), D6 y D7; ADR-0017 (aprobado), dibujo sobre el terreno; ADR-0010 y ADR-0011 (aprobados); ADR-0029 (aprobado), raíz de composición.
**Ensamblados**: Game (y un parámetro en Presentation y una propiedad en la raíz de Simulation) · **APIs de Godot**: `Node3D`, `Camera3D`, `_UnhandledInput`, `Label3D` o la etiqueta que use `PlanDrawing`

### Qué hay hoy (leído en el código, `052469a5`)
- `ValleyView` crea `RoadToolNode` en código (`src/Game/Valley/ValleyView.cs:60`), monta el plano de caminos (`:136`), `RoadToolFeed` (`:143`, construido en `:206-213`, que crea por dentro la `CaptureBuilder`) y `RoadToolSession` (`:168`), y ya da al selector un `ToolPlan` propio para el terreno (`:219`).
- `ToolSelectorBar` y `ToolPanel` ya ofrecen la herramienta de terreno y sus seis subherramientas; el panel es uno solo (088b2 decide quién manda).
- **La sesión no da el evaluador de la zanja.** `TerraformingPlanEvaluator` pide un `ISubstrateCatalogueReader` (`TerraformingPlanEvaluator.cs:42`, `:122-148`) y `RoadPlanning` (`src/Simulation/Session/SessionRoads.cs:20-21`, `:73-80`) solo expone las reglas de caminos, los lectores de la captura y la forma del mapa. Hay que añadirlo en la raíz.

## Criterios de aceptación
- [x] La raíz expone el evaluador de terreno: `RoadPlanning` gana el `TerraformingPlanEvaluator` de la partida, con los sustratos en el orden de los bytes del terreno (los mismos de `PlanningOf`). Test en `Simulation.Tests` antes que el cambio (firma que compile primero; aserción que falla: con una zanja sobre una captura de la partida, el coste de corte no lleva el id del sustrato que hay debajo). No cambia estado ni hash.
- [x] `Game` da a `TerrainToolWorld` el `MaxBatterWidthM` de `TerraformingParameters`, nunca 0 ni un literal: si pasa 0, vuelve el fallo de los taludes largos de la previa r730 (la región declarada no los cubre) sin que ningún test lo detecte. La región es ahora mayor (hasta 50 m por lado): se anota su coste en la medida de abajo.
- [x] `RoadToolInput` recibe la herramienta y las subherramientas en que dibuja (por defecto `Roads` y `Draw`; el terreno le da `Excavate`, y la 089b y la 088d añaden `Fill` y `Wall` sin tocarlo): con `Terrain`/`Excavate` activa, el clic coloca el punto en el plano de terreno y no en el de caminos (CA-03d). Test antes que el cambio (aserción que falla: con `Terrain`/`Excavate` activa, `Click` devuelve `false` y el plano de terreno sigue vacío). Los tests de caminos siguen en verde sin cambiarlos.
- [ ] Cableado (por captura: `tests/` no tiene `Game.Tests` y el nodo usa Godot): con la herramienta de terreno y Excavar, cada clic sobre el terreno coloca un punto del trazo (también sobre un camino o un encargo existente, CA-56c); el doble clic termina el trazo; AvPág y RePág cambian la profundidad y Ctrl+rueda y Ctrl+AvPág/RePág el ancho (acciones de la 088a, resueltas con el perfil de la subherramienta activa); Intro y el botón «Confirmar» confirman; deshacer, rehacer y descartar del panel, Esc y el clic derecho actúan sobre el plano de terreno. Con el diálogo de descartar abierto, Intro no confirma y AvPág, RePág, Ctrl+AvPág/RePág y Ctrl+rueda no cambian la profundidad ni el ancho (`camara-y-controles`, regla 15; mismo `DialogInputGuard` que caminos, `ValleyView.cs:155`).
- [ ] El panel muestra solo el estado del plano de la herramienta abierta y sus botones van a ella: `TerrainToolSession` usa `ActivePanelSource` (088b2); escribe también al recibir el turno, aunque nada haya cambiado, y después de la escritura de despedida de `RoadToolSession` en ese fotograma; se comprueba por captura (con la de terreno, el resumen y el contador de terreno; «Confirmar» confirma la zanja; un cambio en la cola de caminos no le pisa el panel).
- [ ] Vuelta de terreno a caminos (previa r733): `TerrainToolSession` escribe el panel vacío al perder el turno solo si la herramienta nueva no es caminos; si lo es, no escribe, porque `RoadToolSession` ya ha escrito su estado en ese fotograma (`RoadToolFeed.cs:163` da cambio al reabrirse) y el vacío lo pisaría. Se mira en la captura en los dos sentidos: con un plano de caminos pendiente, ir a terreno y volver deja su resumen, su cola y «Descartar».
- [ ] CA-03d (terreno): con un plano de caminos pendiente y la de terreno activa, el clic dibuja la zanja y no cambia el de caminos; al volver a caminos, su plano sigue ahí.
- [ ] Dibujo (captura, la revisa el usuario): la zanja se ve como las celdas que se van a excavar (no la banda de ancho exacto; con ancho 2 m, una o dos filas según el desfase, H1 de la previa r684), del color de su clase (Construible, No construible, sin respuesta), prolongada hasta el cursor mientras se dibuja (fantasma de la 088b3); junto al cursor, el ancho elegido y la profundidad en metros («2,0 m · 1,00 m»). Sin casillas ni rejilla (D37, CA-97).
- [ ] **Captura de H3** (la revisa el usuario): en el valle, semilla 1, una zanja de 2 m de ancho y unos 40 m desde la orilla seca del río hacia fuera, con la profundidad que deja el fondo por debajo de la lámina: antes de confirmar, la banda Construible; tras confirmar, la zanja excavada en el paso siguiente y el agua entrando hasta llenarla. Otra ladera abajo, para que el usuario vea el «tramo sin excavar» donde el suelo baja del fondo. **Qué debe mirar el usuario**: que lo dibujado (las celdas) coincide con lo excavado, aunque el ancho de la etiqueta sea 2 m y se vean dos filas; que los taludes quedan fuera del ancho; las esquinas de un quiebro (bisel, 087a). Hasta la 088e, los costes del resumen salen con su id interno (`terraforming_work`…, `ToolPanel.cs:326-331`): no es un fallo de esta historia.
- [ ] Medida (riesgo (b) del plan; la anota la sesión si puede y, si no, queda pendiente en reposo): tiempo del fotograma en el que llegan juntos el relieve y la lámina tras confirmar la zanja de 40 m, con el presupuesto de render de `docs/20-arquitectura/rendimiento.md`.

## Archivos
Producción: 5 (≤ 5).
- src/Game/Tools/TerrainToolNode.cs (nuevo: entrada, teclas de profundidad y ancho, su `PlanDrawing`, la etiqueta junto al cursor y el panel con `ActivePanelSource`; creado en código desde `ValleyView`, sin tocar `Valley.tscn`)
- src/Presentation/Tools/TrenchSight.cs (nuevo: el dibujo, el fantasma, los avisos y la etiqueta. Cambio sobre el plan de la ficha: `Game` no puede nombrar tipos de `Simulation` ni escribir textos, así que esta lógica no cabía en `Game`; `TerrainToolSession` se une al nodo para no pasar de 5)
- src/Game/Valley/ValleyView.cs (saca la `CaptureBuilder` de `RoadToolFeedOf` para compartirla, monta `TerrainToolFeed` encadenado con `RoadToolFeed`, el controlador, el nodo y la sesión). Hoy tiene 278 líneas: si pasa de unas 300, el montaje de herramientas se extrae después, en un commit o historia de refactor
- src/Presentation/Tools/RoadToolInput.cs (la herramienta y las subherramientas en que dibuja)
- src/Simulation/Session/SessionRoads.cs (`RoadPlanning` da el evaluador de terreno)
Tests: el de `RoadToolInput` con el terreno (en `tests/Presentation.Tests/Tools/`) y el de la raíz (en `tests/Simulation.Tests/Session/`); lo demás, por captura.

## Fuera de alcance
- Lo de «Fuera de alcance» de la 088b; el imán y el segundo clic (ver Contexto); rellenar (089b) y el muro libre (088d); la ficha del encargo y Ctrl+clic (regla 26); marcas del encargo confirmado (en modo de validación se aplica en el paso siguiente).
- Excavar dentro del cauce: las celdas con agua esperan Bajo agua (terraformación, regla 14) y no se aplican nunca solas en H3; el encargo que queda así solo se podría cancelar con la 088e (bloqueada: falta la respuesta del usuario). La zanja se empieza en la orilla seca `[PREGUNTA: aplicada la recomendada: terraformación 018 (abrir los cortes bajo agua) queda fuera de H3; si el usuario quiere cavar dentro del río, se hace la 018]`.

## Hallazgo heredado
- r322, hallazgo 17 (menor, `hallazgos-abiertos.md`; destino: la primera historia que haga funcionar el terreno, que es esta): el trazo de terreno usa la separación mínima de nodos de los caminos (`ValleyView.cs:218-219`), así que un clic más cerca que eso del punto anterior se ignora. `[PREGUNTA: aplicada la recomendada: se acepta en H3; un valor propio del terreno en `data/` no cabe en los 5 archivos y va en la historia 091]`

## Deuda
- `comprobar-deuda.ps1`: CARPETA TD-519 en `src/Game/Tools/` (valores de la marca de la órbita en código): su disparador no se cumple aquí; los colores de la clase salen de donde los lee `PlanDrawing` hoy, sin números nuevos en código.
- EXACTA **TD-534** (`ValleyView.cs` y `MapSkirt.cs`: el faldón del mapa no se rehace): **su disparador se cumple con esta historia**, la primera que deja cambiar celdas del borde. No cabe en el presupuesto (`MapSkirt.cs` sería el sexto): lo paga la render 041 (Bloqueada: falta la decisión del usuario sobre ADR-0017 D6). En la captura, no excavar junto al borde del mapa.
- CARPETA en `src/Simulation/Session/` (TD-437, 439, 440, 445-447, 475, 486, 492, 517, 521, 525): ningún disparador se cumple al añadir una propiedad.

## Qué cambia en el hash, la huella y el soak
Nada en el estado ni en el hash: la herramienta envía un comando que ya existe y la raíz solo expone el evaluador. Sin soak; la sesión comprueba el punto del día 1 12:00 (toca la raíz).

## Dependencias
- Depende de: 088b, 088b2; ya integradas: 088b3, render 020a y render 026.
- Desbloquea: 088e, 089b y 088d (la herramienta en pantalla).
- En serie con: 018b-2c (bloqueo del teclado con el diálogo, también en `ValleyView.cs`) y cualquier historia que toque `ValleyView.cs`, `RoadToolSession.cs`, `RoadToolInput.cs` o `SessionRoads.cs`.

## Evidencias
**Tipo**: Visual · **Exigido**: captura con godot-mcp-runtime revisada por el usuario; el test de `RoadToolInput` antes que su cambio.
**Fallo inicial** (tests con firmas que compilan):
- `RoadToolInputTerrainTests`: 4 de 5 fallan (`Assert.Equal` esperaba `Planned`, había `Empty`; `Assert.True` sobre Intro y sobre el clic, `False`; con la herramienta de caminos el clic actuaba sobre el plano de terreno).
- `SessionTerrainPlanningTests`: 2 de 2 fallan (alcance de taludes esperado 50, había 0; faltaba `terraforming_cut:silt`, salía `terraforming_cut:unknown`).
- `TrenchSightTests`: 5 de 5 fallan (`Assert.NotNull` sobre dibujo, aviso y fantasma; etiqueta esperada «2.0 m · 1.00 m», había "").
- La batería rápida sobre la primera versión cazó además `NoLiteralsInCodeTests.Ca23` (dos textos en `TerrainToolNode`) y `ArchitectureTests.Game_NamesNoWorkingStateOfTheSimulation`; de ahí `TrenchSight`.

**Verde final** (2026-12-24): build de la solución sin warnings; `dotnet format --verify-no-changes` limpio; rápidas: Presentation 2382 y Simulation 9288 (1 omitida), 0 fallos; lentas de `Session`: 30 de 30; `comprobar-premisas.ps1`: sin hallazgos. SimCli `--seed 1 --days 1`: día 1 12:00 = `85950f9b58720786`, el vigente en `main` tras r710 (la ejecución se paró tras ese punto).

**Arreglo de M1 (previa r740)**: sin herramienta abierta no se dibujan la zanja sin confirmar ni su aviso, y reaparecen al volver a la de terreno (regla 7). Test `93ecef6b` antes del arreglo `e4a873e7`.
- **Fallo inicial**: `WithNoToolOpen_NeitherThePlanNorItsWarningIsDrawn` y `BackInTheTerrainTool_ThePlanAndItsWarningAreDrawnAgain`, 2 de 2 en `Assert.NotNull` sobre el dibujo (no se rehacía al salir ni al volver).
- **Verde final**: rápidas, Presentation 2384 y Simulation 9288 (1 omitida), 0 fallos; `Tools` 619 de 619; build sin avisos; `dotnet format --verify-no-changes` limpio; `comprobar-premisas.ps1` sin hallazgos.

**Capturas pendientes de tomar** (el MCP de Godot no pudo en la sesión del arreglo: `run_project` pide una confirmación que se cancela sin usuario; no se lanzó Godot por otra vía):
- Repetir la 2: zanja que empiece en la orilla seca pegada al río, donde se vea entrar el agua, lejos del borde del mapa. La actual deja una franja seca de 3 o 4 celdas y **no cumple** «se ve el agua entrar».
- `…-088c-5-sin-herramienta.png`: al salir con Esc no queda ni banda ni aviso.

**Capturas** (anteriores al arreglo de M1, semilla 1; **pendientes de la revisión del usuario**):
- `production/informes/capturas/2026-12-24-088c-1-antes-de-confirmar.png`: zanja de 2 m con quiebro, sin confirmar, con el fantasma hasta el cursor.
- `…-088c-2-excavada-con-agua.png`: la misma, confirmada y con agua dentro (unas horas de juego después).
- `…-088c-3-tramo-sin-excavar.png`: trazo ladera abajo con el fondo a 0,25 m y el aviso «Tramo sin excavar (104 m²)».
- `…-088c-4-vuelta-a-caminos.png`: de vuelta en Caminos, con su plano pendiente, su coste y «Descartar».

**Probado en el juego sin captura guardada**: AvPág/RePág (1,00 ↔ 1,50 m) y Ctrl+AvPág/RePág (2 ↔ 6 m, a pasos de 2 m) con el coste recalculado; Deshacer, Rehacer, Descartar y «Conservar plano»; clic derecho (quita el último punto); con el diálogo abierto, Intro no confirma y las teclas de fondo y ancho no cambian nada; Intro confirma.

**Sin probar**: Ctrl+rueda (el MCP no inyecta rueda); el efecto de Esc (se pulsó, sin captura que lo demuestre); CA-56c (clic sobre un camino o encargo existente); el botón «Confirmar» con el código final (se confirmó con Intro).

**Medida del fotograma**: pendiente, en reposo (había otra sesión compilando).

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A: sin cambio de estado; punto del día 1 12:00)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Revisión de código
Autorrevisión de la sesión (2026-12-24), tras el filtro sin modelo. Revisión independiente r740 (`previa-r734-terreno-088c.md`): **CON DEFECTOS**, un hallazgo medio (M1), arreglado en la rama; repaso: **APROBADA**, 0 abiertos.

**Veredicto**: sin defectos serios ni medios conocidos.

- M1 (medio, arreglado): `TrenchSight` recibe el `ToolSelector` y no dibuja plano ni avisos sin herramienta abierta. Su constructor pasa a 5 parámetros (un colaborador más; no se agrupan por uno). Con Caminos abierta la zanja se sigue viendo como antes.
- Fuera de la historia (de la previa, para la principal): caminos deja su plano a la vista sin herramienta, y ninguna de las dos herramientas atenúa ni marca «pendiente» el plano de la otra (regla 7, CA-03d).

- Arquitectura: `Game` no nombra tipos de `Simulation` (test en verde); la raíz solo expone el evaluador, sin estado nuevo.
- Determinismo y datos: nada toca el estado; los límites de la zanja y las teclas salen de `data/`; las constantes del código son técnicas y están comentadas.
- Por fotograma: dibujo, fantasma, etiqueta y panel solo se rehacen cuando cambian.
- Menores, sin arreglar:
  - `ValleyView.cs` (333 líneas) y `TerrainToolNode.cs` (359) pasan de unas 300: el montaje de herramientas pide un refactor aparte.
  - `GroundUnder` está repetido en `RoadToolNode` y `TerrainToolNode`; el paso de `PanelPlanState` a `ToolPanelState`, en `RoadToolSession` y el nodo.
  - El nodo y el montaje de `ValleyView` tienen métodos con más de 4 parámetros o registros largos.
  - Con ancho 2 m y el trazo recto, la banda se ve muy fina desde lejos (es el número de celdas, no un error).
- Deuda (`comprobar-deuda.ps1 -Rama`): 14 abiertas; EXACTA solo TD-534 (faldón del mapa, `ValleyView.cs`, va en render 041); no se excavó junto al borde. Ningún disparador de las de carpeta se cumple.
- Aceptado en H3: el terreno usa la separación mínima de puntos de los caminos (r322 hallazgo 17, historia 091).

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Aprobada por el usuario el 2026-12-26 sin revisar cada captura ni criterio visual uno a uno (decision suya); lo que falle en sus pruebas manuales saldra como historia nueva. Bateria 2026-12-26-bateria-b (PASS).
