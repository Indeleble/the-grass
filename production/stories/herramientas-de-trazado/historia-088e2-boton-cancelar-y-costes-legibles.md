# Historia 088e2: El botón de cancelar el último encargo de terreno y los costes legibles

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: Hecha (2026-12-27)
> **Capa**: Presentación
> **Tipo**: Lógica (la captura va con la de H3 de la 088c)
> **Estimación**: S
> **Rama**: sesion/r930-088e2
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-27 (implementada, sesión r930-088e2)

## Contexto
**Origen**: la 088e, partida por la práctica de épica 1. La lógica de cancelar queda en la 088e; aquí van el botón y el resumen de costes, que hoy pinta con su id interno todo lo que no es de caminos (`ToolPanel.cs:326-331`).
**Decisión del usuario (2026-12-24)**: se cancela al pulsar, sin diálogo, y solo el último encargo de la herramienta mientras siga sin terminar.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 5 (resumen de costes), 6 y 8, y la tabla de teclas «Cancelar encargo o camino seleccionado». `[PREGUNTA: aplicada la recomendada: el control es un botón «Cancelar el último encargo» en el panel de terreno; la selección y Supr de la regla 26 llegan con la ficha del encargo, después de H3]`
**Pruebas**: ninguna propia de la especificación; los criterios de abajo.
**Requisitos**: TR-trazado-010.
**ADR**: ADR-0011 (aprobado), `Presentation` sin Godot; ADR-0027, textos en archivos de idioma.
**Ensamblados**: Presentation, Game · **APIs de Godot**: `Button` en `ToolPanel`

## Criterios de aceptación
- [x] `CostTexts` (Presentation) da para cada `CostLine` su clave y sus argumentos: los dos de caminos como hasta ahora, el trabajo en horas, la tierra excavada **por sustrato** (una línea por cada `terraforming_cut:<sustrato>`, con el nombre del sustrato; regla 5), la tierra necesaria para rellenar (`terraforming_fill`, de la 089a, total), la piedra (`terraforming_stone`) y el material de un muro (`terraforming_wall:<recurso>`, de la [088d](historia-088d-muro-libre-para-embalsar.md), con el nombre del recurso), en m³ y sin ids internos. Un sustrato sin texto (de un mod) y un coste desconocido salen con su id. Test antes que la implementación. `[PREGUNTA: aplicada la recomendada: los textos de coste van aquí porque tocan el mismo panel y los mismos idiomas]`
- [x] Cableado (captura, con la de H3 de la 088c): el panel de terreno, y no el de caminos, muestra «Cancelar el último encargo», activo o gris (con un motivo único, no uno por causa: `CanCancel` no las distingue; previa r921-088e) según `CanCancel`, y se actualiza cuando el encargo termina aunque el plano no cambie; al pulsarlo se puede trazar de nuevo sobre esas celdas. Sin casillas ni rejilla (D37). Texto del motivo del gris: «No hay ningún encargo de terreno que se pueda cancelar ahora», en los dos idiomas. Sin diálogo de confirmación. `[PREGUNTA: aplicada la recomendada: el nombre no dice «zanja» porque valdrá también para rellenos y muros]`
- [ ] Captura de los costes legibles en el panel de terreno.
- [x] Textos del botón, de su motivo, de los costes, de los nombres de los sustratos de tierra (`gravel`, `sand`, `silt`, `clay`) y de los recursos de muro (`stone`, `wood`) en `en` y `es`.

## Archivos
Producción: 5 (contados contra `a39f5a14`).
- src/Presentation/Tools/CostTexts.cs (nuevo: recibe `KnownCosts` y las conversiones de `ToolPanel.cs`; mover lo de caminos va en un commit `refactor(...)` aparte)
- src/Game/Tools/ToolPanel.cs (`ToolPanelState.CanCancel`, evento del botón, botón creado en código como los de subherramienta, visible solo con la herramienta de terreno; tiene 337 líneas y con `CostTexts` fuera no debe crecer)
- src/Game/Tools/TerrainToolNode.cs (une el evento con `TerrainToolFeed.Cancel` y pone `CanCancel` directamente en el `ToolPanelState` que pasa al panel, `Shown(state) with { CanCancel = … }`, sin pasar por `PanelPlanState` ni tocar `ActivePanelSource.cs`)
- data/locale/en/tools.po
- data/locale/es/tools.po

Tests: `tests/Presentation.Tests/Tools/CostTextsTests.cs` (nuevo) y `tests/Presentation.Tests/Locale/ToolPanelTextsTests.cs`.

## Fuera de alcance
- La lógica de cancelar y el texto de su rechazo: 088e.
- La ficha del encargo, la selección, Supr y el diálogo de la regla 26: después de H3.

## Deuda
- `comprobar-deuda.ps1`: ninguna EXACTA; CARPETA TD-519 en `src/Game/Tools/` (no se cumple aquí).

## Qué cambia en el hash, la huella y el soak
Nada en la simulación. Sin soak.

## Dependencias
- Depende de: 088e (`CanCancel` y `Cancel` en `TerrainToolFeed`).
- Desbloquea: nada; la épica no cierra H3 sin ella.
- En serie con: cualquier historia que toque `TerrainToolNode.cs`, `ToolPanel.cs` o `data/locale/*/tools.po`.
**Series por archivo (cruce r796, con las fichas sin cerrar)**: `ToolPanel.cs`: 048b, 108 y obras-hidráulicas 016; `TerrainToolNode.cs`: 055, 088d3, 089b, 092, 096, 097 y 101; `tools.po`: caminos 029g, 020, 021b-2, 041c, 048b, 049, 088e, 092 y obras-hidráulicas 015.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial**: `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~CostTextsTests|FullyQualifiedName~ToolPanelTextsTests" -m:1`
```
CostTextsTests.ACostOfAMaterial_NamesItWithItsContentName(item: "terraforming_cut:silt", …)
  Expected: "tools.summary.cost.terraforming_cut"   Actual: "tools.summary.cost.other"
CostTextsTests.WithTheTextsOfTheGame_TheWorkOfATrenchReadsInHours(language: "es", …)
  Expected: "Trabajo: 2 h"   Actual: "terraforming_work: necesita 7.200.000"
ToolPanelTextsTests.EveryKeyOfThePanel_HasANonEmptyTextInEachLanguage(key: "tools.action.cancel_order")  (sin texto)
```
**Verde final** (2026-12-27): `dotnet build TheGrass.sln` sin warnings · `dotnet format --verify-no-changes` · rápidas de la solución: Presentation 2871 y Simulation 10694 (1 omitido), 0 fallos · lentas en Release: Presentation `Tools` 4 y Simulation `Content` 381 · `comprobar-deuda.ps1 -Rama`: sin deuda abierta en lo tocado.

**Capturas** (`production/informes/evidencias/herramientas-de-trazado-088e2/`, pendientes de revisión del usuario):
- `boton-gris.png`: panel de terreno con el botón gris y su motivo (el de caminos no lo muestra).
- `boton-activo.png`: botón activo, en pausa, con un encargo aceptado y aún sin ejecutar.
- `costes-legibles.png`: «Limo: 199.8 m³ a excavar», «Trabajo: 407.5 h» (el punto decimal es el de `es/language.po`).

**Arreglos de la revisión previa** (2026-12-27): U+00A0 entre número y unidad en `tools.po` (en y es, también los textos de caminos y de tramo sin excavar) y punto decimal en el `es` de `CostTextsTests`. Fallo inicial de su test: 20 de 85, p. ej. `Expected: "Work: 2\u00A0h" Actual: "Work: 2 h"` y `Not found: "}\u00A0m²"`. Verde final: build sin warnings, `dotnet format --verify-no-changes` y las rápidas de Presentation (2897, 0 fallos).

**Cancelar en el juego, con el río lleno** (semilla `1`, excavar 2,0 m × 1,00 m desde el agua del meandro hacia la orilla sur, día 2 a las 17:13):
- `rio-1-zanja-parada-boton-activo.png`: a las 22:44, la zanja sigue sin terminar y el botón está activo.
- `rio-2-se-solapa-antes-de-cancelar.png`: el mismo trazo, «Se solapa con una obra ya encargada».
- `rio-3-cancelada-plano-sobre-las-mismas-celdas.png`: cancelada; el plano sobre esas celdas ya no se solapa (aviso «Tramo sin excavar (132 m²)») y el botón está gris.
- `rio-4-zanja-nueva-aceptada.png`: la zanja nueva, aceptada sobre esas celdas; el botón vuelve a estar activo.

En una zanja seca el botón solo está activo el paso de la aceptación (la aplicación va antes que la cancelación); ver la revisión previa. En pausa, el plano pendiente no se recalcula hasta que pasa el paso que aplica la cancelación.

**Decisiones propias**:
- El botón no toma el foco: un Intro posterior, pensado para confirmar, no puede cancelar sin diálogo.
- Motivo en inglés: «There is no terrain order that can be cancelled now».
- Frases nuevas: «{tierra}: N m³ a excavar», «Tierra para el relleno: hacen falta N m³», «Piedra: N m³ a excavar», «Muro (material): hacen falta N m³».
- Los nombres van en `tools.po` como `substrates.<id>.name` y `resources.<id>.name`.

## Revisión de código
Pendiente de la revisión independiente (`previa-r930-088e2.md`), obligatoria antes de integrar. Esta sesión solo ha pasado los filtros sin modelo de «Verde final».

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (con la captura de H3 de la 088c)
- [ ] /revisar-codigo aprobado.

**Capturas aceptadas por el usuario el 2026-12-27** (botón, motivo y costes; `rio-3`).

## Notas de cierre
**Cerrada**: 2026-12-27 (cierre en lote) · **Evidencias**: 2026-12-27-bateria-b.md (commit ece60cb83), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: El usuario acepta el 2026-12-27 el cierre de las 20 y las tres decisiones aplicadas (borrado: solo se unen tramos en los puntos tocados; profundidad en ladera desde el terreno del punto de unión; la cuña exterior entre dos anchos queda sin rellenar). Capturas aceptadas: 141, 088e2, 100b y 142.
