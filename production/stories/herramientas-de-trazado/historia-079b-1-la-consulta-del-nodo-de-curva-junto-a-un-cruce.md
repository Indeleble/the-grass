# Historia 079b-1: La consulta del nodo de curva junto a un cruce

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista, pendiente de que la principal añada la excepción a la regla 11 (texto propuesto abajo) antes de repartirla. Diseñada por r624 el 2026-12-22 tras qa-tester sobre CA-H079-7c; partida en 079b-1 y 079b-2 tras la previa r625 (S1, M2). Ver la `[PREGUNTA]` de proporcionalidad en la 079b-2 antes de repartir ninguna de las dos.
> **Capa**: Núcleo (consulta de solo lectura)
> **Tipo**: Lógica
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-22

## Contexto
**Origen**: CA-H079-7c. Con los tramos partidos (079), un nodo de curva N junto a un cruce X que no es nodo de curva hace que el tramo del otro lado de N no comparta nodo con la rama cruzada, y `Touch` (`RoadPlanEvaluator.cs:469-476`, usado en `:364` con la red y en `:381` con el plano) da `overlap` si N queda a menos de la semisuma de anchos del eje de esa rama: con el camino de tierra (1,5 m), a 2 m de X en cruces de menos de unos 48° (asin(1,5/2) ≈ 48,6°). Además, `NodeSpacing` (`RoadPlanEvaluator.cs:329-343`) compara N con los nodos nuevos del plano (`_builtNewStops`), X incluido: con N a menos de `s` de X da `node_spacing`. **Decisión del usuario (2026-12-22):** ese nodo no se pone; el plano se construye y la curva se borra con el tramo vecino.
Esta historia hace solo la **consulta** que dice qué nodos no se ponen. La 079b-2 la usa en el ensamblador (fantasma, marcas, consulta y orden).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 11 (`especificacion.md:251`); necesita la excepción de abajo.
**Requisitos**: TR-trazado-012
**ADR**: ADR-0016 (aprobado), nota del 2026-12-21 («D3, nodos de curva»: van en el trazo que lleva el comando) y D8.
**Ensamblado**: Simulation (consulta pública, solo lectura) · **APIs de Godot**: ninguna

## Dónde va y por qué (r624)
- **No en la topología de Simulation.** El manejador construye una sección de la red por pieza de cada tramo del plano (`BuildRoadHandler.cs:52-72`), y los anillos (`RoadPlanGraph.Ring`), los ids de los nodos nuevos (`PlanJunctionSet`), `NodeSpacing`, `Overlaps` y el terraplanado (`RoadTerraformingRequest.PiecesOf`) van por tramo. Quitar N allí obliga a unir piezas de dos tramos en todos ellos (6 archivos de núcleo) y a que la simulación deduzca nodos que no están en el trazo, contra la regla 11 y la nota D3 del ADR-0016.
- **Una consulta pública y pura en Simulation**, `CurveNodesBesideCrossings.Of(RoadPlan, IRoadNetworkReader, IRoadRulesReader)`: devuelve los índices i de las uniones entre los tramos i e i+1 del plano que no se ponen. Lee la red por `IRoadNetworkReader`, como el evaluador. No depende de la 079: los tests escriben el plano partido a mano, así que esta historia puede ir en su propia rama **antes** de la 079.
- **Coste:** local. Por cada unión, mira solo las dos piezas que la tocan y los caminos cercanos (`SectionsNear` en su caja, con el margen de `RoadPlanTopology.Near`), no el plano entero. La 079b-2 la mide en el fantasma.

## Regla (para los tests)
Una unión N entre los tramos i e i+1 del plano (extremo de i igual al inicio de i+1, sin ancla, giro suave como la 078: `StraightStroke.IsGentleTurn` con los límites de `RoadPlanJunctions.AddCurveCuts`) **no se pone** si, en alguna de las dos piezas que la tocan (de N al nodo siguiente del trazo), el primer cruce X desde N con otro camino (otro tramo del plano, el propio trazo en otro punto o un camino construido de su nivel) cumple una de estas dos condiciones:
- (a) la otra pieza de N **toca** una rama de X distinta de la que lleva a N, con la misma comprobación que `Touch` (`4·d² ≤ (w + w')²`, frontera incluida);
- (b) `d²(N, X) < s²` (`separacion_nodos_min_m`).

Excepción a (b): si X es un nodo ya construido, o queda a menos de `s` de uno (la topología lo llevaría a ese nodo, `OnSectionOrNode`), manda CA-H079-7: `node_spacing`, y N se pone. `[PREGUNTA: aplicada la recomendada, r624]` El usuario dijo «a menos de `s` y causara `overlap`»; con el camino de tierra el caso que lo motiva (35°, a 2 m) está en `d = s`, así que la recomendada aplica (a) sin límite de distancia y añade (b) para no pasar a `node_spacing` lo que sin la 079 se construye. Se mira una vez cada unión, sin repetir con los tramos ya fundidos (segundo orden: fuera de alcance).

**Prueba de cruce, sin duplicarla (M2 de la previa r625):** `SectionResolver.CrossingsWith` (`SectionResolver.cs:216`) pasa de `private static` a `internal static`; la consulta la llama. `Crossing` (`:232`) y sus ayudantes siguen privados (solo los usa `CrossingsWith`). Sin otro cambio en el resolvedor.

**Fundir (lo hace la 079b-2, aquí solo para los tests):** un solo tramo con los puntos y las primitivas de los dos en orden (N queda como punto del trazo sin nodo), las partes ajustadas de los dos, el modo y el inicio del primero. Los tests de esta historia escriben a mano el plano fundido y comprueban su clase con el evaluador.

## Criterios de aceptación
Camino de tierra (1,5 m, `s` = 2 m de `data/`; los tests leen los valores, no los escriben). En cada caso el redondeo gira hacia el lado contrario de la rama cruzada, para que el punto más cercano a ella sea N. Planos escritos a mano, ya partidos como los parte la 079.
- [ ] CA-H079b-1 (35°, cruce con el propio plano, el lazo de CU-11): nodo de inicio del redondeo a 2 m de X → la consulta lo nombra (2 m · sen 35° ≈ 1,15 m ≤ 1,5 m) y el plano fundido es **Construible** (con los demás nodos de la 079, el anillo pasa: no hay `min_ring`, M3 de la previa r625). A 2,6 m (≈ 1,49 m): se nombra y el plano fundido es Construible. A 2,7 m (≈ 1,55 m): no se nombra y el plano partido, con N, es Construible. Test antes que la implementación (aserción que falla: la consulta no nombra nada; y, como referencia, el plano partido con N a 2 m da `overlap`).
- [ ] CA-H079b-2 (90°): a 2 m de X no se nombra (ni toca, 2 m > 1,5 m, ni `d² < s²`) y el plano con N es Construible; a `s − 1` mm se nombra por (b) y el plano fundido es Construible (el plano con N da `node_spacing`).
- [ ] CA-H079b-3 (camino construido): los dos casos de 35° (2 m: se nombra; 2,7 m: no) con X sobre un camino construido R a más de `s` de sus nodos. El plano fundido del de 2 m es Construible y, al construirlo, R se parte en X, la red no tiene nodo en N y la sección construida va de X al nodo siguiente con el arco dentro.
- [ ] CA-H079b-4 (nodo construido): X es un nodo de la red y N está a `s − 1` mm: no se nombra y el plano da `node_spacing` (CA-H079-7). Con N a `s` o más y tocando una rama de ese nodo a 35°: se nombra.
- [ ] CA-H079b-5 (sin uniones que no son de curva): una unión con ancla (clic anclado, CA-H079-2) o en esquina (giro no suave) junto a un cruce no se nombra nunca, aunque toque.
- [ ] CA-H079b-6 (solo lectura y determinista): la misma consulta dos veces sobre el mismo plano y la misma red da los mismos índices, en orden creciente; la red no cambia.

## Archivos
Producción: 2.
- src/Simulation/Roads/CurveNodesBesideCrossings.cs (nuevo: la consulta, pública y pura; usa `RoadPlanTopology.Near`, `SampleAxis` y `SectionResolver.CrossingsWith`)
- src/Simulation/Roads/SectionResolver.cs (`CrossingsWith`, `:216`: de `private` a `internal`; nada más)

Tests: `tests/Simulation.Tests/Roads/CurveNodesBesideCrossingsTests.cs` (nuevo).

## Texto propuesto para la especificación (regla 11, tras «…no se une ni se quita en silencio.»)
> Excepción: un nodo generado junto a un cruce del trazo con otro camino (o consigo mismo) no se pone si, con él, el tramo del otro lado tocaría la superficie de la rama cruzada, o si queda a menos de `separacion_nodos_min_m` del cruce; con el camino de tierra, son los cruces de menos de unos 48°. El plano se construye como si ese nodo no estuviera y esa curva se borra con su tramo vecino. Si el cruce es un nodo ya construido y el nodo generado queda a menos de `separacion_nodos_min_m` de él, manda la regla anterior (`separacion_nodos`). La herramienta lo decide antes de enviar el trazo: el nodo que no se pone no va en él. [Cambio admin 2026-12-22, decisión del usuario del 2026-12-22: nodo de curva junto a un cruce.]

## Qué cambia en el hash, la huella, los vectores y el soak
- Nada: consulta de solo lectura que nadie llama hasta la 079b-2. Soak: el hash del día 1 12:00 no cambia (`b8dd4e089ab7259d`).

## Fuera de alcance
El cableado en el ensamblador (079b-2); el coste de fondo (076 y 056); el segundo orden (un nodo que, tras fundir, quedara junto al mismo cruce: no se repite la consulta).

## Dependencias
- Depende de: 078 (integrada: nodo de curva y `IsGentleTurn`) y de la excepción en la regla 11 (la escribe la principal). No depende de la 079.
- Desbloquea: 079b-2.
- **Criterio de núcleo:** la principal decide si estos criterios pasan por `qa-tester` antes de repartirla (regla de especialistas de `sesiones.md`); los de 7c ya pasaron.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Consulta de solo lectura: punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (No cambia lo visible.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
