# Historia 079b-6: La plataforma es el contorno de todos los cabos sueltos juntos

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-26)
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
4. La plataforma cubre entera la calle que une dos nodos fundidos, con cualquier ángulo, ancho y distancia: es siempre el contorno común de la regla 1, tenga o no cabos.
5. Cada camino tiene con la calle entre los nodos la misma esquina que tendría en cualquier otro nodo, haga lo que haga el otro. Dos caminos de nodos distintos solo tienen además una esquina entre ellos si toca a los dos pasada la calle; si ahí el camino se aleja, no redondea más de lo que ya ha pasado del nodo. Así la plataforma no sale de las bandas, las esquinas y la calle.

## Criterios de aceptación
Tests en `CurveNodeBesideACrossingTests` (`.LooseEndSweep.cs` y `.LooseEnds.cs`). Cada barrido toma las combinaciones que las reglas admiten con caminos largos y exige que con cabos se dibujen y cubran lo mismo, salvo 20 mm en los bordes de cada banda.
- [x] CA-H079b6-1 (M5): de uno a cinco cabos vecinos, de 20° a 90°, con las parejas de anchos de 1,5 y 4 m, de 2 a 4 m de largo, y con cero a tres caminos más. — `AnyNumberOfLooseEnds_ArePartOfThePlatform`
- [x] CA-H079b6-2: cabos y caminos alternados, cinco en total, con anchos distintos. — `LooseEndsAmongRoads_ArePartOfThePlatform`
- [x] CA-H079b6-3 (m5): unión fundida de dos nodos, con cualquier reparto de cabos entre sus cuatro caminos, también los cuatro (m7). — `LooseEndsOfAFusedJunction_ArePartOfThePlatform`
- [x] CA-H079b6-4 (m3): el margen `WedgeMm` (70 mm) desaparece; vale el de 20 mm para todos. — `AssertStubsAreCovered`
- [x] CA-H079b6-5 (m4): el barrido de dos cabos incluye 20° y 25° con 1,5 m. — `TwoLooseEndsSideBySide_ArePartOfThePlatform`
- [x] CA-H079b6-6 (M6): con bandas casi iguales, el contorno solo gira en vértices de las bandas o donde se cruzan dos de sus bordes. Es lo que distingue un corte único de uno por rondas. — `PlatformOutlineTests`
- [x] CA-H079b6-7 (m6): sin cabos, dos caminos casi paralelos, abriéndose o cerrándose hasta 3 mm (1 y 3 mm con 4 m de largo, 3 mm con 20 m), tienen la esquina de los paralelos: los mismos vértices, cada uno a ±2 mm en X y en Z. — `Merge_RoadsParallelButForTheRounding_HaveTheCornerOfParallelOnes`
- [x] CA-H079b6-8 (regla 4): sin cabos y desde 4 mm, abriéndose (hasta 30°) o cerrándose (hasta 2°), la unión se dibuja y cubre la calle entre los nodos. — `Merge_RoadsSideBySideAtAnAngle_CoverTheRoadBetweenTheirNodes`
- [x] CA-H079b6-9 (M7, M8): dos T fundidas, un camino grado a grado de 30° a 150° y el otro cada 6° (al mismo lado y a lados opuestos), con todos los anchos de 1,5 y 4 m, cada 0,5 m desde 2 m hasta que los nodos dejan de fundirse; también con cabos de 2 y 3 m y con la calle principal doblada 20° o 40° en los nodos. En cada plano dibujado: no falta suelo de ningún camino ni de la calle (el punto medio de cada banda está dentro y ninguna arista del contorno entra en una banda) y no sobra plataforma (el inicio y el punto medio de cada arista están en una banda, alrededor de un nodo o entre dos caminos a menos de dos tangentes máximas). Margen de 5 mm. Además, el cambio de superficie de un grado al siguiente no se aparta más de 0,15 m² de los cambios anterior y posterior. **Ese salto no se mira** en los planos donde los dos caminos laterales van al mismo lado de la calle y se cierran (el del oeste forma con la dirección este un ángulo menor que el del este): se montan uno sobre otro y el suelo que comparten cambia deprisa. Tampoco se mira sin cuatro planos dibujados seguidos. Un plano sin dibujar solo es fallo si queda una sola unión, la calle es recta y los dos caminos van al mismo lado, sin cerrarse y con sitio para sus anchos; cada barrido exige además más de 45.000 planos dibujados. — `FusedJunctionCoverTests`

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

**Quinta previa (M7)**. Fallos iniciales, por aserción (`FusedJunctionCoverTests`, 11 de 13): 90°/130° a 3 m, `Expected: 0, Actual: 39` puntos sin cubrir; 120°/136°, 62; 90°/135° a 4 m, 165. En el barrido fallan 95, 228, 260 y 422 planos (a 2, 3, 4 y 6 m), algunos por `not drawn` con sitio de sobra. En vez de ampliar la regla de la esquina a más ángulos, se quita (`ClearOfTheRoadBetween`): toda unión fundida usa el contorno común, que ya incluye la calle entre nodos. La esquina de dos caminos que se abren, que se cruzan por detrás de la calle, no pasa de la línea entre los nodos.

**Sexta previa (M8, m8)**. Fallo inicial, por aserción (`6423abce` sobre el código de `dc358d89`, 20 de 26 fallan): los tres planos de M8 dan `Expected: null, Actual: "to spare (3774, -1248)"`, `(7240, -1816)` y `(9294, -3152)`. La propiedad conjunta sacó además defectos que ninguna ronda había visto:
- **Saltos** de hasta 5 m² al pasar un grado de ser paralelos.
- **Suelo sin cubrir** con dos caminos paralelos montados uno sobre otro: `left out by the edge from (1000, -1732) to (2442, -750)`.
- **Uniones sin dibujar** con sitio: el borde de la calle cruzaba la punta del cabo y el corte solo miraba sus dos lados.

La causa común era la esquina única entre dos caminos que no comparten nodo. Se cambia por la regla 5 y se quita `KeptOffTheFarSide`, la proyección que dejaba la lengüeta: sin ella pasan los mismos barridos. Cambia una forma: dos caminos paralelos tienen ahora sus esquinas redondeadas con la calle, antes rectas; el test de CA-H079b6-7 compara con los paralelos exactos.

**Verde final de la cuarta previa** (`fa41a74e`): `Roads` y `Geometry`: 1.947 rápidas y 38 lentas pasan, 5 omitidas. Rápidas de `TheGrass.sln`: 12.271 pasan (9.783 de Simulation y 2.488 de Presentation), 0 fallan, 5 omitidos. Build sin warnings, formato limpio, `comprobar-premisas.ps1` sin hallazgos. SimCli Release, semilla 1, día 1 12:00: `85950f9b58720786`, sin cambios.

La batería sacó además un contacto que el corte no veía, `ParallelRoadsOneOfWhichBends_ArePartitionedOrOverlap`: `edges … (101224,95426)-(100928,93743) and (101040,94378)-(101043,94397) meet`. Dos caminos pegados, uno de los cuales gira: ahora el corte llega hasta donde se separan.

**Verde final** (`2599c0f8`): lentas de `Geometry` y `Roads`, 55 pasan (Release). Rápidas de `TheGrass.sln`: 12.280 pasan (9.792 de Simulation y 2.488 de Presentation), 0 fallan, 5 omitidas. Build sin warnings, formato limpio en `Geometry`, `comprobar-premisas.ps1` sin hallazgos. SimCli Release, semilla 1, día 1 12:00: `85950f9b58720786`, sin cambios.

**Verde final de la quinta previa** (`cb8381a0`): lentas de `Geometry` y `Roads`, 42 pasan (en `6bd41aac`; las 22 de uniones, repetidas en `cb8381a0`). Rápidas de `TheGrass.sln`: 12.280 pasan (9.792 de Simulation y 2.488 de Presentation), 0 fallan, 5 omitidas. Build sin warnings, formato limpio en `Geometry`, `comprobar-premisas.ps1` sin hallazgos. SimCli Release, semilla 1, día 1 12:00: `85950f9b58720786`, sin cambios.

**Captura:** pendiente; la sesión no tiene ventana. Qué mirar: tres cabos cortos vecinos en un cruce, con la punta del central dibujada; y dos caminos paralelos a 3 m sobre la misma calle, con sus esquinas redondeadas.

## Revisión de código
Sexta previa: cambian solo `LooseEnds.cs` y `JunctionBuilder.cs`. `LooseEnds.cs` queda en unas 360 líneas (orientativo, 300): partirlo sería el séptimo archivo de la historia y queda para geometria-compartida 029 (la principal le añade el criterio); `JunctionBuilder.cs` ya tiene destino en TD-213 y TD-247 (geometria-compartida 027 y 029).
Quinta previa: el arreglo quita más reglas de las que añade; la decisión sigue en enteros.
Autorrevisión (2026-12-26); falta el repaso del revisor independiente. Todo se decide en enteros (`Predicates`, `Exact`) y el diccionario de `OuterWalk` solo se consulta, no se recorre. `JunctionOverlap.IsPartition` sigue comprobando el resultado.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Aprobada por el usuario el 2026-12-26 sin revisar cada captura ni criterio visual uno a uno (decision suya); lo que falle en sus pruebas manuales saldra como historia nueva. Bateria 2026-12-26-bateria-b (PASS).
