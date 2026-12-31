# Historia 015: Controlador de la herramienta de acequias (puntos, tamaño, toma, pendiente, confirmar)

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`); extensión de trazado, reglas 27, 28, 31 y 32
> **Estado**: Bloqueada (015b, 015c y 015d, sin ficha todavía: ver «Partición»)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (r1215: criterios revisados contra el código y partida en cuatro); 2026-12-29 (r1137: ancho, hondo y toma en vez de estrecha y ancha; r685: creada)

## Contexto
**Origen**: el jugador traza la acequia «como un camino» (decisión del usuario del 2026-12-03, extensión regla 32; y del 2026-12-23 para la zanja). Esta historia es la lógica comprobable sin Godot; el nodo y el dibujo son de la 016.
**Especificación**: `interfaz/herramientas-de-trazado/extension.md` (aprobada), reglas 27 (plano propio, un comando atómico), 28 (acciones: colocar punto, terminar trazo, ancho, hondo, toma, pendiente), 31 (subherramienta Acequia; opciones recordadas) y 32; base (aprobada), reglas 1-9.
**Pruebas** (`pruebas-extension.md`): CE-05, CE-07, CE-09 y CE-21, y CA-39l de la base; en la 015d, CE-15. Las de validez (CE-22 a CE-26, CE-94, CE-97 y CE-98) son del evaluador (014 y 041). CE-12 a CE-17 y CE-100 llevan valores anteriores al 2026-12-29 (hondo 0,3, tope 1,2, dos tipos): no se usan sus números.
**Requisitos**: TR-trazado-009.
**ADR**: ADR-0016 (aprobado), D3; ADR-0020 (aprobado), D2; ADR-0027 (aprobado), textos en `data/locale/`.
**Ensamblados**: Presentation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `dfb1ca3f1`)
- Todo lo que esperaba está integrado: 014, 015a, 041, 052, y 088b, 088b2, 088b3 y 088c de herramientas-de-trazado. `TerrainPlanController` y `TerrainConfirmation` son el modelo; `RoadToolInput` ya recibe la herramienta en que dibuja (`DrawingTarget`), también las curvas.
- **`ToolSelector` solo sabe de dos herramientas** (`tool == Roads ? … : terreno` en cuatro sitios) y exige un perfil de entrada por subherramienta en `controls.jsonc`. `ToolPanel.CreateSubToolButtons` recorre todas las herramientas y **lanza al arrancar** si una subherramienta no tiene texto.
- **La toma no se puede pedir como la elige el jugador**: `DitchTrace.Pins` lleva una cota absoluta y el jugador elige centímetros bajo la orilla. Tras el corte de la 041, el terreno de la primera cara solo lo conoce el evaluador.
- **`DitchPlanEvaluator` no es un `IPlanEvaluator`**: recibe la captura, no `IWorldReaders`, y devuelve `DitchPlanPreview`. Para usar `PreviewQuery` hace falta un adaptador que conserve ese resultado: lo dibuja la 016 y de él sale el comando.
- `PlanStroke` guarda ancho y hondo (`StrokeSize`), pero no la toma ni la pendiente.
- **No hay dato de la pendiente máxima** (0,05 en la especificación): solo está en el esquema, como tope del valor por defecto.

## Partición (r1215, 2026-12-31)
La ficha preveía 5 archivos; con lo de arriba salen 16. Se parte en cuatro, en este orden; las tres primeras las escribe la principal:

| Historia | Archivos | Criterios |
|---|---|---|
| **015b** Datos (S) | 4: `data/game/tools/drawing.jsonc`, `drawing.schema.json`, `src/Content/DrawingToolBinding.cs`, `data/game/controls/controls.jsonc` | `max_ditch_slope_m_m` (0,05) cargado y fuera del hash; fuera de 0–0,05 se rechaza nombrando la clave. Perfil `ditches_ditch` con los contextos global, cámara y dibujo. Sin tecla para abrir la herramienta: la especificación la deja para después, con el botón mientras tanto |
| **015c** Selector y textos (S) | 5: `ToolKind.cs`, `ToolSelector.cs`, `src/Game/Tools/ToolPanel.cs`, `data/locale/en/tools.po`, `data/locale/es/tools.po` | `ToolKind.Ditches` con `SubTool.Ditch` como única subherramienta (compuerta, pozo y shaduf no tienen historia en la épica). Test antes (aserción que falla: `SubToolsOf` no la ofrece). Su plano y sus opciones son suyos: elegirla, volver y salir no tocan los de caminos ni terreno. El plano de acequias es opcional en `ToolSelector` hasta la 016, para no tocar `ValleyTools`. Texto del botón y de los 19 motivos en los dos idiomas |
| **015d** Opciones por trazo (M) | 4: `DitchOptions.cs` (nuevo), `PlanStroke.cs`, `ToolPlan.cs`, `src/Simulation/Preview/DitchPlanEvaluator.cs` | Los marcados **(015d)** abajo |
| **015** Controlador (M) | 4: abajo | El resto |

## Criterios de aceptación
### De la 015d
- [ ] **Ancho, hondo, toma y pendiente**: cada uno sube y baja un paso y se para en el límite de su rango, sin dejar paso de deshacer en el límite; se recuerdan entre trazos (regla 31). Valores de partida y rangos de ancho, hondo y toma, los del tipo `earth` (0,5 m, 0,5 m, toma igual al hondo; toma de 0,05 a 1,5 m); pendiente, de 0 a `max_ditch_slope_m_m`; pasos, los de la 015a.
- [ ] **Toma**: mientras el jugador no la toca, sigue al hondo. Tocada, se queda donde está aunque cambie el hondo, hasta que se vuelva a igualar `[PREGUNTA: aplicada la recomendada]`.
- [ ] **La toma se mide desde la orilla**: `DitchTrace` la lleva como hondo y el evaluador la pasa a cota con el terreno de la primera cara ya cortada (en una boca, la celda de tierra). Test: orilla a 10,00, zanja a 9,00, hondo 0,5 y toma 0,3 dan la primera solera a 9,70 y las demás a 9,50; comando aceptado por el manejador.
- [ ] **Cambiar ancho o hondo con el trazo empezado** (regla 32; `StrokeCut`): con un solo punto, cambia el trazo entero; con dos o más, lo dibujado se queda y el clic siguiente empieza otra acequia desde el último punto, a su propio hondo y con la toma igual a él `[PREGUNTA: aplicada la recomendada: con pendiente, la parte nueva puede quedar más alta que el final de la anterior]`. Un paso de deshacer.
- [ ] **Cambiar toma o pendiente** con un trazo en curso vale para todo ese trazo, sin partirlo. Los trazos terminados no cambian, tampoco al deshacer y rehacer.

### De esta historia
- [ ] Test antes (aserción que falla, con las firmas puestas: tras colocar dos puntos y un fotograma, no hay ninguna vista previa).
- [ ] `DitchPlanController`: con dos puntos o más, pide una evaluación por versión del plano o cambio de lo publicado, en el ejecutor de siempre; no pide nada hasta que llega la región declarada (la del trazo más el margen de la captura), y una respuesta de otra versión no se muestra. Rectas y arcos del plano llegan al evaluador iguales, en milímetros.
- [ ] **Confirmar**: termina el trazo en curso, revalida y envía **un solo** comando por plano (regla 27). Con una parte no construible, sin vista previa o si la revalidación da otra clase o motivo, no envía nada y lo dice. Un cambio del agua no cuenta (CA-39l). Un plano que solo deja trazos descartados (enteros dentro de un hueco) no envía nada.
- [ ] Un trazo de un punto, o con los dos en la misma celda, se descarta al terminarlo sin preguntar (CE-21).
- [ ] Deshacer, rehacer y descartar actúan sobre el plano de acequias. Un trazo que cruza una zanja sale en la vista como dos acequias: deshacerlo quita las dos y confirmar manda las dos en el mismo comando.
- [ ] **Rechazo al aplicarse**: el plano entero vuelve como un paso (base, regla 8). `DitchReasons.TryRead` da el motivo y **qué acequia de la orden** falla, que no es el trazo dibujado si uno se partió: se pasa por `DitchTracePreview.Source`. Test con un primer trazo que cruza una zanja y un segundo que falla: se señala el segundo dibujado. Un motivo común o de un mod da el texto general.
- [ ] `DitchRejectionTexts`: cada constante de `DitchReasons` (hoy 19) tiene su clave, y esta, texto en los dos idiomas. El de `ditch_faces_mismatch` dice que mueva un poco el trazo.
- [ ] El primer punto es el arranque (aguas arriba): el comando lleva el trazo en el sentido en que se dibujó.

## Archivos
Producción: 4 (≤ 5).
- src/Presentation/Tools/DitchPlanController.cs (nuevo)
- src/Presentation/Tools/DitchConfirmation.cs (nuevo, como `TerrainConfirmation`)
- src/Presentation/Tools/DitchPreview.cs (nuevo: el adaptador a `PreviewQuery`)
- src/Presentation/Tools/DitchRejectionTexts.cs (nuevo, como `TerrainRejectionTexts`)
Tests: `tests/Presentation.Tests/Tools/`.

## Fuera de alcance
- Imán, guías, trazo libre, invertir sentido, fijar solera, empalmar, perfil dibujado (lo de la 014).
- Compuerta, pozo y shaduf.
- Escribir los valores con el teclado (CE-14), la nota `tramo_bajo_agua` y retirar una orden en cola durante la pausa (CE-91): sin historia todavía; las decide la principal.
- Montarlo en el juego: `ValleyTools`, `ActivePanelSource`, botón del selector y botones de las opciones ([016](historia-016-trazar-una-acequia-en-el-valle.md)). El botón pide también tocar `ToolSelectorBar.tscn`, que la 016 no cuenta.

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los de «Archivos». A 2026-12-31, ninguna EXACTA en los que ya existen de las cuatro partes.

## Qué cambia en el hash, la huella y el soak
Nada (la herramienta envía un comando que ya existe).

## Dependencias
- Depende de: 015b, 015c y 015d (sin escribir). Ya integradas: 014, 015a, 041, 052 y herramientas-de-trazado 088b y 088c.
- Desbloquea: 016.
- En serie con: la 015c, con las que toquen `ToolKind.cs` o `tools.po`; la 015d, con las que toquen `ToolPlan.cs`.

## Evidencias
**Tipo**: Lógica · **Exigido**: tests en verde; el test antes que la implementación.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (Con la 016.)
- [ ] /revisar-codigo aprobado.
