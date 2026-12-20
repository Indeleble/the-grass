# Historia 066: Un trazo que se cruza a sí mismo hace nodo

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista (primera de la cadena 066 → 067, en una sola sesión; después la 065)
> **Capa**: Simulación (topología del plano)
> **Tipo**: Lógica
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-20

## Contexto
**Origen**: la validación visual automática (064) reprodujo `complex_figure_eight`, y el diagnóstico `production/informes/diagnosticos/diagnostico-trazados-complejos-2026-12-20.md` (sesión r501, solo lectura, causa probable) dice que `PlanCrossings` solo compara cada trazo con los ejes de los OTROS (`src/Simulation/Roads/RoadPlanTopology.cs:131` y `:264-281`), así que el cruce de un trazo consigo mismo no da nodo; y el `DistinctBy` global de `:146` borraría la segunda pasada por ese nodo aunque se encontrara. Un trazo abierto en forma de α hoy sale construible sin nodo en su cruce. Es un caso no cubierto de CA-H038-4 (solo habla de dos trazos que se cruzan) y de CA-H040-1/CA-H038-2 (I9).
**Qué hace**: en `PlanCrossings`, cruza también el eje propio, solo entre **tramos no contiguos**: las cuerdas `i` y `j` con `j > i + 1` (nunca una cuerda con la siguiente, que comparten vértice) y, si el trazo es cerrado (`axis[0] == axis[^1]`), sin la pareja de la primera y la última cuerda (`i == 0`, `j == axis.Length - 2`), que comparten ese punto. El cruce da una parada en las dos cuerdas. El `DistinctBy` global se mantiene para las paradas `ExistingNode` y `OnSection`, y solo para las `NewNode` (la única clase que sale de `PlanCrossings`, `RoadPlanTopology.cs:275`) se cambia por quitar solo **dos paradas seguidas con la misma identidad y sin eje entre ellas** (hallazgo N4 del repaso: un mismo nodo existente puede salir dos veces a distancias distintas, de `PassedNodes` en el pie de su proyección y de `Crossings` por `OnSectionOrNode` en el punto de cruce, y conservar las dos daría una pieza N→N): tras el orden por `Chord` y `FromChordStart` (`RoadPlanTopology.cs:141-147`), la segunda se quita si está en la misma cuerda a la misma distancia del inicio, o en la cuerda siguiente (`j == i + 1`) a distancia 0 con la primera al final de la suya (las dos en el vértice común `_axis[i+1]`: el cruce justo en un vértice, una parada por cada cuerda que lo toca). Dos paradas seguidas con la misma identidad **con eje entre ellas** se conservan: es el caso de la α y la pajarita, cuyas dos X (cuerdas 0 y 2) quedan seguidas tras ordenar (hallazgo N1 del repaso).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada); ADR-0016 D4.
**Regresión temporal aceptada dentro de la cadena**: con la 066 sola, la α abierta pasa de una pieza dibujada a `[S, X, X, E]`, y su lazo X→X (`min_ring` 1) sale de `Edges` y **desaparece del dibujo** hasta la 067 (hallazgo M2 de `previa-r501-diagnostico-complex.md`). Por eso la 066 y la 067 van encadenadas en la misma sesión y rama, y la rama no se integra entre las dos; CA-H067-2 lo comprueba.

## Criterios de aceptación
Todas las entradas en mm, sección de 4000 de ancho, sin red. Tests sin Godot en `RoadPlanTopologyTests`.
- [ ] CA-H066-1: la α abierta `(0,0)→(40000,20000)→(40000,0)→(0,20000)` da 4 paradas `[S, X, X, E]` con `X = (20000,10000)` (las dos con la misma identidad `NewNode`), y la pajarita cerrada `(0,0)→(40000,20000)→(40000,0)→(0,20000)→(0,0)` da `[S, X, X, S]`. El evaluador rechaza las dos con `min_ring`. Las dos X salen seguidas tras ordenar (cuerda 0 y cuerda 2, con la cuerda 1 entre ellas): son el caso que el filtro de paradas repetidas **debe conservar**; un filtro de «consecutivas iguales» a secas daría `[S, X, E]` y `[S, X, S]` y falla este criterio. Fallo inicial (aserción): 2 paradas en vez de 4.
- [ ] CA-H066-2: dos trazos que se cruzan **justo en un vértice** del primero, `(0,0)→(20000,0)→(20000,20000)` y `(10000,-10000)→(30000,10000)` (cruce en `(20000,0)`), dan **una sola** parada en ese vértice en el primer trazo (no dos, aunque el cruce sale de sus dos cuerdas) y una en el segundo. Fallo inicial: al quitar el `DistinctBy` global sin la guarda de paradas repetidas sin eje entre ellas, salen dos; si se escribe antes del cambio y ya pasa, el fallo inicial de la historia es CA-H066-1 y este queda como guarda de la deduplicación (se anota en Evidencias).
- [ ] CA-H066-3 (no regresión; no necesita fallo inicial, porque hoy ningún trazo se compara consigo mismo y ya pasa: el fallo inicial lo da CA-H066-1): el trazo en U `(0,0)→(20000,0)→(20000,3000)→(0,3000)`, que pasa a 3000 mm de sí mismo sin cortarse, **no** da nodo propio (queda para la 065); el quiebro de 90° `(0,0)→(20000,0)→(20000,20000)` no da nodo en `(20000,0)` (cuerdas contiguas); y el cuadrado cerrado `(0,0)→(30000,0)→(30000,30000)→(0,30000)→(0,0)` no da nodo en `(0,0)` (primera y última cuerda). Guarda de N4 (con `min_node_spacing_m` de `data/logistics/roads/limits.jsonc`, 2 m hoy): con el tramo existente N`(0,0)`→M`(20000,0)`, el trazo libre `(-9000,-10000)→(11000,10000)` corta N→M en `(1000,0)`, a 1000 mm de N (`Crossings` da N allí), y pasa a 707 mm de N con pie en `(500,-500)` (`PassedNodes` da N allí, a otra distancia de la misma cuerda): da **una sola** parada en N, `[S, N, E]`, nunca `[S, N, N, E]`; si se fija con otro espaciado, se escalan las cotas para que corte el tramo a menos del espaciado de N.
- [ ] CA-H066-4: la α abierta de CA-H066-1 más la recta `(10000,-10000)→(10000,30000)`, que corta la primera cuerda de la α en `(10000,5000)` y la tercera en `(10000,15000)`: la α da 6 paradas `[S, (10000,5000), X, X, (10000,15000), E]` con `X = (20000,10000)`, y la recta 4 `[S', (10000,5000), (10000,15000), E']`; cada cruce entre trazos es un nodo compartido por los dos, y ninguna pasada se pierde por el filtro de paradas repetidas. Fallo inicial (aserción): la α da 4 paradas, sin las dos de X.
- [ ] CA-H066-5: los tests de 038/040/057 siguen en verde; hash del día 1 sin cambios (`b8dd4e089ab7259d` a las 12:00).

## Archivos
Producción (1): `src/Simulation/Roads/RoadPlanTopology.cs` (`SectionResolver`: `_otherAxes`/`PlanCrossings` y el filtro de `:146`).

## Fuera de alcance
Dibujar las piezas con anillo que salen de `Edges` (067); la tira que pasa cerca de sí misma sin cortarse (065); el imán al propio plano (043).

## Dependencias
- Depende de: 058 integrada (hecho).
- Cadena: **066 → 067** en una sola sesión y rama (comparten `RoadPlanTopology.cs`, y la 066 sola rompe el dibujo de la α); la rama se integra con las dos. La 065 va después, en otra sesión.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (basta el punto del día 1).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
