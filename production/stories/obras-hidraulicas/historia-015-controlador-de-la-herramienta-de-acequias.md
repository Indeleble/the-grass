# Historia 015: Controlador de la herramienta de acequias (puntos, tamaño, toma, pendiente, confirmar)

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`); extensión de trazado, reglas 27, 28, 31 y 32
> **Estado**: Lista
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (r1216: reducida al controlador; 015b, 015c y 015d con ficha); 2026-12-31 (r1215: criterios revisados contra el código y partida en cuatro); 2026-12-29 (r1137: ancho, hondo y toma en vez de estrecha y ancha; r685: creada)

## Contexto
**Origen**: el jugador traza la acequia «como un camino» (decisión del usuario del 2026-12-03, extensión regla 32; y del 2026-12-23 para la zanja). Esta historia es la lógica comprobable sin Godot; el nodo y el dibujo son de la 016.
**Especificación**: `interfaz/herramientas-de-trazado/extension.md` (aprobada), reglas 27 (plano propio, un comando atómico), 28 (acciones: colocar punto, terminar trazo, ancho, hondo, toma, pendiente), 31 (subherramienta Acequia; opciones recordadas) y 32; base (aprobada), reglas 1-9.
**Pruebas** (`pruebas-extension.md`): CE-05, CE-07, CE-09 y CE-21, y CA-39l de la base. Las de validez (CE-22 a CE-26, CE-94, CE-97 y CE-98) son del evaluador (014 y 041).
**Requisitos**: TR-trazado-009.
**ADR**: ADR-0016 (aprobado), D3; ADR-0020 (aprobado), D2; ADR-0027 (aprobado), textos en `data/locale/`.
**Ensamblados**: Presentation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `79e052857`)
- Ya integradas: 014, 041, 052, y 088b, 088b2, 088b3 y 088c de herramientas-de-trazado; 015a, Implementada. `TerrainPlanController` y `TerrainConfirmation` son el modelo; `RoadToolInput` ya recibe la herramienta en que dibuja (`DrawingTarget`), también las curvas.
- **`DitchPlanEvaluator` no es un `IPlanEvaluator`**: recibe la captura, no `IWorldReaders`, y devuelve `DitchPlanPreview`. Para usar `PreviewQuery` hace falta un adaptador que conserve ese resultado: lo dibuja la 016 y de él sale el comando.

## Partición (r1215, 2026-12-31)
| Historia | Parte |
|---|---|
| [015b](historia-015b-datos-de-la-herramienta-de-acequias.md) | Tope de pendiente y perfil de entrada |
| [015c](historia-015c-selector-y-textos-de-acequias.md) | La herramienta en el selector y los textos |
| [015d](historia-015d-opciones-de-la-acequia-por-trazo.md) | Ancho, hondo, toma y pendiente por trazo (con las dos preguntas abiertas) |
| 015 | El controlador, la confirmación y el rechazo |

## Criterios de aceptación
- [ ] Test antes (aserción que falla, con las firmas puestas: tras colocar dos puntos y un fotograma, no hay ninguna vista previa).
- [ ] `DitchPlanController`: con dos puntos o más, pide una evaluación por versión del plano o cambio de lo publicado, en el ejecutor de siempre; no pide nada hasta que llega la región declarada (la del trazo más el margen de la captura), y una respuesta de otra versión no se muestra. Rectas y arcos del plano llegan al evaluador iguales, en milímetros.
- [ ] **Confirmar**: termina el trazo en curso, revalida y envía **un solo** comando por plano (regla 27). Con una parte no construible, sin vista previa o si la revalidación da otra clase o motivo, no envía nada y lo dice. Un cambio del agua no cuenta (CA-39l). Un plano que solo deja trazos descartados (enteros dentro de un hueco) no envía nada.
- [ ] Un trazo de un punto, o con los dos en la misma celda, se descarta al terminarlo sin preguntar (CE-21).
- [ ] Deshacer, rehacer y descartar actúan sobre el plano de acequias. Un trazo que cruza una zanja sale en la vista como dos acequias: deshacerlo quita las dos y confirmar manda las dos en el mismo comando.
- [ ] **Rechazo al aplicarse**: el plano entero vuelve como un paso (base, regla 8). `DitchReasons.TryRead` da el motivo y **qué acequia de la orden** falla, que no es el trazo dibujado si uno se partió: se pasa por `DitchTracePreview.Source`. Test con un primer trazo que cruza una zanja y un segundo que falla: se señala el segundo dibujado. Un motivo común o de un mod da el texto general.
- [ ] `DitchRejectionTexts`: cada constante de `DitchReasons` (hoy 19) da su clave `tools.ditch_reason.<id>`, cuyo texto pone la 015c.
- [ ] El primer punto es el arranque (aguas arriba): el comando lleva el trazo en el sentido en que se dibujó.

## Archivos
Producción: 4 (≤ 5).
- src/Presentation/Tools/DitchPlanController.cs (nuevo)
- src/Presentation/Tools/DitchConfirmation.cs (nuevo, como `TerrainConfirmation`)
- src/Presentation/Tools/DitchPreview.cs (nuevo: el adaptador a `PreviewQuery`)
- src/Presentation/Tools/DitchRejectionTexts.cs (nuevo, como `TerrainRejectionTexts`)
Tests: `tests/Presentation.Tests/Tools/`.

### Parada de r1228 (2026-12-31): falta un archivo reclamado
- **Hace falta `src/Presentation/Tools/PlanStroke.cs`** (quinto de producción; cabe en el tope). El criterio de CE-21 pide descartar al terminar un trazo recto con los dos puntos en la misma celda. Quién descarta es `StrokeRules.Keeps`, en ese archivo, y hoy solo cuenta puntos. Desde el controlador no se puede quitar un trazo del plan: filtrarlo solo al evaluar lo dejaría en el plan y descartarlo preguntaría.
- No se ha escrito código ni tests.

Diseño previsto (leído en el código, sin probar):
- `DitchPreview`: `IPlanEvaluator<DitchPlan>` sobre `DitchPlanEvaluator`, con unos `IWorldReaders` que llevan la `WorldCapture`; el `DitchPlanPreview` se guarda junto a su `PlanEvaluation` (una parte por trazo evaluado, con los motivos como códigos).
- `DitchConfirmation`: como `TerrainConfirmation`, con `ConfirmationOutcome` sin cambios (`PartIndex` = trazo dibujado, por `Source`). Cada orden en cola guarda sus trazos y el `Source` de cada acequia.
- `[PREGUNTA]` A decidir al implementar: la revalidación compara clase, motivo y además las caras de cada acequia, para no enviar un corte distinto del visto (como la huella de la orden en terreno).
- La conversión de `DitchType` a `DitchLimits` va en `DitchPlanController.cs`; si debe ir junto a `DitchLimits`, hace falta reclamar también `DitchOptions.cs`.

## Fuera de alcance
- Imán, guías, trazo libre, invertir sentido, fijar solera, empalmar, perfil dibujado (lo de la 014).
- Compuerta, pozo y shaduf.
- Escribir los valores con el teclado (CE-14), la nota `tramo_bajo_agua` y retirar una orden en cola durante la pausa (CE-91): sin historia todavía; las decide la principal.
- Montarlo en el juego: `ValleyTools`, `ActivePanelSource`, botón del selector y botones de las opciones ([016](historia-016-trazar-una-acequia-en-el-valle.md)). El botón pide también tocar `ToolSelectorBar.tscn`, que la 016 no cuenta.

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los de «Archivos» (los cuatro son nuevos).

## Qué cambia en el hash, la huella y el soak
Nada (la herramienta envía un comando que ya existe).

## Dependencias
- Depende de: 015b, 015c y 015d. Ya integradas: 014, 041, 052 y herramientas-de-trazado 088b y 088c.
- Desbloquea: 016.

## Evidencias
**Tipo**: Lógica · **Exigido**: tests en verde; el test antes que la implementación.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (Con la 016.)
- [ ] /revisar-codigo aprobado.
