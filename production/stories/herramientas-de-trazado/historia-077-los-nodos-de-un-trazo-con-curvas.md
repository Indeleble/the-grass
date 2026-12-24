# Historia 077: Dónde van los nodos de un trazo con curvas (geometría)

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-24)
> **Rama**: sesion/r605-077
> **Capa**: Núcleo (`Simulation.Geometry`, sin Godot)
> **Tipo**: Lógica
> **Estimación**: M (Opus)
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-22

## Contexto
**Origen**: decisión del usuario del 2026-12-21 (C1 de `production/informes/cambios-de-diseno/impacto-2026-12-21-curvas-automaticas-y-union-de-extremos.md`, con los puntos 2 a 5 de su revisión técnica y P8/P9 resueltas). Hoy `StraightStroke.Round` (`src/Simulation/Geometry/StraightStroke.cs:46`) devuelve un solo `FittedStroke?` (un trazo con todos sus arcos dentro) por lado del trazo y el plano lo manda como un único tramo: los arcos no tienen nodos. Esta historia es la función pura que dice dónde se parte un `Stroke` canónico; no cambia nada de lo que hoy se construye (nadie la llama hasta la 079).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 11, «Cada clic añade un nodo…» (`especificacion.md:249`); `pruebas.md` CU-05 (fila «Nodos de la curva generada») y CU-11 (fila «El mismo lazo»).
**Requisitos**: TR-cam-008, TR-trazado-012
**ADR**: ADR-0016 (aprobado), nota del 2026-12-21 «D3, nodos de curva» (cuerda en enteros `c² < s²`, punto medio del arco, recto corto fundido, los nodos van en el trazo que lleva el comando) y D2 (decisiones discretas en enteros, puntos derivados con `GeoRound`).
**Ensamblado**: Simulation · **APIs de Godot**: ninguna

## Diseño
Una función pública nueva, nombre provisional `StrokeNodes.Split(Stroke trazo, int separacionMm, CurveLimits limites)`, devuelve la lista ordenada de `Stroke` (uno por tramo entre dos nodos) cuya unión es el trazo de entrada. Vale para cualquier trazo canónico: el recto ya redondeado (039), el del modo curva (050/051) y el ajustado del libre (P9: también curva y libre). Reglas, todas con enteros (`long`/`Int128`), `s = separacion_nodos_min_m`:
1. **Candidatos.** Los extremos del trazo son nodos siempre. Todo punto interior donde empieza o acaba un arco es candidato a nodo.
2. **Cuerda corta.** Si la cuerda de un arco cumple `c² < s²`, sus dos extremos dejan de ser candidatos y el candidato es el **punto medio del arco**: el arco se parte en dos mitades (primitivas nuevas con el punto medio redondeado con `GeoRound` y la flecha de cada mitad redondeada hacia la recta, para que ninguna mitad baje del radio mínimo). Con `c² = s²` exacto hay dos nodos.
3. **Recto corto.** «A menos de `s`» es siempre distancia recta en enteros, `d² < s²`. Se decide sobre el conjunto de candidatos de una vez (no en orden de recorrido) y en este orden, para que un trazo y su inverso den los mismos nodos:
   - **3a. Dos candidatos que coinciden son uno solo** (recto de 0 mm: dos arcos que se tocan, el biarco). No es un conflicto: es un nodo.
   - **3b. Entre dos curvas seguidas: un nodo de frontera (P2, decisión del usuario, 2026-12-22).** Si el **trozo recto** que separa dos curvas seguidas mide menos de `s` (`d² < s²` entre el fin del primer arco y el inicio del segundo; decisión del usuario del 2026-12-22: cuenta el recto, no la distancia entre candidatos), los candidatos de las dos curvas de ese lado (el fin del primer arco y el inicio del segundo, o el punto medio de la que sea de cuerda corta) se sustituyen por **un único nodo, entre las dos curvas**, y cada curva queda entera a su lado (así cada una se borra por separado). Con un recto de `s` o más no hay frontera, aunque dos candidatos (por ejemplo, dos puntos medios) disten menos de `s`: eso lo resuelve 3d. El nodo no es un punto nuevo: es uno de los dos extremos del recto que las separa (el fin del primer arco o el inicio del segundo). Si alguna de las dos era de cuerda corta, pierde su punto medio y no se parte. Qué extremo (P6a, propuesta de la previa r589, aplicada el 2026-12-22): **el que la regla 3c no quita**, es decir, el que dista `s` o más de todos los nodos de clic. Solo si los dos empatan (los dos se quedarían, o los dos se quitarían) se toma el menor en orden (X, luego Y). Ninguno de los dos criterios depende del sentido del trazo. El punto medio del recto se descarta porque redondearlo a la rejilla en un recto de pocos milímetros crea un quiebro entre sus dos mitades (el mismo defecto de M1). El recto corto se funde así en una de las dos curvas.
   - **3c. Junto a un nodo de clic.** Después de 3b, un nodo generado (también el de frontera) que queda a menos de `s` de un nodo de clic (extremo del trazo o clic de la regla 5) no se coloca; el nodo de clic se queda siempre. Si los dos extremos del recto de 3b están a menos de `s` de un nodo de clic, no hay nodo de frontera y las dos curvas quedan en el mismo tramo y se borran juntas: es el único caso en que 3c deshace 3b, y el usuario lo aceptó como excepción el 2026-12-22 (la principal la anota en la especificación).
   - **3d. Dos nodos generados a menos de `s`: juntos en uno (P6b, decisión del usuario, 2026-12-22).** Después de 3c, si dos nodos generados seguidos en el trazo quedan a menos de `s` uno de otro (pasa con los nodos de frontera de una cadena de tres o más curvas muy juntas: clics a 2 m con giros de 20° en el mismo sentido), se dejan en **un solo nodo**. El plano **se construye**: no es un rechazo `node_spacing`. Las curvas que quedan sin nodo entre ellas van en el mismo tramo y se borran juntas. Cuál se queda (detalle confirmado por el usuario el 2026-12-22): se toma cada grupo de nodos generados seguidos en el que cada uno dista menos de `s` del siguiente; dentro del grupo se queda el menor en (X, luego Y), se quitan los del grupo que distan menos de `s` de él y se repite con los que quedan. Es una regla sobre el conjunto, así que no depende del sentido del trazo, y al acabar todos los nodos generados de un grupo distan `s` o más entre sí. Solo se comparan nodos seguidos en el trazo: dos nodos que se acercan porque el trazo vuelve sobre sí mismo (el lazo de CU-11) no se juntan.
4. **Quiebro sin arco.** Un punto entre dos rectas que `StraightStroke.Classify` da como `Kink` o `TooSharp` nunca es punto de corte: debe seguir dentro de un tramo para que el evaluador lo rechace (`min_radius`, `junction_angle`; CA-H039-3 y 4).
5. **Clics que siguen en el eje** (alineados o de giro suave, `Aligned`/`Gentle`): son nodos, y quedan como nodos en el camino construido (P1, decisión del usuario, 2026-12-22; hoy no lo son). Cuentan como nodos de clic en la regla 3c. La herramienta ya impide dos clics a menos de `s` (`ToolPlan.cs:24-27`), así que no aparecen rechazos nuevos.

Ejemplos con el camino de tierra de `data/` (radio 3 m, `s` = 2 m): quiebro de 90° → cuerda ≈ 4,24 m, dos nodos; 45° → ≈ 2,30 m, dos nodos; 30° → ≈ 1,55 m, un nodo en el punto medio; 20° → ≈ 1,04 m, un nodo. La frontera está en un desvío de ≈ 38,9°. Los tests leen los valores de `data/`, no los escriben.

## Criterios de aceptación
- [x] CA-H077-1 (`LongArc_HasANodeAtEachEnd`, golden `turn_90`/`turn_45`) (CU-05): con un quiebro de 90° y con uno de 45° redondeados por `StraightStroke.Round`, `Split` da tres tramos (recta, arco, recta); los puntos de corte son exactamente el inicio y el fin del arco y la concatenación de los tramos tiene los mismos puntos y primitivas que la entrada.
- [x] CA-H077-2 (`ShortArc_HasOneNodeInItsMiddle`, `ChordOfTheSpacing_HasTwoNodes_AndJustUnderIt_One`; ver Desviaciones) (CU-05, cuerda corta): con un quiebro de 30° da dos tramos que se unen en el punto medio del arco. El punto medio dista ≤ 1 mm del arco original, cada mitad cumple `ArcRadius.IsAtLeast` con el radio mínimo, y el eje muestreado de las dos mitades no se aparta del original más de `tolerancia_geometrica_m` + 1 mm. Frontera en enteros: un arco con `c² = s²` da dos nodos; con `c² = s² − 1`, uno.
- [x] CA-H077-2b (`TangentsAtTheNodes_DifferByLessThanAGentleTurn`, `TangentsAtTheNodes_OfEveryTurn_DifferByLessThanAGentleTurn`; corregido tras la previa r606, M1) (tangentes en el nodo, cota para la 078): en cada nodo entre dos tramos de los vectores de CA-H077-9 y de un barrido de giros entre dos clics de 3° a 39°, de 0,5° en 0,5° y en los dos sentidos, la tangente con que llega un tramo y la tangente con que sale el otro difieren, **en mrad**, como mucho el ángulo de un giro suave de `StraightStroke` (`IsGentleTurn`: el giro cuya flecha a radio mínimo queda bajo la tolerancia, 2·acos(1 − t/R) ≈ 51,6 mrad con los datos de hoy): solo el redondeo a la rejilla, nunca un quiebro. El barrido anota el máximo (24,2 mrad a 7,5°, 2026-12-22); la 078 usa esa cota (CA-H078-2).
- [x] CA-H077-3 (`ArcStartNearTheEnd_IsANodeOnlyAtTheSpacing`) (recto corto junto a un nodo de clic, 3c): con el inicio del arco a `s − 1` mm del extremo del trazo, ese inicio no es nodo y el primer tramo es recta + arco; a `s` mm exactos sí lo es.
- [x] CA-H077-4 (`TwoLongArcs_...`, `ShortAndLongArc_...`, `TwoShortArcs_...`; entre dos curvas, 3a y 3b; P2): dos arcos de cuerda ≥ `s` unidos por una recta dan siempre nodos en el inicio del primero y en el fin del segundo, y entre ambos:
  - recta de `s` mm exactos: dos nodos (sus dos extremos); cinco tramos (recta, arco, recta, arco, recta);
  - recta de `s − 1` mm y recta de 1 mm, con los nodos de clic lejos de los dos extremos: **un** nodo, el extremo de la recta que es menor en (X, Y) (empate de P6a); cuatro tramos, y la recta corta va en el tramo de una de las dos curvas, nunca las dos curvas en el mismo tramo;
  - recta de 0 mm (los arcos se tocan): un nodo, el punto común; cuatro tramos;
  - una de las dos curvas de cuerda corta y una recta de `s − 1` mm entre ellas: un nodo de frontera, sin punto medio; la curva corta queda entera en su tramo;
  - dos curvas de cuerda corta y una recta de `s − 1` mm entre ellas (sus puntos medios distan siempre más de `s`, ver el caso siguiente): **un** nodo de frontera y ningún punto medio (cuenta el recto, no la distancia entre candidatos; es la aserción que distingue la regla 3b de la anterior);
  - dos curvas de cuerda corta y una recta de `s` mm exactos entre ellas: no hay nodo de frontera; los dos puntos medios son nodos. Siempre distan más de `s`: con r ≥ 3 m una curva de cuerda corta gira menos de unos 39°, la proyección de cada arco sobre el recto es monótona y la distancia entre los puntos medios supera la longitud del recto (≥ `s`). Por eso no existe el caso de puntos medios a menos de `s` (la regla 3d de dos nodos juntos se prueba en CA-H077-4b).
  En todos, ningún tramo contiene primitivas de las dos curvas salvo en el último caso (el tramo entre los dos puntos medios lleva una mitad de cada curva).
- [x] CA-H077-4c (`FrontierNearAClick_IsTheEndThatStays`, `FrontierWithTheClickAtTheSpacing_IsTheLowerEnd`, `FrontierWithClicksNearBothEnds_...`; nodo de frontera cerca de un nodo de clic, P6a; previa r589, m5): dos curvas de cuerda corta (giros de 20°) con una recta entre ellas de unos 0,5 m, de modo que 3b se aplica (el recto mide menos de `s`), y un clic alineado (regla 5) en el recto de entrada o de salida; el trazo se orienta para que el extremo de la recta más cercano al clic sea el menor en (X, Y). Con curvas de cuerda ≥ `s` el caso no se da: un clic fuera de la curva nunca queda a menos de `s` de su otro extremo. Posiciones del clic:
  - a `s − 1` mm del extremo de la recta menor en (X, Y) y a `s` o más del otro: el nodo de frontera es **el otro extremo** (el mayor en (X, Y)), y cada curva sigue en su tramo. Con la regla anterior (siempre el menor) este caso dejaba las dos curvas en un tramo: es la aserción que distingue P6a;
  - el mismo caso con el trazo invertido: el mismo punto;
  - un clic a cada lado, cada uno a menos de `s` de su extremo más cercano y los dos extremos a menos de `s` de alguno: no hay nodo de frontera (3c) y las dos curvas van en el mismo tramo, que se borra entero (excepción aceptada por el usuario el 2026-12-22; la principal la anota en la especificación);
  - el clic a `s` mm exactos del extremo menor (y más lejos del otro): empate, el nodo es el menor en (X, Y).
- [x] CA-H077-4b (`ChainOfThreeTurns_KeepsOneFrontier`, `ChainOfFiveTurns_...`; cadena, P6b): con los clics a 2 m y tres giros de 20° en el mismo sentido (valores leídos de `data/`), los dos nodos de frontera que 3b deja a menos de `s` quedan en **uno** (3d: el menor en (X, Y)); el resultado tiene un nodo generado menos, todos los nodos seguidos distan `s` o más, y las dos curvas sin nodo entre ellas van en el mismo tramo. Con cinco giros iguales (un grupo de cuatro fronteras): los nodos que quedan son los de la regla 3d aplicada a mano, anotados en el test, y son los mismos con el trazo invertido. No lanza. (Que ese plano es Construible es de la 078, CA-H078-1.)
- [x] CA-H077-5 (`RandomStrokes_GiveTheSameNodesBothWays_AndKeepTheirProperties`; simetría): para 400 trazos generados con semilla fija, los nodos de `Split(trazo)` y los de `Split(inverso)` son los mismos puntos. El generador es el de `StraightStrokeTests` (`private static GridStroke(Random)`, `StraightStrokeTests.cs:259`), que hoy es privado: se extrae a un ayudante de test compartido en un commit `refactor` aparte (los tests no cuentan en el recuento).
- [x] CA-H077-6 (`KinkWithoutAnArc_StaysWithinASection`, `StrokeOfOnePrimitive_...`; lo que no se parte): un quiebro sin arco (`Kink` sin sitio, `TooSharp`) queda dentro de un tramo; un trazo de una sola primitiva vuelve tal cual; puntos repetidos o un trazo de longitud 0 no lanzan (I1).
- [x] CA-H077-7 (`AlignedClick_...`, `GentleClick_...`; P1): un clic alineado y uno de giro suave son nodo; el generado que quede a menos de `s` de ellos se quita.
- [x] CA-H077-8 (`RandomStrokes_...`: 829 rectos cortos, 29 sin nodo; propiedad, misma semilla): en cada trazo, dos nodos consecutivos distan ≥ `s`, salvo cuando los dos son nodos de clic (3d, P6b: ya no hay excepción para las cadenas); entre dos curvas separadas por un recto de menos de `s` hay como mucho un nodo, y el test cuenta y anota en cuántos de los 400 trazos no hay ninguno (por 3c o por 3d); ningún arco de salida baja del radio mínimo; ninguna recta de salida queda marcada como ajustada.
- [x] CA-H077-9 (`StrokeNodesGoldenVectors`, 19 casos; **vectores dorados**, ADR-0016 criterio 3): un archivo de test con entradas fijas (90°, 45°, 30° y 20° con radio 3 m; recto corto junto a un clic a los dos lados de la frontera; todos los casos de dos curvas seguidas de CA-H077-4, los de CA-H077-4c y las dos cadenas de CA-H077-4b) y, por cada una, los puntos y flechas exactos de salida en milímetros. Se generan una vez, se revisan a mano contra los ejemplos de arriba y no se regeneran sin decirlo en la ficha.
- [x] CA-H077-10 (premisas sin hallazgos; test de arquitectura en la batería): sin trascendentes ni `float`; el test de arquitectura de `Simulation.Geometry` sigue en verde; `tools/comprobar-premisas.ps1` sin hallazgos.

## Archivos
Producción: 3 reales contra `main` `4a931f74` (2 de la historia y `Stroke.cs` por TD-155). Tests: `StrokeNodesTests.cs`, `StrokeNodesGoldenVectors.cs` y `GridStrokes.cs` (nuevos), `StraightStrokeTests.cs` y `StrokeTests.cs`.
- src/Simulation/Geometry/StrokeNodes.cs (nuevo: `StrokeNodeLimits` y `StrokeNodes.Split`)
- src/Simulation/Geometry/ArcSampling.cs (`ArcHalves`, `Halve`; `FitsItsChord` de TD-155)
- src/Simulation/Geometry/Stroke.cs (TD-155: usa `FitsItsChord` y el error nombra la primitiva)

`StraightStroke.cs` no se toca: `Classify` ya es pública.

## Fuera de alcance
Que el plano mande esos tramos (079); lo que la red y las piezas hacen con un nodo de dos ramas (078); la esquina interior recta (pregunta 19 de la especificación); la Acequia (pregunta 20: solo caminos); los nodos generados cerca de un nodo de la red (P3, en la 079); borrar una curva que no es un tramo propio (P5, historia 080).

## Decisiones del usuario (2026-12-22) y su sitio en la especificación
P1 (regla 5) está en la regla 11 («cada clic añade un nodo»). P2 (regla 3b: un único nodo entre dos curvas separadas por un recto de menos de `s`) y P6b (regla 3d: dos nodos generados seguidos a menos de `s` quedan en uno y el plano se construye) están en la regla 11 y en CU-05 desde el cambio admin del 2026-12-22 (`412bf240`), y en la nota de ADR-0016 del mismo día. Lo que la ficha añade y la especificación no dice con estas palabras, todo decidido por el usuario el 2026-12-22: qué extremo del recto es el nodo de frontera (P6a), cuál se queda al juntar nodos (detalle de P6b, regla 3d) y la excepción de CA-H077-4c (con un clic a menos de `s` de cada extremo del recto no queda nodo entre las dos curvas y se borran juntas), que la principal anota en la especificación.

## Qué cambia en el hash, la huella, los vectores y el soak
- **Hash de la partida y soak**: nada. Función nueva sin llamadores; nada se monta en la raíz. Basta el punto del día 1 12:00 (`b8dd4e089ab7259d`).
- **Huella de `BuildRoad`/`MoveNode`**: nada todavía.
- **Vectores dorados**: los nuevos de CA-H077-9. Los de `ArcSamplingTests` y `StrokeFittingTests` no cambian (se comprueba en el verde final).

## Implementación (r605, 2026-12-22)
**Firma final**: `StrokeNodes.Split(Stroke, StrokeNodeLimits)` con `StrokeNodeLimits(MinNodeSpacingMm, WidthMm, StraightStrokeLimits Straight)`: la regla 4/5 necesita `StraightStroke.Classify`, que pide el ancho y los límites de unión (la provisional solo llevaba `CurveLimits`).

**Decisiones propias** (las revisa `/story-done`):
- D1. La regla 3c compara con **todos** los nodos de clic del trazo, no solo con los vecinos (P6a dice «todos los nodos de clic»; 3d sí se limita a los seguidos). `StrokeNodes.cs`, `IsNearAny`.
- D2. 3d se repite hasta que no cambia: al quitar un nodo se acercan sus vecinos, y CA-H077-8 pide que al acabar todos los seguidos disten `s` o más. Sigue sin depender del sentido. `WithoutCloseRuns`.
- D3. 3a sale de 3b con un recto de 0 mm (los dos extremos coinciden); no hay código aparte.
- D4. Un arco de cuerda corta cuyas mitades se redondearían a recta (flecha 0) no se parte: no tiene candidato y queda sin nodo, dentro del tramo de sus vecinos, que se borra con él. **Sí pasa con los datos de hoy**: con r = 3 m, los giros entre clics de unos 3° (los menores ya son suaves y no llevan arco) a 5° dan mitades de flecha 0; desde 5,5° hay nodo en el punto medio (`StrokeNodesTurnSweep`, `ArcWhoseHalvesRoundToLines_HasNoNode` y `FromTheFirstTurnWithAMiddleNode_EveryLargerTurnHasOne`). **Decisión del usuario (2026-12-22, previa r606, M2): se acepta como excepción a la regla 2**; la principal la anota en la especificación. `Candidates`.
- D5. Flecha de cada mitad: la ideal (`Bend.Halved`) truncada hacia la recta y, mientras la mitad sea más cerrada que el radio mínimo (en enteros, `ArcRadius.IsAtLeast`), un milímetro más hacia la recta. Si el arco de entrada ya está por debajo del radio mínimo, solo se trunca (el evaluador lo rechazará igual). `ArcSampling.Halve`.
- D6. Un empate exacto de posición entre dos nodos de un grupo de 3d (dos nodos en el mismo punto) se resuelve por el primero en el trazo; solo pasa si el trazo vuelve sobre el mismo milímetro.

**Desviaciones**:
- CA-H077-2: `c² = s² − 1` no existe en la rejilla con s = 2 m (3 999 999 ≡ 3 mod 4: no es suma de dos cuadrados). El test usa el mayor `c² < s²` posible, que calcula él mismo.
- CA-H077-2b (previa r606, M1): la cota de «1 mm de lado a una cuerda de muestreo» dependía de la longitud de la cuerda y no acotaba los giros pequeños; tampoco servía para `IsInLine` (`JunctionBuilder.cs:273` admite menos de 1 mrad). Se mide en mrad y el límite es el giro suave. La causa del desvío es la flecha entera de cada mitad, redondeada hacia la recta para no bajar del radio mínimo; pesa más en los giros pequeños (máximo 24,2 mrad a 7,5°). La 078 une los nodos de 2 ramas con un corte compartido sin tocar `IsInLine` (CA-H078-2, texto de la previa ya aplicado en su ficha).
- CA-H077-5: además del generador de la 038 (semilla 77), el test pasa 400 cadenas de tramos de 2-4 m con giros de 10-35° (semilla 177), que son las que dan rectos cortos entre curvas.
- CA-H077-8: «ninguna recta de salida marcada como ajustada» se lee como «ningún arco sale como recta» (`Split` devuelve `Stroke`, que no lleva marcas): cada primitiva sale igual o partida en dos arcos con el mismo signo de flecha.

**Hash y huella**: nada. `Split` no tiene llamadores y nada se monta en la raíz. SimCli Release `--seed 1 --days 1`: día 1 12:00 `b8dd4e089ab7259d` (igual). TD-155 cambia solo el tipo y el texto del error de un `Stroke` rechazado (`ArgumentException` en vez de `ArgumentOutOfRangeException`, que deriva de ella).

**Deuda**: TD-155 (EXACTA, S) pagada en `e0cbfbcb` con su test en `fddfdd8c`. TD-152 (EXACTA, S): su disparador es la medición del fantasma de obra, no cumplido; sigue en Espera. TD-142 (CARPETA): el disparador está cumplido («con la próxima historia de geometría»), pero el archivo es `StepGeometry.cs`, fuera del alcance de esta historia: queda para la principal. El resto de las CARPETA no se cumple con esta historia (no toca `StraightStroke`, `CurveModes`, juntas ni la rejilla).

## Evidencias
**Fallo inicial** (`3b08cdb1`, firmas: `Split` devolvía el trazo entero y `Halve` el inicio): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~StrokeNodesTests" -m:1` → 23 fallan, 3 pasan.
```
Con error ...LongArc_HasANodeAtEachEnd(turnDegrees: 90)   Assert.Equal() Failure: Values differ  Expected: 3  Actual: 1
Con error ...ShortArc_HasOneNodeInItsMiddle(turnDegrees: 30)   Expected: 2  Actual: 1
Con error ...TwoLongArcs_HaveOneNodeBetweenThemWhenTheLineIsShort(line: JustUnderTheSpacing)   Expected: 4  Actual: 1
Con error ...FrontierNearAClick_IsTheEndThatStays(reversed: False)   Expected: 2  Actual: 0
Con error ...ChainOfThreeTurns_KeepsOneFrontier   Collections differ  Expected: [Mm2 { X = 100500, Z = 100182 }]  Actual: []
Con error ...Halve_IsTheSameBothWays   Assert.Equal() Failure
```
Los 3 que pasan sin implementación son los de «lo que no se parte» (CA-H077-6, dos) y el de propiedades con el trazo entero (CA-H077-5/8), que se cumplen sin cortar. TD-155 (`fddfdd8c`): `ASagittaOverHalfTheChord_IsRejectedNamingItsPrimitive` → `Exception type was not an exact match. Expected: ArgumentException, Actual: ArgumentOutOfRangeException`.

**Vectores dorados** (`3b6a7993`): 19 casos generados una vez el 2026-12-22 y revisados a mano: 90° y 45° dan tres tramos; 30° y 20° se parten en el punto medio con mitades de 25/25 y 11/11 mm; la frontera es el extremo menor, o el que 3c no quita (P6a, el mismo invertido); cadena de tres giros → e1, de cinco → e1 y e3. Los de `ArcSamplingTests` y `StrokeFittingTests` no cambian.

**Recuentos de CA-H077-8** (semillas 77 y 177): 829 rectos cortos entre dos curvas; en 29 no queda ningún nodo entre ellas (por 3c o 3d).

**Arreglos de la previa r606** (`07318a9b`, solo tests): M1 cambia la medida de `StrokeNodesGoldenVectors` a mrad y añade `StrokeNodesTurnSweep` (barrido de 3° a 39°: máximo 24,2 mrad a 7,5°, límite 51,64 mrad); M2 fija la excepción aceptada por el usuario (3,5°, 4°, 5° y −4° sin nodo; primer giro con nodo, 5,5°). Pasan a la primera, sin fallo inicial: el código ya hacía lo que fijan y no hay implementación detrás (M1 es una medida, M2 confirma el comportamiento que el usuario aceptó). `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~StrokeNodes" -m:1` → 70 pasan. Tras los arreglos (`07318a9b`): `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1` → Simulation.Tests 9086 pasan y Presentation.Tests 2213 pasan, 0 fallan; las lentas de Geometry, 27 pasan; `dotnet format --verify-no-changes` limpio; SimCli Release día 1 12:00 `b8dd4e089ab7259d`.

**Verde final** (`e0cbfbcb`): `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1` → Simulation.Tests 9080 pasan, Presentation.Tests 2213 pasan, 0 fallan. Lentas de lo tocado: `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~Simulation.Tests.Geometry" -m:1` → 871 pasan, 0 fallan (con TD-155 ya aplicado). `dotnet format --verify-no-changes` limpio, build sin warnings, `tools/comprobar-premisas.ps1` sin hallazgos, SimCli Release día 1 12:00 `b8dd4e089ab7259d`.

## Revisión de código
Autorrevisión de la sesión (filtro sin modelo pasado: premisas y batería rápida). La revisión independiente previa (`previa-r605-077.md`, r606) dio CON DEFECTOS, con M1 (cota de tangentes en mm) y M2 (D4 sí se da). Los dos se cierran en `07318a9b` y en esta ficha; queda el repaso del revisor.
- Arquitectura y determinismo: sin Godot; todas las decisiones en enteros (`Int128` para las distancias, `ArcRadius.IsAtLeast` para el radio); el único `double` es el punto medio y la flecha ideal, derivados y devueltos a la rejilla con `GeoRound` (D2). Colecciones con orden estable (`SortedDictionary`, listas por ordinal); los `HashSet` solo se consultan.
- Datos: ningún número de diseño; `s`, radio, tolerancia y ancho llegan en `StrokeNodeLimits` desde `data/`.
- Código limpio: `StrokeNodes.cs` tiene unas 270 líneas y métodos de 30 o menos; TD-155 en commit aparte.
- Menores, sin arreglo: (m1) D6, el empate exacto de posición en 3d depende del orden del trazo; solo con un trazo que vuelve sobre el mismo milímetro. (m2) `Split` vuelve a clasificar cada vértice entre rectas, que `StraightStroke.Round` ya clasificó; es coste del fantasma, sin medir, y no hay llamadores hasta la 079.
- Sugerencias pendientes: ninguna más.

## Dependencias
- Depende de: 039 (integrada), geometría 003 y 004 (Hechas).
- Desbloquea: 078 y 079.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (No se monta en la raíz: punto del día 1 12:00 `b8dd4e089ab7259d`, igual.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-24 (cierre en lote) · **Evidencias**: 2026-12-24-bateria.md (commit 61e283c5), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: usuario, 2026-12-24: cierra las de logica y datos con las decisiones de las sesiones tal como estan; acepta cerrar con hallazgos abiertos de la epica que no afectan a estas historias
