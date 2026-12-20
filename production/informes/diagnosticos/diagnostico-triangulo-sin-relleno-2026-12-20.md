# Diagnóstico: triángulo sin relleno y «ojo» en el plano de caminos (2026-12-20)

Sesión r492-diagnostico-triangulo · solo lectura, sin compilar ni ejecutar · captura `caminosmal4.png` (main con 039/040/057/059).

## Causa de (A): una pieza con contorno no simple se queda sin triángulos, en silencio
1. **La malla abandona sin avisar.** `EarCutter.Cut` (`src/Presentation/Tools/PlanPieceMesh.cs:369-386`) corta orejas mientras las hay; en un polígono no simple se atasca y «lo que queda no se dibuja» (comentario de la línea 369). No lanza excepción, así que `PlanMarkModel.cs:268` no la recoge, `PiecesFailure` queda nulo y `RoadToolNode.cs:99` **no** avisa «The plan could not be cut into pieces».
2. **El borde se dibuja igual.** `PlanMeshBuilder.AddEdge` (`PlanPieceMesh.cs:247-251`) añade las líneas del borde antes y con independencia de las orejas (`Add`, 188-208). Resultado: contorno fino sin relleno de puntos, exactamente lo del triángulo.
3. **De dónde sale el contorno no simple.** `PiecePartition.StripRing` (`src/Simulation/Roads/RoadPlanPieces.cs:382-402`) desplaza el eje media anchura a cada lado con la bisectriz (`Beside`, 406-416) y no comprueba que el anillo resultante sea simple. Una pieza de tira solo se parte en los quiebros del trazo (`BendsOf`, 278-287) y en los nodos; **un trazo que vuelve a pasar a menos de su anchura de sí mismo sin cortarse** (los «trazos que casi se solapan») no crea nodo ni quiebro, y sus dos lados se cruzan dentro de la misma pieza. Descartado el pliegue por curva cerrada: radio mínimo 3 m (`data/logistics/roads/types.jsonc:12`) > media anchura máxima 2 m.
4. **El tocón cortado en seco ≈(572,320)** es otro caso, ya previsto: en un quiebro `TooSharp` (`StraightStroke.cs:27-28, 42-44`, dejado en punta a propósito) `JunctionBuilder.Build` devuelve null por el ángulo (`JunctionBuilder.cs:70-75`), `BranchOf`/`CutAt` dan null y `StripRing` termina la tira en escuadra (`RoadPlanPieces.cs:385, 392-393`). Es coherente con el diseño: el evaluador lo rechaza por ángulo (`RoadPlanLimits.cs:82`). No es defecto; como mucho, cosmético.
5. **Respuesta directa:** con contorno degenerado o auto-solapado **ni** se descarta la pieza **ni** se avisa: se dibuja su borde completo y solo las orejas que se llegaron a cortar (cero o pocas). No verificado cuántas orejas quedan en el caso real (depende del orden por lado más corto de la 059).

## ¿Defecto o caso no cubierto?
- **Contradice CA-H038-3** («ningún contorno se cruza consigo mismo (polígono simple)»), aunque sus tests solo prueban desvíos de 30/45/90/135°: el invariante es general, la cobertura no. **Caso no cubierto** que rompe el invariante declarado.
- **Contradice CA-H040-2** («la suma de áreas de los triángulos es la del polígono»): falla en cuanto la entrada no es simple, y el corte lo oculta en vez de avisar.
- La 059 conserva el comportamiento de la 040 (mismas orejas), así que no introduce el fallo.

## (B) El «ojo» ≈(470,400)
Probablemente **legítimo**: es tierra encerrada entre la diagonal y el lazo, que la cruza dos veces; las dos uniones se ven con plataforma. **No verificado**: si una de las dos uniones fuese tan estrecha que `JunctionBuilder` devolviera null (`JunctionBuilder.cs:72`), saldrían dos tiras en escuadra sin plataforma y un hueco con forma de lente. Lo confirma el test 3 de abajo.

## Entrada que lo reproduce sin Godot (mm)
- **Trazo recto en U cerrada (una sola sección, ancho 4000):** `(0,0) → (20000,0) → (20000,3000) → (0,3000)`. Los dos quiebros de 90° se redondean con R=3000 (los arcos se tocan justo en el lado de 3000, `AreInOrder` admite end==start), no hay quiebro de tira (`Turns` falso en los extremos de arco) ni nodo; los ejes van a 3000 y los bordes interiores a z=2000 y z=1000 → la tira se cruza consigo misma. No verificado que la ajuste exactamente así: si `RoundWhatTheArcsBend` cambia algo, basta separar las patas 3500.
- **Variante del triángulo:** `(0,0) → (8000,-12000) → (16000,-4000) → (1500,-1000)`: la vuelta pasa a 1,5 m del inicio sin cruzarlo.

## Tests propuestos (antes que la corrección)
1. `RoadPlanPiecesTests` (Simulation.Tests, carpeta de la 038): para las dos entradas, cada contorno de `RoadPlanPieces.Of` es simple (reutilizar el `AssertNoEdgesMeet` de la 038). Aserción que falla hoy: «edges … meet» dentro de la misma tira.
2. `PlanPieceMeshTests` (Presentation.Tests): con un anillo en forma de pajarita, `PlanMeshCache.Of` no devuelve en silencio menos área que la del contorno: o la cubre, o informa del fallo. Aserción que falla hoy: área de triángulos < área del polígono y sin fallo informado.
3. Caso (B): diagonal que cruza dos veces un lazo a 25-35°: toda unión de 3+ ramas tiene plataforma, o el evaluador da la razón de ángulo.

## Historia propuesta (Lista; la escribe la principal) — «Las tiras que pasan junto a sí mismas se parten»
- Archivos de producción (4): `src/Simulation/Roads/RoadPlanPieces.cs` (StripRing: partir la tira donde su anillo deja de ser simple, en escuadra como un quiebro sin plataforma), `src/Simulation/Roads/RoadPlanLimits.cs` (razón «el camino se solapa consigo mismo», `NotBuildable`), `src/Presentation/Tools/PlanPieceMesh.cs` (`EarCutter`: devolver si quedó resto sin cortar), `src/Presentation/Tools/PlanMarkModel.cs` (pasarlo a `PiecesFailure` para que avise `RoadToolNode.cs:99`). Más la clave de razón en `data/locale/{en,es}/tools.po` (datos).
- CA-1: test 1 en verde (contornos simples con las dos entradas). CA-2: test 2 en verde (corte incompleto informado, nunca silencioso). CA-3: el plano de la U lo rechaza el evaluador con la razón nueva. CA-4: hash del día 1 sin cambios (`b8dd4e089ab7259d`). CA-5 (Visual): captura del triángulo de `caminosmal4.png` con relleno.
- `[PREGUNTA: aplicada la recomendada]` Partir la pieza (se dibuja todo; el solape doble de transparencia se acepta porque el plano ya es inconstruible) frente a fusionar el solape como una unión de la tira consigo misma (correcto, pero diseño nuevo de ADR-0016 D4: otra épica).

## No verificado (necesita ejecutar)
Que la entrada de la U produzca exactamente ese eje; cuántas orejas corta `EarCutter` en el triángulo real; que el ojo (B) tenga dos plataformas.
