# Historia 056: Cálculo incremental de las piezas del plano

> **Épica**: herramientas-de-trazado · **Estado**: Bloqueada (r1014, 2026-12-27: medida hecha, no cabe en 5 archivos por CA-H056-7; ver «Medida previa»; espera el reparto de la principal); criterios revisados por `qa-tester` (r792) · **Capa**: Núcleo (geometría de caminos, sin Godot) · **Tipo**: Lógica · **Estimación**: M (Opus)
> **Origen**: M4 de `production/informes/revisiones/previa-r434-caminos-038.md` y CA-H038-10. Con una calle de 1 km cruzada por 17 sendas y dos T fundidas (18 uniones) el p95 de `RoadPlanPieces.Of` es de **4,5 ms** (dos ejecuciones, máquina con otra sesión), más del doble de los 2 ms de ADR-0016 D6; con 38 quiebros y 2 uniones, 2,2 ms. El plano se recalcula entero en cada movimiento del cursor.
> **Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 11 («el fantasma sigue el cursor») · **ADR**: ADR-0016 D6 (aprobado)

## Criterios de aceptación
- [ ] CA-H056-1: en el plano de `PiecesOfAStreetOf1KmWithItsCrossingsAndAFusedJunction_AreMeasured` (18 uniones), el trazo en curso es el último añadido (la segunda T) y se mueve su extremo libre: 5 movimientos de calentamiento y 100 medidos, cada uno a una posición distinta; p95 ≤ 2 ms (ADR-0016 D6). El límite es una constante del test que cita ADR-0016 D6 (previa r478, d1): no hay clave en `data/`. Se mide sin otra sesión compilando y se etiqueta `Slow` solo si tarda más de 10 s. Fallo inicial: con la caché delegando en `RoadPlanPieces.Of`, la aserción del p95.
- [ ] CA-H056-2: el resultado incremental es idéntico al de `RoadPlanPieces.Of` sobre el plano entero: `Vertices`, `Border` y cada pieza (`Kind`, `Id`, `Index`, `Contour`, `Section`, `ChangesExisting`) iguales elemento a elemento y en el mismo orden (el hash I7 no basta: no lleva identificadores y redondea), en una secuencia con semilla fija de al menos 200 movimientos y altas de trazo. Incluye añadir, mover, deshacer, quitar un trazo que no es el último, un plano que cruza un camino construido y dos uniones que se funden y se separan. Nace en verde con la caché delegando.
- [ ] CA-H056-3: en el plano de CA-1, mover el extremo libre de la segunda T recalcula solo su unión fundida (con los trazos y vecinos que se funden en ella, cierre de M1 de la 038); las 17 uniones de las sendas suman 0 en el contador. Fallo inicial: el contador da 18.
- [ ] CA-H056-4: sin estado oculto entre llamadas que cambie el resultado: dos instancias con la misma secuencia dan el mismo hash I7, y reiniciar la caché no cambia el resultado.

- [ ] CA-H056-5a (lo que pide la 076): la caché es por **tramo del plano comparado por valor** (no por trazo de la herramienta): dos planos con tramos iguales en valor, pero objetos distintos, recalculan 0 tramos.
- [ ] CA-H056-5b: un contador de pares de tramos comparados en detalle no incluye ningún par con cajas envolventes disjuntas.
- [ ] CA-H056-5c: el p95 de CA-1 se cumple también con el zigzag de `PiecesOfAPlanOf1KmAnd40Nodes_AreMeasured` partido a mano en 39 tramos, moviendo el último punto (sin esperar a la 079).
- [ ] CA-H056-6: con la misma caché y el mismo plano, si entre dos llamadas cambia la red (se construye, divide o retira un tramo que el plano cruza) o se pasa otro lector u otras reglas, el resultado es el de `RoadPlanPieces.Of` con la red nueva. `[PREGUNTA: aplicada la recomendada: el cambio se detecta comparando por valor los tramos cercanos y sus ejes; exponer la revisión en `IRoadNetworkReader` sería un sexto archivo]`
- [ ] CA-H056-7 (previa r802 de la 068): un arco es un solo tramo, así que la caché por tramo no lo ayuda cuando es el que se mueve. En el plano de `PiecesOfALongArc_AreMeasured` (semicírculo de 200 m de radio, ancho 4 m), y en otro con un arco que pasa junto a sí mismo (`CutVertex` recorre todas las parejas en cada corte, caso sin medir), se mueve un extremo en 100 posiciones: p95 ≤ 2 ms (ADR-0016 D6), o la historia para y lo dice con los números. Punto de partida (068, Release): 8,1 ms el semicírculo.

## Archivos
Producción: **5** (recontados contra `main` `5ca75e99c`; es el tope).
1. `src/Simulation/Roads/RoadPlanPiecesCache.cs` (nuevo: la instancia incremental, pública para que `PlanGhostCutter` guarde una, y sus contadores de tramos, piezas, uniones y pares comparados).
2. `src/Simulation/Roads/RoadPlanPieces.cs` (`PiecePartition`, `:194-393`: reutiliza tiras y quiebros, `AddStrip` `:254` y `AddBendPlatforms`/`BendAt` `:293`, `:368`).
3. `src/Simulation/Roads/RoadPlanJunctions.cs` (`PlanJunctionSet`, `:152-557`: recibe los cruces ya calculados).
4. `src/Simulation/Geometry/CompoundJunction.cs` (`Merge`, desde `:68`: hoy redibuja todos los cruces).
5. `src/Simulation/Roads/RoadPlanTopology.cs` (`RoadPlanGraph`, desde `:158`: cruces entre tramos, con descarte por caja; las cajas de los ejes ya se hacen una vez por plano, `d2f6b581a`, comprobar cuánto queda de CA-H056-5b).

El sitio donde la herramienta guarda la caché (`PlanGhost.cs`) es de la 076, no de esta. `RoadPlanEvaluator.cs` no se toca: lo nuevo en `PlanJunctionSet` y `RoadPlanGraph` es opcional. **Primer paso:** volver a medir (los 4,5 ms son de antes de la 079 y la 079b) y qué parte se lleva cada uno de los archivos 3-5 y `RoadPlanRamps.cs` (rampas, posterior a la ficha); el que no pese se deja fuera, y `RoadPlanRamps.cs` puede ocupar su hueco. Si hace falta un sexto, o CA-H056-1 no se cumple, la historia para y lo dice con los números.

## Dependencias
Depende de: 038, 074, 078, 079b y 079c (Hechas). Desbloquea: 076. En serie con la 083 (mismos archivos: `RoadPlanJunctions.cs` y `RoadPlanPieces.cs`), que no depende de esta. La pasada de `qa-tester` que pide `sesiones.md` para historias de núcleo la hizo r792. La 040 puede construirse antes: pinta con el cálculo completo y esta historia lo acelera sin cambiar su resultado.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A: no se monta en la raíz)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Medida previa (r1014, 2026-12-27, `main` `2016fca58`)
Sin código de producción: la historia para en su primer paso, como pide «Archivos». Medido en Release con un test temporal (borrado), moviendo el extremo libre 2 cm por paso, **con otra sesión compilando y pasando tests**: las cifras absolutas están infladas y varían más del doble de una ejecución a otra. Vale el reparto; CA-H056-1 hay que medirlo en reposo.

**Por fases, p50 en ms** (proceso ya caliente: 40 movimientos previos; la ejecución menos cargada; la espiral, en otra más cargada):

| Plano | Topología (`Resolve`) | Resto de `RoadPlanGraph` | `PlanJunctionSet` (de ello, un `Merge`) | Tiras y piezas | Total p50 / p95 |
|---|---|---|---|---|---|
| Calle de 18 uniones (CA-1) | 0,15 | 0,04 | 1,17 (0,56) | 0,23 | 1,61 / 2,44 |
| Zigzag de 39 tramos (CA-5c) | 0,52 | 0,04 | 0,72 (0,25) | 0,16 | 1,46 / 2,17 |
| Semicírculo, 257 vértices (CA-7) | 0,53 | 0,01 | 0,22 | 1,45 | 2,22 / 2,65 |
| Arco junto a sí mismo, 545 vértices (CA-7) | 7,12 | ~0 | sin medir | 11,96 | 19,61 / 27,89 |

- **`RoadPlanRamps.cs` no pesa:** `RoadPlanPieces.Of` no lo llama (solo el evaluador). Fuera.
- **CA-H056-7 no cabe.** El tiempo del arco está en bucles sobre todas las parejas, en clases que no son de la lista, y mover el extremo cambia todos los vértices, así que la caché no lo evita:
  - `AxisSelfOverlap.CutVertex`: 1,05 ms en el semicírculo y 7,30 ms por pasada en el arco junto a sí mismo (`AxisSelfOverlap.cs`).
  - La topología del trazo, 0,53 y 7,12 ms; por lectura del código, `SelfCrossings` (`SectionResolver.cs`).
  - `StripRings.Simple`, 0,30 y 1,31 ms; por lectura del código, `JunctionOverlap.AreClear` (`JunctionOverlap.cs`).
- **Recuento:** CA-H056-1 a 6 piden los 5 de la lista (la caché, y `CompoundJunction` porque CA-3 cuenta uniones no recalculadas). CA-H056-7 añade al menos `SectionResolver.cs` y `AxisSelfOverlap.cs`, y probablemente `JunctionOverlap.cs`: **7 u 8 archivos**.
- **CA-H056-1, tal como está escrito, mide sobre todo la compilación del programa.** Con 5 movimientos de calentamiento y un proceso por plano (rango de tres ejecuciones, con carga):

| Plano | p50 normal | p50 con `DOTNET_TieredCompilation=0` |
|---|---|---|
| Calle de 18 uniones | 8,4-14,8 | 1,7-2,9 |
| Zigzag de 39 tramos | 6,7-9,6 | 2,1-4,7 |
| Semicírculo | 5,0-6,3 | 3,2-5,0 |
| Arco junto a sí mismo | 10,6-16,4 | 13,8-21,7 |

  La caché puede no bastar para el p95 con ese calentamiento. No se ha comprobado: no hay caché escrita.

### Reparto propuesto
1. **056 (esta), CA-H056-1 a 6, los 5 archivos de la lista.** Sale CA-H056-7.
2. **056b nueva, CA-H056-7:** `SectionResolver.cs`, `AxisSelfOverlap.cs` y `JunctionOverlap.cs` (más `StripParts.cs` si hace falta). Descartar parejas lejanas por cajas de grupos de cuerdas, con el mismo resultado exacto. Es independiente de la caché y puede ir antes o después. Hay que comprobar si 2 ms son alcanzables en el arco junto a sí mismo: hoy tarda unas diez veces más, medido con carga.
3. `[PREGUNTA: recomendada: subir el calentamiento de CA-H056-1, 5c y 7 de 5 a 200 movimientos]` Mide el juego ya en marcha, que es lo que limita ADR-0016 D6. La lentitud de los primeros movimientos al abrir la herramienta sería otro asunto, de la 076.

### Notas de diseño para quien la retome
- Una unión sin caminos encimados (`OnTop`) y sin vecinas que los tengan se dibuja igual aunque cambie el corte de la vecina: solo depende de sus nodos y de si hay sitio para los dos cortes. Eso permite que las 17 sendas sumen 0 en CA-H056-3. Con caminos encimados hay que rehacer el borrador, porque `ShareBorders` y `JoinFarEnd` modifican sus `BranchAxis`.
- `BranchChains.NeedOf` vuelve a calcular `CoreRadius` de cada nodo en cada llamada (`CurveBranches.cs`, fuera de la lista): es un coste que la caché no quita.
