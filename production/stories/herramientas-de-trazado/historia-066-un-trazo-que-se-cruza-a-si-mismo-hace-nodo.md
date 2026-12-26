# Historia 066: Un trazo que se cruza a sí mismo hace nodo

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-26)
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
- [ ] CA-H066-3 (no regresión; no necesita fallo inicial, porque hoy ningún trazo se compara consigo mismo y ya pasa: el fallo inicial lo da CA-H066-1): el trazo en U `(0,0)→(20000,0)→(20000,3000)→(0,3000)`, que pasa a 3000 mm de sí mismo sin cortarse, **no** da nodo propio (queda para la 065a); el quiebro de 90° `(0,0)→(20000,0)→(20000,20000)` no da nodo en `(20000,0)` (cuerdas contiguas); y el cuadrado cerrado `(0,0)→(30000,0)→(30000,30000)→(0,30000)→(0,0)` no da nodo en `(0,0)` (primera y última cuerda). Guarda de N4 (con `min_node_spacing_m` de `data/logistics/roads/limits.jsonc`, 2 m hoy): con el tramo existente N`(0,0)`→M`(20000,0)`, el trazo libre `(-9000,-10000)→(11000,10000)` corta N→M en `(1000,0)`, a 1000 mm de N (`Crossings` da N allí), y pasa a 707 mm de N con pie en `(500,-500)` (`PassedNodes` da N allí, a otra distancia de la misma cuerda): da **una sola** parada en N, `[S, N, E]`, nunca `[S, N, N, E]`; si se fija con otro espaciado, se escalan las cotas para que corte el tramo a menos del espaciado de N.
- [ ] CA-H066-4: la α abierta de CA-H066-1 más la recta `(10000,-10000)→(10000,30000)`, que corta la primera cuerda de la α en `(10000,5000)` y la tercera en `(10000,15000)`: la α da 6 paradas `[S, (10000,5000), X, X, (10000,15000), E]` con `X = (20000,10000)`, y la recta 4 `[S', (10000,5000), (10000,15000), E']`; cada cruce entre trazos es un nodo compartido por los dos, y ninguna pasada se pierde por el filtro de paradas repetidas. Fallo inicial (aserción): la α da 4 paradas, sin las dos de X.
- [ ] CA-H066-5: los tests de 038/040/057 siguen en verde; hash del día 1 sin cambios (`b8dd4e089ab7259d` a las 12:00).

## Archivos
Producción (1): `src/Simulation/Roads/RoadPlanTopology.cs` (`SectionResolver`: `_otherAxes`/`PlanCrossings` y el filtro de `:146`).

## Fuera de alcance
Dibujar las piezas con anillo que salen de `Edges` (067); la tira que pasa cerca de sí misma sin cortarse (065a); el imán al propio plano (043).

## Dependencias
- Depende de: 058 integrada (hecho).
- Cadena: **066 → 067** en una sola sesión y rama (comparten `RoadPlanTopology.cs`, y la 066 sola rompe el dibujo de la α); la rama se integra con las dos. La 065a va después, en otra sesión.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (basta el punto del día 1).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Evidencias
**Exigido**: test xUnit antes que la implementación para CA-H066-1 y 4; CA-H066-2 y 3 como guardas; CA-H066-5 por los tests existentes y el hash del día 1.

**Fallo inicial** (`0ad3f968`, `RoadPlanTopologyTests`, 3 de 27 con error):
- CA-H066-1: `Stroke_CrossingItself_PassesTwiceThroughANodeThere(isClosed: False)` en `Assert.Equal()`: «Collections differ», esperado `[(0,0), (20000,10000), (20000,10000), (0,20000)]`, real `[(0,0), (0,20000)]` (2 paradas en vez de 4); `(isClosed: True)` igual, real `[(0,0), (0,0)]`.
- CA-H066-4: `Stroke_CrossingItselfAndAnother_KeepsEveryPass` en `Assert.Equal()`: real `[(0,0), (10000,5000), (10000,15000), (0,20000)]`, la α con 4 paradas sin las dos de X.
- CA-H066-2 y CA-H066-3 (U, quiebro, cuadrado y la guarda N4 `[S, N, E]`) pasan ya antes del cambio, como prevé la ficha: quedan de guarda de la deduplicación.

**Implementación**: `5f9abfa4`. `SelfCrossings` cruza cada cuerda con las no contiguas (`j ≥ i + 2`) y da la parada en las dos; `WithoutRepeats` sustituye al `DistinctBy` global: `ExistingNode` y `OnSection` siguen una sola vez por identidad; un `NewNode` solo se quita si la parada anterior tiene su identidad y no hay eje entre ellas (misma cuerda, o la siguiente con el punto en su vértice común).

**Ajuste de dos tests de generador** (`700a1fdf`, antes de la implementación; `9dfaee8d`, visto en la batería rápida tras ella): `RoadPlanPiecesTests.StrokesWithNeighboursInLineOrTurningBack_NeverThrowAndBuildAsPlanned` (038) y `StraightStrokeTests.GridStrokes_RoundWithoutThrowingWithinTheRadius_AndBuildAsPlanned` (039) generan trazos al azar y suponían «un tramo de dos nodos»; el que se cruza a sí mismo (p. ej. `(100;110)→(110;110)→(80;80)→(110;120)`) ahora tiene nodo y anillo, no se construye como un tramo y se descarta del ensayo. No se toca ninguna aserción. Tras la previa r506 (M1, `974987a1`, `d0f0fa8b`) los descartados pasan igualmente por `Of` y el evaluador sin excepción, y su número queda acotado (123 y 121 de 400; cota 60-160): detalle y arreglo en la ficha 067.

**Verde final** (en `9dfaee8d`): `dotnet test TheGrass.sln --filter "Category!=Slow"`: Presentation **2025 correctas, 0 con error**; Simulation 8883 correctas y 1 con error (el generador de la 039, arreglado en `9dfaee8d` y repasado: `StraightStrokeTests` 18 correctas). `Roads` completo 753 correctas; lentas de `Roads|Geometry` 27 correctas y de `Presentation.Tests` `Tools` 4 correctas. `comprobar-premisas.ps1 -Rama` sin hallazgos. Hash: SimCli `--seed 1 --days 1` → `day=1 time=12:00 step=360 total=b8dd4e089ab7259d`, y `time=24:00 step=1080 total=85298827815ebb70`, iguales que `main`. `dotnet format --verify-no-changes` limpio.

## Revisión de código
Autorrevisión tras el filtro sin modelo (premisas sin hallazgos; batería rápida arriba). La independiente previa a integrar la reparte la principal.
- **Archivos de producción: 1** (`RoadPlanTopology.cs`), el de la ficha.
- **Desvío del texto de la ficha** `[PREGUNTA: aplicada la recomendada]`: el cruce propio cuenta solo si el punto es **interior a las dos cuerdas** (`IsWithinBoth`). Con «cuerdas no contiguas» a secas, los trazos que vuelven sobre su línea de la 038 (r434 n1 y n2: `C→A→B→A→D`, `C→A→B→E→F`) tocaban su propio vértice y daban nodo, y rompían cuatro tests de 038 (CA-H066-5). Consecuencia: un trazo que se cruce **justo por uno de sus vértices** no hace nodo (caso de un clic exacto, improbable sin imán al propio plano, 043). La guarda de «vértice común» de `IsTheSamePass` sigue haciendo falta para los cruces entre trazos (CA-H066-2). La exclusión de la primera y última cuerda de un trazo cerrado queda cubierta por la misma regla (comparten `axis[0]`).
- **Determinismo**: el `HashSet` de `WithoutRepeats` solo se consulta (`Add`), el orden lo da el `OrderBy` previo. `SameFromEitherSide` redondea igual el punto visto desde las dos cuerdas.
- **Coste**: `SelfCrossings` es O(n²) en cuerdas del eje muestreado, como `PlanCrossings` con los otros trazos.
- **Deuda** (`comprobar-deuda.ps1 -Archivos`): EXACTA **TD-468** («no se buscan solapes ni cruces entre tramos del mismo plano»): la parte de **cruces** queda cerrada por esta historia; la de **solapes** (pasar cerca de sí mismo sin cortarse) es la 065a. EXACTA **TD-467** (reutilización por trozo entero) no se toca. Las CARPETA no se ven afectadas.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Aprobada por el usuario el 2026-12-26 sin revisar cada captura ni criterio visual uno a uno (decision suya); lo que falle en sus pruebas manuales saldra como historia nueva. Bateria 2026-12-26-bateria-b (PASS).
