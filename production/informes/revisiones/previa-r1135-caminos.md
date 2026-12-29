# Revisión previa: `sesion/r1135-caminos` (historia caminos 041)

Revisor: r1139, solo lectura, 2026-12-29. Diff `main...sesion/r1135-caminos`, punta `b0dd3734e`, 5 archivos de producción.

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

El código está bien. Lo único abierto es una sección que falta en la ficha y que impide integrar.

## Hallazgos
1. **Menor. La ficha no tiene `## Revisión de código`** (`production/stories/caminos/historia-041-un-camino-no-se-traza-sobre-una-acequia.md`).
   - `tools/comprobar-historia.ps1 -Rama sesion/r1135-caminos` falla por esto, e `integrar.ps1` no integra una historia `Implementada` sin esa sección.
   - **Arreglo**: escribirla en la rama citando este informe. Cabe en la vía corta.

## Qué se ha comprobado
- **Filtro sin modelo**: `comprobar-premisas.ps1` sobre la rama, sin hallazgos. `comprobar-deuda.ps1`: una EXACTA, TD-497 (abajo).
- **Pruebas en la punta de la rama** (Debug): rápidas de `Roads` y `SessionRoadOverDitch`, 1619 superadas y 1 omitida; rápidas de `Presentation`, 3749 de 3749, dos veces. No he repetido las lentas ni el hash con río: valen los de la ficha.
- **Mismo motivo en el plano y en el manejador**: los dos usan `RoadPlanEvaluator`, y la captura lee `IsColumnLocked` (`CaptureTerrainReader.cs:29`). La región pedida ya incluye media anchura y las uniones (`RoadPlanController.cs:260`).
- **Mover un nodo** también lo rechaza: `EditRoadHandlers.cs` valida con el mismo evaluador. No tiene test propio; no lo cuento como defecto porque no hay código nuevo en ese camino.
- **Planos defectuosos**: la comprobación corre ahora también en planos no construibles. Probados con un test desechable un trazo que sale del mapa, uno fuera entero y uno más corto que la separación de nodos, con ancho mínimo y máximo: ninguna excepción y el motivo de siempre.
- **Coste**: en un mapa de 32×32 celdas, la pasada nueva tarda como mucho 0,21 ms de una evaluación de 1,34 ms (diagonal entera, Release). Crece con las celdas de la franja.
- **Especificación**: `obras-hidraulicas`, regla 10. La pasarela queda libre, también sus pilares, y eso encaja con «no es afectada por la acequia».

## Lo que queda apuntado
- **TD-497** (`RoadPlanEvaluator.cs` pasa de 400 líneas; la rama suma 19 y llega a 474). Es un refactor M que ya tiene historia: herramientas-de-trazado 090, `Lista`. No cabe en esta.
- La fila 041 de `production/epics/caminos.md` sigue en `Lista`: la cambia la principal al integrar.

## Hallazgo de main, aparte del veredicto
**Medio. `RoadToolFeedTests.AFrameWithMarks_AndNothingNew_AllocatesNothing` depende del orden de los tests** (`tests/Presentation.Tests/Tools/RoadToolFeedTests.Erase.cs:124`).

**No lo rompieron la 017d ni la 017e.** Desde `bateria-g` (`ca9b88492`) no ha cambiado nada en `src/Presentation/Tools` ni en ese test. El defecto está desde que se escribió: `a31cb48b9` (test) y `6c09ba9af` (código), herramientas-de-trazado 145, 2026-12-27.

- **Causa**: el test calienta con un solo fotograma (línea 127). En él algo ha cambiado, y la comparación de `RoadToolFeed.cs:345-347` se corta antes de comparar `_shownMarks == marks` entero. La primera comparación completa de `ShownMarks` (`RoadToolFeed.cs:373`) cae ya dentro de la medida. Los 368 bytes salen una sola vez por proceso; lo más probable es que sean los `EqualityComparer<T>.Default` de sus campos (no lo he aislado con un perfil).
- **Por qué unas veces pasa**: si otro test de la clase ha hecho antes esa comparación, ya no reserva nada. El orden cambia con la carpeta del ensamblado: los mismos binarios, copiados a cuatro carpetas, lo ejecutaron en las posiciones 8, 24, 41 y 65, y en este worktree sale siempre en la misma. Eso explica que en el de r1135 falle también con el código de `main`; es deducción, no he ejecutado nada allí.

| Ejecución | Resultado |
|---|---|
| El test solo, `main` `f6fad27da`, 3 veces | Falla siempre, 368 bytes |
| Rápidas de `Presentation`, `main`, en este worktree | 3747 de 3747 |
| El test solo, con un segundo fotograma antes de medir | Pasa |

- **El juego no reserva memoria en cada fotograma**: son 368 bytes en total en 100 fotogramas.
- **Arreglo**: repetir `_feed.Frame(toolOpen: true);` tras la línea 127, con un comentario que diga por qué. Es solo de test y cabe en la vía corta. Los otros dos tests de memoria de la clase (`RoadToolFeedTests.cs:210` y `:562`) pasan solos.
- **Destino propuesto**: que la principal lo arregle en `main`, o en esta misma rama junto al hallazgo 1.

## Repaso corto de la principal (2026-12-29)
Commits `1ae1e512f` y `0b1e084a3`: segundo fotograma comentado en el test y sección escrita en la ficha. Hallazgo 1 cerrado y hallazgo de main corregido.
