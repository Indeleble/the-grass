# Historia 078: La red, las piezas y la edición admiten nodos de curva (tests de cruce)

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista (diseñada por r588; P4 decidida por el usuario el 2026-12-22; huecos de `qa-tester` cerrados por r600 el 2026-12-22)
> **Capa**: Núcleo (`Simulation.Roads`, sin Godot)
> **Tipo**: Integración (tests de cruce, con un arreglo previsto en las piezas: CA-H078-2)
> **Estimación**: M (Opus)
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-22

## Contexto
**Origen**: C1 del informe de impacto del 2026-12-21, puntos 1, 6 y 9 de su revisión técnica. Un nodo de curva es un nodo de **dos ramas tangentes** entre dos tramos del mismo plano. El formato del comando no cambia: el plano trae un `RoadPlanSection` por tramo y `BuildRoadHandler` ya crea un nodo en cada extremo de tramo (`BuildRoadHandler.cs:60-71`, `AddNodes`); dos tramos que acaban en el mismo punto comparten nodo por `RoadStop.Identity` (`RoadPlanTopology.cs:30`). Lo que no está probado es qué hacen con ese nodo las piezas, el evaluador, la cota y la edición. Leído en el código (sin ejecutar, r588):
- `CompoundJunction` no fusiona nodos de menos de 3 ramas (`src/Simulation/Geometry/CompoundJunction.cs:161-162`) y `TerrainFollowingProfile.cs:404` no les pone plataforma: coincide con «no forman plataforma ni unión compuesta».
- **Riesgo principal (previa r589, M1): una pieza `Bend` milimétrica en el nodo de curva.** `PiecePartition.AddJunction` (`RoadPlanPieces.cs:240`) da a todo nodo de dos ramas una pieza con `JunctionBuilder.Build`. Con dos ramas opuestas `Build` casi nunca devuelve nulo; lo que decide es `IsInLine` (`JunctionBuilder.cs:271-273`): `(w + 2·Rc)·|sen Δ| ≤ 4·tol`, que con los valores de `data/` deja Δ ≤ ≈ 0,5-0,7 mrad. La rama recta apunta a su extremo exacto, pero la rama en arco sale de `HeadingOf` (`:733-750`) y de `AxisBranch.Of` (`AxisBranch.cs:19`), que leen vértices redondeados a la rejilla, y el punto medio de la 077 se redondea con `GeoRound`: Δ ≈ 1 mrad. Por encima del umbral, `WithFillet` y `AroundTheNode` dibujan una esquina de ≈ 1 mm y `AddJunction` añade una pieza **`Bend` con plataforma de unos mm²**, que no es `Junction`, que `PlatformsOf` no devuelve y cuya área cabe en cualquier tolerancia de superficie. Es lo que la nota de ADR-0016 prohíbe («no forman plataforma», D4), y que salga o no depende del redondeo: se espera en los nodos de 30° y 20° y en parte de los de 90° y 45°. Hoy no pasa porque el punto tangente queda dentro de un tramo (`BendsOf`/`Turns`, `RoadPlanPieces.cs:333-371`, no lo tratan como quiebro).
- Riesgo menor: si `Build` devolviera nulo (ramas hacia el mismo lado, fallo de `Cuts` o `ShareBorders`), las dos tiras acabarían en corte recto según su última cuerda (`Beside`, `RoadPlanPieces.cs:485`) y los cortes de un arco y una recta no coincidirían: costura.
- `SectionResolver.PlanCrossingsWith` (`SectionResolver.cs:135`) compara cada tramo con todos los demás: dos tramos vecinos comparten su extremo, que se descarta por `at != _axis[0]`; falta probar que el redondeo de un arco no da un cruce falso a 1 mm del nodo.
- `MoveNodeHandler` (`EditRoadHandlers.cs:117-126`) mueve el punto y conserva las flechas de las primitivas.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 11 (`especificacion.md:249`); `pruebas.md` CU-05, CU-11 (fila «son nodos de 2 ramas: no forman plataforma ni unión compuesta»), CU-19 (orden y persistencia), I5, I7.
**Requisitos**: TR-cam-008, TR-trazado-012
**ADR**: ADR-0016 (aprobado), nota del 2026-12-21 («D3, nodos de curva» y «Guardado y hash»), D4 (partición sin huecos ni solapes), criterios 1 y 3; ADR-0014 (aprobado) línea 157 (nodos de tablero de una pasarela ordenados por id de tramo).
**Ensamblado**: Simulation · **APIs de Godot**: ninguna

## Criterios de aceptación
Los planos de los tests se arman con `StrokeNodes.Split` (077) sobre los trazos de CU-05 y CU-11; ningún criterio depende de la herramienta.
- [ ] CA-H078-1 (construir): `BuildRoad` con el plano partido de un quiebro de 90° crea 4 nodos y 3 tramos (recta, arco, recta), el arco guardado como arco (su `Stroke` original, no cuerdas); con el de 30°, 3 nodos y 2 tramos. La evaluación es Construible sin `node_spacing`, `min_radius`, `junction_angle`, `overlap` ni `min_ring`. El plano de dos curvas con un nodo de frontera (CA-H077-4, recta de `s − 1` mm) es Construible; el de la cadena de CA-H077-4b también (P6b, decisión del usuario, 2026-12-22: sus dos nodos de frontera quedan en uno, regla 3d de la 077), con un tramo que lleva dos curvas, y borrar ese tramo (`DeleteSegment`) se lleva las dos.
- [ ] CA-H078-2 (partición sin costura ni pieza en el nodo, ADR-0016 criterio 2 y D4): en esos planos, en los cuatro de CA-H077-9 (90°, 45°, 30°, 20°) y en el lazo de CU-11:
  - **en un nodo de curva no hay ninguna pieza `Bend`, ninguna `Junction` y ninguna plataforma**: el test recorre todas las piezas (no solo `PlatformsOf`) y exige que las únicas que tocan el nodo sean las dos tiras, y que las dos acaben en **el mismo corte** (los mismos dos vértices, una arista interior usada dos veces en sentidos opuestos);
  - las piezas cumplen suma de áreas = área del contorno; **ninguna arista del borde cruza la banda en un nodo de curva**; el número de piezas es exactamente el de tramos más las uniones reales (así una pieza de mm² no se esconde en una tolerancia de superficie);
  - **frontera de `IsInLine`**: lo mismo con la tangente de una rama desviada a propósito +1 mm y −1 mm de lado a una cuerda de muestreo del nodo (la cota de CA-H077-2b), para el camino más ancho y el más estrecho de `data/`: tampoco hay `Bend` ni plataforma. Con un desvío de un quiebro de verdad (el menor que `StraightStroke.Classify` da como `Kink`), el nodo sí tiene su pieza de quiebro, como hoy;
  - la superficie cubierta difiere de la del plano sin partir en menos de `tolerancia_geometrica_m` × perímetro.
- [ ] CA-H078-3 (sin cruces falsos): 400 planos con semilla fija (los de CA-H077-8, partidos): ningún nodo `NewNode` aparece a menos de `s` de un nodo de curva sin ser él, y el conjunto de nodos construidos es **la unión** de los nodos que da `Split` y los que da el mismo plano **sin partir** (un tramo por trazo, como se construye hoy) construido en una red vacía: sus extremos y sus cruces consigo mismo, que son los cruces reales. El número esperado es el tamaño de esa unión y se compara punto a punto (`d² < 1 mm²` cuenta como el mismo). Los planos que alguna de las dos construcciones no da por Construibles se excluyen y el test anota cuántos son.
- [ ] CA-H078-4 (CU-11): el lazo de 20 × 20 m, en modo recto, con los clics (en m) (−5, 0), (20, 0), (20, 20), (0, 20), (0, −6), (−8, −6) y el camino de tierra (radio `r` leído de `data/`, 3 m hoy): se cruza a 90° en X = (0, 0) y sus cuatro quiebros de 90° tienen cuerda ≥ `s`, así que da **11 nodos y 11 tramos**: los dos extremos, X (4 ramas) y ocho nodos de 2 ramas en (20 − r, 0), (20, r), (20, 20 − r), (20 − r, 20), (r, 20), (0, 20 − r), (0, −6 + r), (−r, −6) (con r = 3 m: (17, 0), (20, 3), (20, 17), (17, 20), (3, 20), (0, 17), (0, −3), (−3, −6)), con ±1 mm de redondeo. El nodo (0, −3) dista de X 3 m: más que `s` y menos que la distancia mínima entre uniones de `min_junction_distance_by_width` (8-10 m según el ancho, hoy); la X **no se fusiona** con él, X sigue con 4 ramas y él con 2. El test comprueba primero, con los valores de `data/`, que `s ≤ d(X, (0, −6 + r)) <` esa distancia, y falla con un mensaje claro si un cambio de `data/` lo deshace.
- [ ] CA-H078-5 (unirse a un nodo de curva): un trazo nuevo que acaba en un nodo de curva construido lo convierte en unión de 3 ramas con su plataforma; la rama en arco sale por su tangente (070) y el ángulo se mide contra ella. Casos, sobre el nodo de inicio del arco de un quiebro de 90° ya construido, con el trazo nuevo llegando por el lado interior de la curva y el ángulo mínimo `a` = `junction_min_angle_deg` (o `junction_narrow_min_angle_deg` si los dos caminos son estrechos; el test lee el que aplica):
  - ángulo con la tangente del arco de `a + 1°`: Construible, 3 ramas, plataforma; de `a − 1°`: No construible con `junction_angle`;
  - el caso que distingue tangente y cuerda: con `δ` el ángulo que abarca la primera cuerda de muestreo del arco (leído del muestreo, anotado en el test), un trazo a `a + δ/4` de la tangente queda a `a − δ/4` de esa cuerda: es **Construible** (con la cuerda se rechazaría). Si `δ/4` sale menor de 0,1°, el test usa el arco de radio mínimo del camino más ancho de `data/` y lo anota.
  - nodo generado junto a lo construido: lo cubre la 079 (CA-H079-7, `node_spacing` en el plano); aquí no se repite.
- [ ] CA-H078-6 (determinismo, ADR-0016 criterio 3): mismo hash I7 y mismo hash de la red en dos construcciones, en «reconstruido = incremental» con nodos de curva, y tras guardar y cargar (CU-19). **Vector dorado**: el hash I7 de las piezas y el hash de la red de los cuatro planos de CA-H077-9 ya construidos, anotados en el test.
- [ ] CA-H078-7 (guardados anteriores): una red con un tramo de varias primitivas (recta, arco, recta en un solo tramo, como se construye hoy) se carga, da las mismas piezas y el mismo hash que antes de esta historia (valor anotado antes de tocar nada) y admite uniones nuevas.
- [ ] CA-H078-8 (borrar y mover): borrar el tramo del arco de una curva de dos nodos (`DeleteSegment`) deja las dos rectas con sus nodos y la red válida; con dos curvas separadas por un nodo de frontera, borrar el tramo de una deja la otra entera. `MoveNode` sobre un nodo de curva **no rehace la curva** (P4, decisión del usuario, 2026-12-22): las primitivas conservan su flecha, y si el arco queda demasiado cerrado (baja del radio mínimo) el movimiento se rechaza, No construible con `min_radius`, y la red no cambia; nunca una excepción. Test a los dos lados del radio mínimo. (Borrar una curva de nodo único es la historia 080, P5.)
- [ ] CA-H078-9 (pasarela, ADR-0014:157): test de guarda: un plano de tipo pasarela con un tramo partido en un nodo de curva conserva el orden de sus nodos de tablero por id de tramo y el mismo hash de rutas en dos construcciones. (La herramienta no puede producirlo hoy: `RoadPlanAssembler` solo manda el tipo 0.)
- [ ] CA-H078-10 (cota): el perfil de dos tramos unidos en un nodo de curva es continuo en el nodo y el límite de pendiente se cumple a los dos lados (ADR-0014:123: la partición no lo relaja ni lo endurece respecto al tramo único, ± la unidad de altura).

## Archivos
Producción: **1 probable y hasta 3 condicionales (máximo 4)**, contados contra `main` `ca494cb0` (recuento rehecho tras la previa r589, M1: ya no son «0 previstos»).
- src/Simulation/Roads/RoadPlanPieces.cs (**probable**, CA-2: un nodo de dos ramas tangentes se trata como corte compartido entre las dos tiras, sin pasar por `JunctionBuilder.Build`; «tangentes» se decide en enteros con la cota de CA-H077-2b, no con un número nuevo en el código)
- src/Simulation/Geometry/JunctionBuilder.cs (condicional, alternativa a lo anterior para CA-2: la tolerancia de `IsInLine`, `:271-273`. Solo si el corte compartido no basta; cambiarla afecta a todos los nodos de dos ramas ya construidos y CA-7 tiene que seguir en verde)
- src/Simulation/Roads/SectionResolver.cs (condicional, CA-3: cruce falso junto al extremo compartido)
- src/Simulation/Roads/EditRoadHandlers.cs (condicional, CA-8)
El test de CA-2 se escribe primero y su **fallo inicial** esperado es la pieza `Bend` en el nodo de 30°. Si hacen falta más de 4, o `AxisBranch.cs`/`CompoundJunction.cs` (`src/Simulation/Geometry/`), se para y se parte (CA-2 es el candidato a historia propia).
Tests: `tests/Simulation.Tests/Roads/CurveNodeCrossTests.cs` (nuevo; los de 400 planos, `[Trait("Category", "Slow")]` si pasan de 10 s).

## Fuera de alcance
Que la herramienta mande los tramos (079); el dibujo de la esquina interior (pregunta 19); recalcular la curva al mover su nodo (P4: decidido que no se rehace); borrar una curva de nodo único (P5, historia 080); la Acequia.

## Qué cambia en el hash, la huella, los vectores y el soak
- **Hash de la partida**: no cambia para lo ya construido ni para la partida del soak (SimCli no construye caminos: sin referencias a caminos en `tools/SimCli`). CA-2 obliga, casi seguro, a tocar `RoadPlanPieces` (o `JunctionBuilder`): el hash I7 de las piezas de redes **con nodos de dos ramas** puede cambiar: CA-7 fija que el de los tramos de varias primitivas no cambia, y la ficha anota qué vectores existentes se regeneran.
- **Huella de `BuildRoad`/`MoveNode`**: el formato no cambia. La huella es la de la evaluación, que tiene una parte por tramo: un plano partido tiene otra huella que el mismo trazo sin partir. No hay nada que migrar (la huella no se guarda entre sesiones).
- **Vectores dorados nuevos**: CA-6.
- **Soak**: punto del día 1 12:00 (`b8dd4e089ab7259d`) si no se toca producción; si se toca (lo previsto), soak corto de 10 días con el resto de la tanda (el resultado esperado es el mismo: la partida no tiene caminos).

## Dependencias
- Depende de: 077. No depende de la 079 ni de la 069/074.
- Desbloquea: 079 y 080. En serie con 056 y 075: se prevé tocar `RoadPlanPieces.cs` (y quizá `SectionResolver.cs`).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A aquí; la captura es de la 079.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
