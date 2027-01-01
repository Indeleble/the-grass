# Historia 017b: El panel de la herramienta, con sus textos

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-26)
> **Capa**: Presentación
> **Tipo**: UI
> **Estimación**: M
> **Rama**: sesion/dev-herramientas-017b
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-18

## Contexto
**Origen**: segunda mitad de la [017](historia-017-selector-y-panel-de-herramientas.md) (D114).
**Permiso**: carpeta `src/Game/Tools/`, concedido el 2026-12-14 (D115).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 2 (control desactivado con su motivo), 4 (botón de confirmar siempre activo, «3 problemas», «2 avisos»), 5 (resumen del plano); `interfaz/camara-y-controles` (aprobada), regla 15; `interfaz/idioma-y-textos` (aprobada)
**Requisitos**: TR-trazado-008
**ADR**: ADR-0011 (aprobado); ADR-0027 (aprobado).
**Versión del ADR**: ADR-0011 2026-12-01; ADR-0027 2026-12-08
**Ensamblado**: Game · **APIs de Godot**: `Control`, `Button`, `Label`, escena `.tscn`

## Criterios de aceptación
- [ ] CA-H017b-1: con una herramienta activa se ve su panel con subherramientas, «confirmar» (siempre activo, con «N problemas» y «N avisos»), «descartar», «deshacer» y «rehacer»; sin herramienta, el panel no se ve.
- [ ] CA-H017b-2: un control con la condición sin cumplir se ve desactivado y dice por qué.
- [ ] CA-H017b-3: el resumen muestra el coste (trabajo y cada material con lo que necesita: `PlanCost` solo trae `ItemId` y `Amount`) a partir del `PreviewResult` que se le entrega, «calculando» mientras no hay resultado actual y el estado de error si la consulta falló; sin plano, vacío.
- [ ] CA-H017b-4: con el diálogo de descartar abierto, nada de debajo actúa (contexto exclusivo).
- [ ] CA-H017b-5: todos los textos son claves en `data/locale/en/tools.po` y `data/locale/es/tools.po`, incluidas `tools.status.calculating`, `tools.status.query_failed`, `tools.summary.*`, `tools.disabled.*` (un motivo por condición) y `tools.discard.*`; los números con plural usan la forma plural de ADR-0027.
- [ ] CA-H017b-6: captura a 1280×720 revisada por el usuario, con un resultado inyectado y con «calculando».

`[PREGUNTA: aplicada la recomendada: se quita «lo que hay» de CA-H017b-3, porque PlanCost no lo trae y nadie publica existencias. Mejora futura, sin historia: mostrar junto a cada material lo disponible, cuando los acopios o los recursos publiquen existencias]`

## Notas de implementación
- El panel es una escena propia que instancia `ToolSelectorBar` (017a) dentro de la misma capa «Ui»; el punto de enganche con el valle es el de 017a (`ValleyView.cs`), ver su `[PREGUNTA]`.
- El panel no lanza consultas: recibe el modelo y emite sus acciones. Quién le da el `PreviewResult` real es 018b-1.

## Archivos
Producción: 5.
- src/Game/Tools/ToolPanel.tscn (nuevo)
- src/Game/Tools/ToolPanel.cs (nuevo)
- src/Game/Tools/ToolSelectorBar.cs (de 017a: instancia el panel)
- data/locale/en/tools.po (de 017a)
- data/locale/es/tools.po (de 017a)

## Fuera de alcance
Dibujar el plano (018a-1 y 018a-2); confirmar contra la simulación y la marca «en cola» (018b-2); opciones de Trazar (modo, ancho, imán).

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Exigido**: presentación pura: captura con godot-mcp-runtime revisada por el usuario (excepción TDD de CLAUDE.md).

**Fallo inicial** (lo comprobable sin Godot, CA-H017b-5; commit `test(herramientas-017b)` antes del `feat`): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~ToolPanelTexts"` sin los `.po`: 30 casos en rojo por `Assert.False(string.IsNullOrWhiteSpace(text))`, p. ej. «'tools.confirm.problems' has no text in 'en'.» (y `Assert.Contains("plural", …)` en las dos de plurales).

**Verde final** (2026-12-19, rama sobre `ee4e98e9`): rápidas `Category!=Slow`: Presentation.Tests 1754 y Simulation.Tests 8598, 0 errores; lentas `Category=Slow&FullyQualifiedName~Content`: 381 correctas; `tools/comprobar-premisas.ps1`: sin hallazgos; build sin warnings y `dotnet format --verify-no-changes` limpio. Primera pasada de rápidas: falló `Game_NamesNoWorkingStateOfTheSimulation` porque el panel nombraba `TheGrass.Simulation.Preview`; se arregló con el resumen neutro (ver «Decisiones propias»).

**Capturas** (1280×720, MCP de Godot con `attach`, español; `production/informes/capturas/`):
- `2026-12-19-herramientas-017b-panel-cerrado.png`: sin herramienta, solo la barra de abajo; el panel no se ve (CA-H017b-1).
- `2026-12-19-herramientas-017b-panel-caminos.png`: Caminos activo: Trazar/Editar/Sendero/Pasarela, «Confirmar» activo, «Deshacer», «Rehacer» y «Descartar» desactivados con su motivo bajo los botones (CA-H017b-1 y -2).
- `2026-12-19-herramientas-017b-panel-terreno.png`: Terreno activo con sus seis subherramientas.
- **PENDIENTES** (nadie alimenta aún el panel con un plano ni con resultados, 018b-1): captura con un resultado inyectado (costes, «N problemas», «N avisos»), con «Calculando…», con la consulta fallida y con el diálogo de descartar abierto (el botón está desactivado sin plano). El usuario debe mirarlas cuando 018b-1 conecte el modelo, o pedir una captura con el estado inyectado a mano.

**Qué debe mirar el usuario en las capturas**: que el panel a la derecha, centrado en vertical, no tape lo importante del valle; que los motivos desactivados se leen; que seis botones de Terreno caben sin desbordar a 1280×720.

## Decisiones propias
- **Resumen neutro en `Game`** `[PREGUNTA: aplicada la recomendada]`: `Game` no puede nombrar `TheGrass.Simulation.Preview` (`Game_NamesNoWorkingStateOfTheSimulation`), así que el panel recibe un `ToolPanelState` con un `PlanSummary` (problemas, avisos, costes `CostLine(ItemId, Amount)`, consulta fallida), no el `PreviewResult`. **Falta** la conversión `PreviewResult → PlanSummary` (contar partes `NotBuildable`, partes con aviso y copiar `Evaluation.Costs`), que debe vivir en `src/Presentation/Tools` con test (reservado a otra sesión); propuesta: añadirla en 018b-1, que es quien entrega el `PreviewResult`. Hasta entonces CA-H017b-3 está cumplido solo en lo visual del panel, no en su lectura del `PreviewResult`.
- Costes con texto propio: `road_work` (ms → h) y `road_wood` (cm³ → m³), con una línea genérica `tools.summary.cost.other` para otros ids; las conversiones son unidades universales, con comentario.
- Diálogo de descartar: capa a pantalla completa que detiene el ratón (contexto exclusivo) y `IsDialogOpen` para que quien lea las teclas las ignore; las teclas del juego aún no las bloquea (no existe entrada de herramientas conectada).
- Sin tests de `ToolPanel` (necesita Godot y `Game` no se enlaza a `Presentation.Tests`); el único test es el de claves. Los tests de `Presentation.Tests/Tools/*` los reclamaba otra sesión, por eso van en `Locale/`.

## Revisión de código
Una pasada (2026-12-19, misma sesión, tras el filtro sin modelo: premisas sin hallazgos y batería rápida verde). **Aprobada con menores.**
- Arquitectura: el panel solo lee `ToolSelector` y el estado que le dan, y manda `SelectSubTool`; las acciones salen como eventos; textos por claves `tools.*`; `_Process` solo rehace textos y costes si cambia la instancia del estado, el idioma o la herramienta; nodos cacheados en `_Ready`.
- Corregidas las menores de 017a: `Attach` solo una vez (lanza si se repite) y los manejadores de los botones se suscriben en `_Ready`; el panel no pone colores en la escena (solo el velo del diálogo).
- Menor 1: la lista de subherramientas por herramienta duplica la de `ToolSelector` (privada); si se añade una, hay que tocar ambas. Mejor exponerla desde `ToolSelector`.
- Menor 2: `Redraw` usa `First(...)` por botón al cambiar el texto (10 búsquedas, solo al cambiar el estado); sin impacto.
- Menor 3: sin test de lo que necesita Godot; la verificación visual está en las capturas.
- Sin hallazgos de determinismo, datos ni TDD (el commit `test` va antes del primer `feat`).

## Dependencias
- Depende de: 017a; 011 y 012 (hechas). Comparte `ToolSelectorBar.cs`, `tools.po` con 017a: en serie después de ella. Textos en serie con 018a-2, 018b-2, 020 y 021b-2.
- Desbloquea: 018a-1.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Presentación pura: captura.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Aprobada por el usuario el 2026-12-26 sin revisar cada captura ni criterio visual uno a uno (decision suya); lo que falle en sus pruebas manuales saldra como historia nueva. Bateria 2026-12-26-bateria-b (PASS).
