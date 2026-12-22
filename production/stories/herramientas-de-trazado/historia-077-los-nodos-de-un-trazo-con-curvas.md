# Historia 077: Dónde van los nodos de un trazo con curvas (geometría)

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: En curso (diseñada por r588; P1-P5, P6b y su detalle decididos por el usuario el 2026-12-22, P6a aplicada según la previa r589; huecos de `qa-tester` cerrados por r600 el 2026-12-22)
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
- [ ] CA-H077-1 (CU-05): con un quiebro de 90° y con uno de 45° redondeados por `StraightStroke.Round`, `Split` da tres tramos (recta, arco, recta); los puntos de corte son exactamente el inicio y el fin del arco y la concatenación de los tramos tiene los mismos puntos y primitivas que la entrada.
- [ ] CA-H077-2 (CU-05, cuerda corta): con un quiebro de 30° da dos tramos que se unen en el punto medio del arco. El punto medio dista ≤ 1 mm del arco original, cada mitad cumple `ArcRadius.IsAtLeast` con el radio mínimo, y el eje muestreado de las dos mitades no se aparta del original más de `tolerancia_geometrica_m` + 1 mm. Frontera en enteros: un arco con `c² = s²` da dos nodos; con `c² = s² − 1`, uno.
- [ ] CA-H077-2b (tangentes en el nodo, cota para la 078): en cada nodo generado de los vectores de CA-H077-9 (inicio y fin de arco, punto medio y nodo de frontera), la dirección con que sale cada uno de los dos tramos (la primera cuerda de su eje muestreado, que es lo que leen `HeadingOf` y `AxisBranch.Of`) se desvía de la del otro, como mucho, **1 mm de lado medido a una cuerda de muestreo del nodo**: solo el redondeo a la rejilla, nunca un quiebro. El test anota el desvío de cada caso; la 078 usa esa cota (CA-H078-2).
- [ ] CA-H077-3 (recto corto junto a un nodo de clic, 3c): con el inicio del arco a `s − 1` mm del extremo del trazo, ese inicio no es nodo y el primer tramo es recta + arco; a `s` mm exactos sí lo es.
- [ ] CA-H077-4 (entre dos curvas, 3a y 3b; P2): dos arcos de cuerda ≥ `s` unidos por una recta dan siempre nodos en el inicio del primero y en el fin del segundo, y entre ambos:
  - recta de `s` mm exactos: dos nodos (sus dos extremos); cinco tramos (recta, arco, recta, arco, recta);
  - recta de `s − 1` mm y recta de 1 mm, con los nodos de clic lejos de los dos extremos: **un** nodo, el extremo de la recta que es menor en (X, Y) (empate de P6a); cuatro tramos, y la recta corta va en el tramo de una de las dos curvas, nunca las dos curvas en el mismo tramo;
  - recta de 0 mm (los arcos se tocan): un nodo, el punto común; cuatro tramos;
  - una de las dos curvas de cuerda corta y una recta de `s − 1` mm entre ellas: un nodo de frontera, sin punto medio; la curva corta queda entera en su tramo;
  - dos curvas de cuerda corta y una recta de `s − 1` mm entre ellas (sus puntos medios distan siempre más de `s`, ver el caso siguiente): **un** nodo de frontera y ningún punto medio (cuenta el recto, no la distancia entre candidatos; es la aserción que distingue la regla 3b de la anterior);
  - dos curvas de cuerda corta y una recta de `s` mm exactos entre ellas: no hay nodo de frontera; los dos puntos medios son nodos. Siempre distan más de `s`: con r ≥ 3 m una curva de cuerda corta gira menos de unos 39°, la proyección de cada arco sobre el recto es monótona y la distancia entre los puntos medios supera la longitud del recto (≥ `s`). Por eso no existe el caso de puntos medios a menos de `s` (la regla 3d de dos nodos juntos se prueba en CA-H077-4b).
  En todos, ningún tramo contiene primitivas de las dos curvas salvo en el último caso (el tramo entre los dos puntos medios lleva una mitad de cada curva).
- [ ] CA-H077-4c (nodo de frontera cerca de un nodo de clic, P6a; previa r589, m5): dos curvas de cuerda corta (giros de 20°) con una recta entre ellas de unos 0,5 m, de modo que 3b se aplica (el recto mide menos de `s`), y un clic alineado (regla 5) en el recto de entrada o de salida; el trazo se orienta para que el extremo de la recta más cercano al clic sea el menor en (X, Y). Con curvas de cuerda ≥ `s` el caso no se da: un clic fuera de la curva nunca queda a menos de `s` de su otro extremo. Posiciones del clic:
  - a `s − 1` mm del extremo de la recta menor en (X, Y) y a `s` o más del otro: el nodo de frontera es **el otro extremo** (el mayor en (X, Y)), y cada curva sigue en su tramo. Con la regla anterior (siempre el menor) este caso dejaba las dos curvas en un tramo: es la aserción que distingue P6a;
  - el mismo caso con el trazo invertido: el mismo punto;
  - un clic a cada lado, cada uno a menos de `s` de su extremo más cercano y los dos extremos a menos de `s` de alguno: no hay nodo de frontera (3c) y las dos curvas van en el mismo tramo, que se borra entero (excepción aceptada por el usuario el 2026-12-22; la principal la anota en la especificación);
  - el clic a `s` mm exactos del extremo menor (y más lejos del otro): empate, el nodo es el menor en (X, Y).
- [ ] CA-H077-4b (cadena, P6b): con los clics a 2 m y tres giros de 20° en el mismo sentido (valores leídos de `data/`), los dos nodos de frontera que 3b deja a menos de `s` quedan en **uno** (3d: el menor en (X, Y)); el resultado tiene un nodo generado menos, todos los nodos seguidos distan `s` o más, y las dos curvas sin nodo entre ellas van en el mismo tramo. Con cinco giros iguales (un grupo de cuatro fronteras): los nodos que quedan son los de la regla 3d aplicada a mano, anotados en el test, y son los mismos con el trazo invertido. No lanza. (Que ese plano es Construible es de la 078, CA-H078-1.)
- [ ] CA-H077-5 (simetría): para 400 trazos generados con semilla fija, los nodos de `Split(trazo)` y los de `Split(inverso)` son los mismos puntos. El generador es el de `StraightStrokeTests` (`private static GridStroke(Random)`, `StraightStrokeTests.cs:259`), que hoy es privado: se extrae a un ayudante de test compartido en un commit `refactor` aparte (los tests no cuentan en el recuento).
- [ ] CA-H077-6 (lo que no se parte): un quiebro sin arco (`Kink` sin sitio, `TooSharp`) queda dentro de un tramo; un trazo de una sola primitiva vuelve tal cual; puntos repetidos o un trazo de longitud 0 no lanzan (I1).
- [ ] CA-H077-7 (P1): un clic alineado y uno de giro suave son nodo; el generado que quede a menos de `s` de ellos se quita.
- [ ] CA-H077-8 (propiedad, misma semilla): en cada trazo, dos nodos consecutivos distan ≥ `s`, salvo cuando los dos son nodos de clic (3d, P6b: ya no hay excepción para las cadenas); entre dos curvas separadas por un recto de menos de `s` hay como mucho un nodo, y el test cuenta y anota en cuántos de los 400 trazos no hay ninguno (por 3c o por 3d); ningún arco de salida baja del radio mínimo; ninguna recta de salida queda marcada como ajustada.
- [ ] CA-H077-9 (**vectores dorados**, ADR-0016 criterio 3): un archivo de test con entradas fijas (90°, 45°, 30° y 20° con radio 3 m; recto corto junto a un clic a los dos lados de la frontera; todos los casos de dos curvas seguidas de CA-H077-4, los de CA-H077-4c y las dos cadenas de CA-H077-4b) y, por cada una, los puntos y flechas exactos de salida en milímetros. Se generan una vez, se revisan a mano contra los ejemplos de arriba y no se regeneran sin decirlo en la ficha.
- [ ] CA-H077-10: sin trascendentes ni `float`; el test de arquitectura de `Simulation.Geometry` sigue en verde; `tools/comprobar-premisas.ps1` sin hallazgos.

## Archivos
Producción: 2, contados contra `main` `ca494cb0`. Tests: `tests/Simulation.Tests/Geometry/StrokeNodesTests.cs` y `StrokeNodesGoldenVectors.cs` (nuevos).
- src/Simulation/Geometry/StrokeNodes.cs (nuevo: candidatos, cuerda corta, regla del recto corto)
- src/Simulation/Geometry/ArcSampling.cs (punto medio de un arco y flecha de cada mitad como función con nombre; hoy el punto medio solo existe dentro del muestreo). Al tocarlo se cumple el disparador de **TD-155** (S, mismo archivo y `Stroke.cs`): se paga en un commit `refactor` aparte si cabe, o se dice en el informe.

`StraightStroke.cs` no se toca: `Classify` ya es pública.

## Fuera de alcance
Que el plano mande esos tramos (079); lo que la red y las piezas hacen con un nodo de dos ramas (078); la esquina interior recta (pregunta 19 de la especificación); la Acequia (pregunta 20: solo caminos); los nodos generados cerca de un nodo de la red (P3, en la 079); borrar una curva que no es un tramo propio (P5, historia 080).

## Decisiones del usuario (2026-12-22) y su sitio en la especificación
P1 (regla 5) está en la regla 11 («cada clic añade un nodo»). P2 (regla 3b: un único nodo entre dos curvas separadas por un recto de menos de `s`) y P6b (regla 3d: dos nodos generados seguidos a menos de `s` quedan en uno y el plano se construye) están en la regla 11 y en CU-05 desde el cambio admin del 2026-12-22 (`412bf240`), y en la nota de ADR-0016 del mismo día. Lo que la ficha añade y la especificación no dice con estas palabras, todo decidido por el usuario el 2026-12-22: qué extremo del recto es el nodo de frontera (P6a), cuál se queda al juntar nodos (detalle de P6b, regla 3d) y la excepción de CA-H077-4c (con un clic a menos de `s` de cada extremo del recto no queda nodo entre las dos curvas y se borran juntas), que la principal anota en la especificación.

## Qué cambia en el hash, la huella, los vectores y el soak
- **Hash de la partida y soak**: nada. Función nueva sin llamadores; nada se monta en la raíz. Basta el punto del día 1 12:00 (`b8dd4e089ab7259d`).
- **Huella de `BuildRoad`/`MoveNode`**: nada todavía.
- **Vectores dorados**: los nuevos de CA-H077-9. Los de `ArcSamplingTests` y `StrokeFittingTests` no cambian (se comprueba en el verde final).

## Dependencias
- Depende de: 039 (integrada), geometría 003 y 004 (Hechas).
- Desbloquea: 078 y 079.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (No se monta en la raíz: punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
