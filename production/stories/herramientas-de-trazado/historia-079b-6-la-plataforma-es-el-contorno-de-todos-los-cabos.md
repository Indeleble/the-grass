# Historia 079b-6: La plataforma es el contorno de todos los cabos sueltos juntos

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Implementada
> **Rama**: sesion/r820-079b
> **Capa**: Base (geometría)
> **Tipo**: Lógica
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-26

## Contexto
**Origen**: hallazgos M5, m3, m4 y m5 de `production/informes/revisiones/previa-r820-079b.md` (tercera ronda, rama `sesion/r827-previa-r820`). La 079b-4 resolvía los cabos de dos en dos: con tres faltaba la punta del central, y quedaba una cuña de hasta 6 cm.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 11. **Requisitos**: TR-trazado-012
**ADR**: ADR-0016 (aprobado), D4 y D8. No cambia: una plataforma por unión; el tramo cubierto no tiene tira.
**Ensamblado**: Simulation · **APIs de Godot**: ninguna

## Regla
Cuando el corte de un cabo suelto no cabe en él:
1. La plataforma es el contorno común de las bandas de los cabos que se quedan sin tira, el arranque de los caminos que siguen, las esquinas que caben entre ellos y la calle entre nodos de una unión fundida.
2. Cada tira empieza pasado todo lo que la plataforma ocupa en su camino.

En cualquier unión fundida, tenga o no cabos:
3. Dos caminos de nodos distintos que solo dejan de ser paralelos por el redondeo de sus extremos se tratan como paralelos: hasta 3 mm entre los dos.
4. La plataforma cubre entera la calle que une dos nodos fundidos, también cuando los dos caminos vecinos forman ángulo.

## Criterios de aceptación
Tests en `CurveNodeBesideACrossingTests` (`.LooseEndSweep.cs` y `.LooseEnds.cs`). Cada barrido toma las combinaciones que las reglas admiten con caminos largos y exige que con cabos se dibujen y cubran lo mismo, salvo 20 mm en los bordes de cada banda.
- [x] CA-H079b6-1 (M5): de uno a cinco cabos vecinos, de 20° a 90°, con las parejas de anchos de 1,5 y 4 m, de 2 a 4 m de largo, y con cero a tres caminos más. — `AnyNumberOfLooseEnds_ArePartOfThePlatform`
- [x] CA-H079b6-2: cabos y caminos alternados, cinco en total, con anchos distintos. — `LooseEndsAmongRoads_ArePartOfThePlatform`
- [x] CA-H079b6-3 (m5): unión fundida de dos nodos, con cualquier reparto de cabos entre sus cuatro caminos, también los cuatro (m7). — `LooseEndsOfAFusedJunction_ArePartOfThePlatform`
- [x] CA-H079b6-4 (m3): el margen `WedgeMm` (70 mm) desaparece; vale el de 20 mm para todos. — `AssertStubsAreCovered`
- [x] CA-H079b6-5 (m4): el barrido de dos cabos incluye 20° y 25° con 1,5 m. — `TwoLooseEndsSideBySide_ArePartOfThePlatform`
- [x] CA-H079b6-6 (M6): con bandas casi iguales, el contorno solo gira en vértices de las bandas o donde se cruzan dos de sus bordes. Es lo que distingue un corte único de uno por rondas. — `PlatformOutlineTests`
- [x] CA-H079b6-7 (m6): sin cabos, dos caminos casi paralelos, abriéndose o cerrándose hasta 3 mm, tienen la esquina de los paralelos (±1 mm). — `Merge_RoadsParallelButForTheRounding_HaveTheCornerOfParallelOnes`
- [x] CA-H079b6-8 (regla 4): sin cabos y desde 4 mm, abriéndose (hasta 30°) o cerrándose (hasta 2°), la unión se dibuja y cubre la calle entre los nodos. — `Merge_RoadsSideBySideAtAnAngle_CoverTheRoadBetweenTheirNodes`

## Archivos (6)
En `src/Simulation/Geometry`: `PlatformOutline.cs` (nuevo), `LooseEnds.cs`, `JunctionBuilder.cs`, `SideBySideRoads.cs`, `BranchAxis.cs` y `CompoundJunction.cs`.

## Dependencias
Depende de la 079b-4, en esta misma rama.

## Qué cambia en el hash, la huella y el soak
Solo las piezas de uniones con un cabo corto y las uniones fundidas (reglas 3 y 4). El guardado no cambia.

## Evidencias
**Fallo inicial**: la primera sesión se cortó y no dejó anotado el fallo previo a implementar. Con la implementación a medias, tres causas vistas fallar por aserción:
- `LooseEndsAmongRoads`: `9 of 405 … not drawn`. La esquina y el corte, a 1 mm por redondeo.
- `LooseEndsOfAFusedJunction`: `137 of 2450 … 80° left out 200 mm along, 730 mm beside` y `not drawn`. Caminos casi paralelos, cortes nivelados más allá del cabo y arranque de un camino sobre la tira de otro.
- `AnyNumberOfLooseEnds`: `System.OutOfMemoryException` en `PlatformOutline.OuterWalk`. El recorrido no acababa si quedaban aristas superpuestas; es lo que agotó la memoria. Ahora se corta hasta que no queda ninguna, y cada corte deja trozos más cortos, así que termina (sustituido en la cuarta previa, abajo).

El margen de 20 mm se aplicó también al arranque de la banda (antes se miraba el punto justo en la línea del nodo).
**Cuarta previa (M6, m6, m7)**. Fallos iniciales, por aserción:
- M6, el caso de 318 rondas: `(-1771,1118), one of 356 vertices, is no meeting of two edges`. En vez de un tope de rondas, ya no hay rondas: cada arista se corta una sola vez, por las celdas de la rejilla que atraviesa (*snap rounding*), y los trozos no vuelven a cruzarse. El recorrido lanza `InvalidOperationException` si pasa de dos pasos por arista, en vez de agotar la memoria.
- Regla 4, defecto anterior a la rama que sacó el test de m6: 9 de 9 fallan. Pasados los 3 mm, la plataforma perdía 75 cm de la calle entre nodos (`500000` donde se espera `499251` o menos), y abriéndose 20° decía `overlap` aunque cabían.
- m6 y m7 (`<=` en el barrido) son guardas: ya pasaban.

**Verde final** (`fa41a74e`): `Roads` y `Geometry`: 1.947 rápidas y 38 lentas pasan, 5 omitidas. Rápidas de `TheGrass.sln`: 12.271 pasan (9.783 de Simulation y 2.488 de Presentation), 0 fallan, 5 omitidos. Build sin warnings, formato limpio, `comprobar-premisas.ps1` sin hallazgos. SimCli Release, semilla 1, día 1 12:00: `85950f9b58720786`, sin cambios.

**Captura:** pendiente; la sesión no tiene ventana. Qué mirar: tres cabos cortos vecinos en un cruce, con la punta del central dibujada.

## Revisión de código
Autorrevisión (2026-12-26); falta el repaso del revisor independiente. Todo se decide en enteros (`Predicates`, `Exact`) y el diccionario de `OuterWalk` solo se consulta, no se recorre. `JunctionOverlap.IsPartition` sigue comprobando el resultado.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
