# Historia 067: Nada del plano desaparece del dibujo

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista (tras la 066 y la 065: comparte `RoadPlanPieces.cs` con la 065)
> **Capa**: Simulación (piezas del plano)
> **Tipo**: Lógica + Visual
> **Estimación**: S-M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-20

## Contexto
**Origen**: `complex_figure_eight` (0 piezas), `complex_loop_chords` (el lazo desaparece) y `complex_grid` (hueco sin relleno en un cruce triple) de la validación visual 064; diagnóstico `production/informes/diagnosticos/diagnostico-trazados-complejos-2026-12-20.md`. Causas probables: (a) un trazo que empieza y acaba en el mismo nodo da una sola pieza «anillo» (`min_ring`) y las piezas con anillo se excluyen de `Edges` (`RoadPlanTopology.cs:418-419`), y `RoadPlanPieces` solo hace tiras de `Edges` (`RoadPlanPieces.cs:164-168`): no queda ninguna pieza; (b) tres cruces a 4-6 m se funden en una unión compuesta; si esa unión queda sin piezas, `IsUnderOnePlatform` (`RoadPlanPieces.cs:263-264`) quita igualmente las tiras interiores y las exteriores acaban en escuadra: un hueco sin borde (distinto del de la 065, que deja borde sin relleno). Contradice CA-H038-4.
**Qué hace**: lo que es inconstruible por anillo mínimo se dibuja igualmente (con su motivo `min_ring` en rojo) y una unión compuesta que queda sin piezas no se lleva las tiras que la rodean. Decisión `[PREGUNTA: aplicada la recomendada]`: el 8 sigue siendo inconstruible, pero se dibuja con su motivo; la regla de los tres nodos de un anillo no cambia.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada); ADR-0016 D4. Orden: **058 → 066 → 065 → 067**. CA-H065-4 (el «ojo») remite a CA-H067-2.

## Criterios de aceptación
- [ ] CA-H067-1: el cuadrado cerrado de 30 m `(0,0)→(30000,0)→(30000,30000)→(0,30000)→(0,0)` mm da al menos una pieza dibujable y el evaluador lo rechaza con `min_ring` (test sin Godot; fallo inicial: 0 piezas).
- [ ] CA-H067-2: tres rectas `(0,0)→(40000,0)`, `(18000,-20000)→(18000,20000)` y `(9000,-16000)→(30000,12000)` (triángulo de 3, 4 y 5 m) no dejan hueco sin borde: la unión compuesta tiene piezas o las tiras no se retiran (test del área cubierta). Si el motivo por el que la unión queda sin piezas (no verificado) pide otro arreglo, se anota en la ficha y se escala.
- [ ] CA-H067-3: la pajarita cerrada (de la 066) se dibuja entera con su motivo; el plano de la rejilla de `complex_grid` coincide con las piezas esperadas.
- [ ] CA-H067-4: hash del día 1 sin cambios (`b8dd4e089ab7259d` a las 12:00).
- [ ] CA-H067-5 (captura, la revisa el usuario o el escenario automático de la 064): `complex_figure_eight`, `complex_loop_chords` y `complex_grid` dibujan lo trazado.

## Archivos
Producción (2, a recontar contra `main`): `src/Simulation/Roads/RoadPlanTopology.cs`, `src/Simulation/Roads/RoadPlanPieces.cs` (y, si el dibujo del anillo lo pide, `src/Presentation/Tools/PlanMarkModel.cs`).

## Fuera de alcance
El imán al propio plano (043: `ToolOptions.Magnet` no se lee en ningún sitio); el cruce consigo mismo (066); la tira que pasa cerca de sí misma (065).

## Dependencias
- Depende de: 066 y 065 integradas (`RoadPlanPieces.cs`).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (basta el punto del día 1).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
