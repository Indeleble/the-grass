# Revisión previa de `sesion/r930-088e2` (herramientas 088e2)

Fecha: 2026-12-27 · Sesión: r933-previa-r930 · Alcance: `git diff main...sesion/r930-088e2` (`8856d015f`..`d0b41a805`, 4 commits)

Veredicto: CON DEFECTOS
Hallazgos abiertos: 4
Deuda solucionable pendiente: 1

El cableado y los costes son correctos. Que el botón esté activo un solo paso en una zanja seca **no es un defecto** (ver abajo). Falta ver el botón cumplir su función en el juego (M1). Los tres menores caben en la vía corta.

## Filtro sin modelo
- `comprobar-historia.ps1 -Rama`: sin problemas. `comprobar-deuda.ps1 -Rama`: nada abierto en lo tocado. `git merge-tree` con `main`: sin conflictos.
- `comprobar-premisas.ps1` se pasó en este worktree, que no tiene `CostTexts.cs`. Ese archivo lo he leído: ni Godot, ni reloj, ni azar.
- No se ha compilado ni pasado ningún test (lo pide el encargo). El fallo inicial y el verde final son los que anota la ficha.

## El botón activo un solo paso en una zanja seca: no es un defecto
- **Qué pasa.** El encargo se acepta en el paso k y se publica sin terminar, así que `CanCancel` es `true`. En ese mismo paso, `ValidationModeExecutor` emite sus `ApplySegmentCommand` para el k+1. Lo que el jugador pulse entra también en el k+1, pero después: aplicar es `ApplyStage.Terrain` y cancelar es `ApplyStage.General` (`ApplySegment.cs:15`, `CancelWorkOrder.cs:13`; ADR-0003 D4). La zanja ya está terminada y la cancelación se rechaza.
- **Qué dice la regla.** Regla 6: se puede cancelar «mientras siga sin terminar» y «un encargo terminado no se cancela». Regla 8: el plano se aplica en el paso siguiente. El botón sigue lo publicado, como piden CA-26 y el criterio de `CanCancel` de la 088e. La regla 6 prevé que la simulación rechace con su motivo, y el texto que sale es cierto.
- **Para qué está.** El usuario lo decidió (2026-12-24) para la zanja que se queda a medias bajo el agua. Ahí los cortes no se terminan y el botón sigue activo.
- **Lo que notará el jugador.** El paso dura unos 0,4 s a 1x y unos 4 s a 0,1x; en pausa, lo que dure la pausa. Pulsar entonces, en una zanja seca, siempre acaba en «No cancelado: esa obra ya no se puede cancelar». Además, la línea del motivo desaparece ese paso y el panel cambia de tamaño (compárense `boton-gris.png` y `boton-activo.png`). Evitarlo exigiría publicar qué encargos están retenidos, que es otra historia y decisión del usuario; no lo pide ninguna regla.

## Hallazgos

### M1 · medio · cancelar con éxito no se ha visto nunca en el juego · ABIERTO
- La ficha lo dice («Jugado y no logrado») y deja el criterio de cableado sin marcar. Es lo único para lo que existe el botón, y `Game` no tiene tests: el enlace `CancelOrderPressed` → `Feed.Cancel` solo se ha visto acabar en rechazo.
- Parece reproducible: `CancelTrenchFromTheRiverTests` (088e) lo logra con una partida real de semilla `1`. Deja llenarse el río, busca la celda más honda lejos de los bordes y excava 0,5 m con 2 m de ancho desde ella hacia la orilla. La sesión lo intentó «con el agua del arranque», antes de que el río se llene.
- Qué hacer: repetirlo en el juego con el río ya lleno. Capturas: botón activo con la zanja parada, y zanja nueva aceptada sobre esas celdas tras cancelar. Si aun así no sale, anotar en la ficha semilla, hora, sitio y qué se vio; entonces se decide con el usuario.

### m1 · menor · el espacio entre el número y la unidad se puede partir · ABIERTO
- `idioma-y-textos` (aprobada), regla 6 y CA-19: «un espacio que no se parte». Los cinco textos nuevos llevan un espacio normal: `es/tools.po:286-300` y las mismas líneas de `en/tools.po`. La etiqueta del cursor sí lo cumple (`QuantityFormatter`).
- Escenario: en cuanto una línea de coste no quepa y se parta, «199.8» queda en una línea y «m³» en la siguiente.
- Arreglo: U+00A0 en esos textos. **Deuda solucionable (1):** en los mismos archivos les pasa a los de caminos y al de tramo sin excavar (líneas 218, 279 y 282); se arreglan a la vez.

### m2 · menor · los tests «con los textos del juego» usan un español que no es el del juego · ABIERTO
- `CostTextsTests.cs`, `BaseCatalogue`: declara `es` con coma decimal y espera «2,5 m³». El juego usa punto (`es/language.po`; regla 9 de `idioma-y-textos`, igual en todos los idiomas), y así sale en la captura: «199.8 m³».
- Consecuencia: el test da por bueno un texto que la especificación prohíbe.
- Arreglo: `'.'` y `','` en los metadatos de `es`, y «2.5 m³» con U+00A0 en lo esperado (junto con m1).

### m3 · menor · limpieza de `CostTexts` y `ToolPanel` · ABIERTO
- `CostTexts.cs:29`, `:31` y `:37` repiten a mano `terraforming_work`, `terraforming_stone` y `terraforming_cut:`, que ya son constantes públicas de `TerraformingPlanEvaluator` (`WorkCost`, `StoneCost`, `CutCostPrefix`). `TerrainRejectionTexts` ya usa las de ese evaluador. Si un id cambia, el panel vuelve a pintar el id interno y ningún test falla. Los de relleno y muro aún no existen en `main`: siguen como texto hasta la 089a y la 088d.
- `CostTexts.cs:9`: `CostPhrase` es pública y solo la usa un método privado. Hacerla privada y anidada.
- `ToolPanel.cs:34`: la línea del resumen ha quedado en 150 caracteres. Repartirla.
- Va en un commit `refactor(...)`, sin test nuevo.

## Capturas (abiertas las tres)
- `boton-gris.png`: botón gris y su motivo bajo los demás; legible. `boton-activo.png`: botón activo, sin su motivo, en pausa a las 09:13. `costes-legibles.png`: «Limo: 199.8 m³ a excavar» y «Trabajo: 407.5 h», sin ids internos.
- La ausencia del botón en Caminos no tiene captura; en el código es correcta (`ToolPanel.ShowSubTools`, y el motivo solo sale si el botón es visible).
- Quedan pendientes del usuario. Qué debe mirar: si el botón a todo el ancho y sus cuatro líneas de motivos le parecen bien.

## Comprobado y sin hallazgo
- **Actualización.** `Feed.Frame` devuelve `true` al cambiar `CanCancel` o el rechazo aunque el plano no cambie, y `TerrainToolNode` reescribe entonces el panel. Al volver de Caminos se reescribe también.
- **Foco.** El botón no lo toma: un Intro posterior no cancela sin diálogo. Buena decisión.
- **Costes.** Sustrato o recurso sin nombre, por su id; coste desconocido, como antes. Los nombres se recalculan al cambiar de idioma y respetan el respaldo. Los nombres en español llevan su género (ADR-0027 D5).
- **TDD y alcance.** Refactor, test y función en commits separados y en ese orden. Cinco archivos de producción, los previstos. Solo cambian textos en `data/`: ni hash ni soak.

## Para la principal
- El worktree de r930 tiene sin seguimiento los `.uid` que genera Godot, un `.import` y `src/Game/.gitignore` (del MCP). No están en la rama; hay que quitarlos antes de integrar.
- Ctrl+Mayús+Z con la herramienta de terreno (regla 8, CA-25e) no entra en la 088e ni en la 088e2, y no he encontrado ninguna historia que lo recoja. Conviene darle destino en la épica.
