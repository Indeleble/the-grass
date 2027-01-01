# Historia 058b: El motivo del acopio se dice aparte

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), arreglo de la revisión previa
> **Arreglo de**: previa-r1320-058.md, hallazgo 1 (medio)
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r1320-058
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
Desde la [058a](historia-058a-no-se-traza-una-acequia-sobre-un-acopio.md) un acopio impide trazar una acequia, con el mismo motivo que un camino o un edificio. El acopio automático nace al borde de lo excavado y no se dibuja: el jugador ve la acequia en rojo sin saber qué estorba ni qué hacer. La regla no cambia; cambia lo que se dice.
**Especificación**: `agua/obras-hidraulicas`, regla 3.
**ADR**: ADR-0020 (aprobado); ADR-0027 (textos en archivos de idioma).
**Ensamblados**: Simulation, Presentation

## Criterios de aceptación
- [ ] Una cara con un acopio en una de sus celdas da un motivo propio, `ditch_face_in_stockpile`, igual en la vista previa y en el comando. Test antes.
- [ ] El motivo va al final de los numerados: los códigos que ya guarda el registro de órdenes no cambian.
- [ ] Su texto, en inglés y en español, dice que es un acopio de tierra excavada y que se trace al lado.
- [ ] `ditch_face_occupied` sigue siendo el de caminos y edificios, y su texto deja de nombrar el acopio.

## Archivos
Producción: 5 (≤ 5).
- src/Simulation/HydraulicWorks/DitchFaceUse.cs
- src/Simulation/HydraulicWorks/DitchReasons.cs
- src/Presentation/Tools/DitchRejectionTexts.cs
- data/locale/en/tools.po
- data/locale/es/tools.po

Tests: `BuildDitchTests.cs`, `DitchPlanEvaluatorTests.cs`, `DitchReasonTextsTests.cs` y `StockpileReasonTextsTests.cs`.

## Fuera de alcance
- Señalar en el plano la cara que falla, dibujar los acopios y la herramienta para colocarlos, vaciarlos y retirarlos: ver «Destino de lo que queda fuera».

## Qué cambia en el hash, la huella y el soak
No debería cambiar el hash: solo cambia el número de un rechazo. Hash con río una vez.

## Dependencias
- Depende de: 058a (misma rama).

## Destino de lo que queda fuera
Hallazgo 2 de la previa: filas para la principal, que es quien escribe las épicas.

| Id | Pendiente | Dónde va | Estado |
|---|---|---|---|
| a | Señalar en el plano la cara que falla: `DitchFinding` ya la lleva y `DitchSight` marca la acequia entera | Historia nueva de [obras-hidraulicas](../../epics/obras-hidraulicas.md); no espera a nada | Por crear (la principal) |
| b | Dibujar los acopios | [render-de-instancias](../../epics/render-de-instancias.md), fila RI5 | Con fila |
| c | Herramienta para colocar, vaciar y retirar acopios. Conecta el texto `tools.stockpile_reason.ditch_in_footprint` (058) y paga TD-511 | Historia nueva de [herramientas-de-trazado](../../epics/herramientas-de-trazado.md) | Por crear (la principal) |

## Evidencias
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Decisiones propias
—

## Revisión de código
Pendiente de la revisión independiente.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
