# Historia 079b: El nodo de curva junto a un cruce no se pone

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista, en cadena después de la 079 (misma rama). Diseñada por r624 el 2026-12-22, tras qa-tester sobre CA-H079-7c. Pendiente: la principal añade la excepción a la regla 11 (texto propuesto abajo) antes de repartirla.
> **Capa**: Núcleo (consulta) y Presentación (ensamblador)
> **Tipo**: Lógica (con captura)
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-22

## Contexto
**Origen**: CA-H079-7c. Con los tramos partidos (079), un nodo de curva N junto a un cruce X que no es un nodo de curva hace que el tramo del otro lado de N no comparta nodo con la rama cruzada, y `Touch` (`RoadPlanEvaluator.cs:469-476`) da `overlap` si N queda a menos de la semisuma de anchos del eje de esa rama: con el camino de tierra (1,5 m), a 2 m de X en cruces de menos de unos 48°. **Decisión del usuario (2026-12-22):** ese nodo no se pone; el plano se construye como hoy y la curva se borra con el tramo vecino.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 11 (`especificacion.md:251`); necesita la excepción de abajo.
**Requisitos**: TR-trazado-012
**ADR**: ADR-0016 (aprobado), nota del 2026-12-21 («D3, nodos de curva»: van en el trazo que lleva el comando) y D8.
**Ensamblado**: Simulation (consulta pública, solo lectura) y Presentation · **APIs de Godot**: ninguna

## Dónde va y por qué (r624)
- **No en la topología de Simulation.** El manejador construye una sección de la red por pieza de cada tramo del plano (`BuildRoadHandler.cs:52-72`), y los anillos (`RoadPlanGraph.Ring`), los ids de los nodos nuevos (`PlanJunctionSet`), `NodeSpacing`, `Overlaps` y el terraplanado (`RoadTerraformingRequest.PiecesOf`) van por tramo. Quitar N allí obliga a unir piezas de dos tramos en todos ellos (6 archivos de núcleo) y a que la simulación deduzca nodos que no están en el trazo, contra la regla 11 y la nota D3 del ADR-0016.
- **En el ensamblador, con una consulta de Simulation.** Una consulta pública y pura en Simulation, `CurveNodesBesideCrossings.Of(RoadPlan, IRoadNetworkReader, IRoadRulesReader)`, dice qué uniones entre tramos seguidos del plano son nodos de curva junto a un cruce. Lee la red por `IRoadNetworkReader`, como el evaluador; Presentation no mira la red, solo le pasa el lector de la red publicada que ya tiene el fantasma (`PlanCut.ReaderOf`, `PlanGhost.cs:215`). El ensamblador funde los dos tramos de cada unión que la consulta nombra. El comando lleva ya el resultado: el manejador no deduce nada y repetir la orden no depende del algoritmo (como en la 079). Si la red cambia entre la vista y la confirmación, la confirmación vuelve a evaluar y rechaza con `result_changed`, como hoy.
- **Coste:** la consulta es local. Por cada unión, mira solo las dos piezas que la tocan y los caminos cercanos (`SectionsNear` en su caja, con el margen de `RoadPlanTopology.Near`), no el plano entero. Corre en cada ensamblado del fantasma; CA-H079b-6 la mide.

## Regla (para los tests)
Una unión N entre los tramos i e i+1 del plano (extremo de i igual al inicio de i+1, sin ancla, giro suave como la 078) **no se pone** si, en alguna de las dos piezas que la tocan (de N al nodo siguiente del trazo), el primer cruce X desde N con otro camino (otro tramo del plano, el propio trazo en otro punto o un camino construido de su nivel) cumple una de estas dos condiciones:
- (a) la otra pieza de N **toca** una rama de X distinta de la que lleva a N, con la misma comprobación que `Touch` (`4·d² ≤ (w + w')²`);
- (b) `d²(N, X) < s²` (`separacion_nodos_min_m`).
Excepción a (b): si X es un nodo ya construido, o queda a menos de `s` de uno (la topología lo llevaría a ese nodo, `OnSectionOrNode`), manda CA-H079-7: `node_spacing`, y N se pone. `[PREGUNTA: aplicada la recomendada, r624]` El usuario dijo «a menos de `s` y causara `overlap`»; con el camino de tierra el caso que lo motiva (35°, a 2 m) está en `d = s`, así que la recomendada aplica (a) sin límite de distancia y añade (b) para no cambiar a `node_spacing` lo que hoy se construye. Se mira una vez cada unión, sin repetir con los tramos ya fundidos (con `s` de separación entre nodos generados, P6b, el siguiente nodo queda lejos del cruce).
Fundir dos tramos: un solo tramo con los puntos y las primitivas de los dos en orden (N queda como punto del trazo sin nodo), las partes ajustadas de los dos, el modo y el inicio del primero.

## Criterios de aceptación
Camino de tierra (1,5 m, `s` = 2 m de `data/`; los tests leen los valores, no los escriben). En cada caso el redondeo gira hacia el lado contrario de la rama cruzada, para que el punto más cercano a ella sea N.
- [ ] CA-H079b-1 (35°, cruce con el propio plano, el lazo de CU-11): nodo de inicio del redondeo a 2 m de X → la consulta lo nombra (2 m · sen 35° ≈ 1,15 m ≤ 1,5 m); el plano ensamblado tiene un tramo menos y la evaluación da la clase que da hoy sin la 079 (ni `overlap` ni `node_spacing` nuevos). A 2,6 m (≈ 1,49 m): se nombra. A 2,7 m (≈ 1,55 m): no se nombra, se pone y el plano es Construible. Test antes que la implementación (aserción que falla con la 079 sola: `overlap`).
- [ ] CA-H079b-2 (90°): a 2 m de X no se nombra (ni toca, 2 m > 1,5 m, ni `d² < s²`) y el plano es Construible con N; a `s − 1` mm se nombra por (b) y el plano es Construible sin N.
- [ ] CA-H079b-3 (camino construido): los dos casos de 35° (2 m: se nombra; 2,7 m: no) con X sobre un camino construido R a más de `s` de sus nodos: al confirmar el de 2 m, R se parte en X y la red no tiene nodo en N; la sección construida va de X al nodo siguiente con el arco dentro.
- [ ] CA-H079b-4 (nodo construido): X es un nodo de la red y N está a `s − 1` mm: no se nombra y el plano da `node_spacing` (CA-H079-7). Con N a `s` o más y tocando una rama de ese nodo a 35°: se nombra.
- [ ] CA-H079b-5 (lo que se ve es lo que se confirma): fantasma, consulta y orden llevan los mismos tramos fundidos (`WhatIsSeenWhileDrawing_IsWhatIsConfirmed` en verde con el caso de CA-1); tras confirmar el de CA-1, borrar la sección que va de X al nodo siguiente se lleva la curva y el recto vecino a la vez, y no queda nodo en N.
- [ ] CA-H079b-6 (coste, sin límite): `TheGhostOfThePlanOfCA83_IsMeasured` en Release anota el tiempo de la consulta junto a los de la 079 (CA-H079-8).
- [ ] CA-H079b-7 (captura, la revisa el usuario): el lazo de CU-11 cruzado a 35° y a 90°, en plano y construido. **Qué debe mirar**: que a 35° el plano se construye y no hay nodo al pie del cruce; que esa curva se selecciona y se borra con su tramo vecino; que a 90° la curva tiene sus nodos y se borra sola.

## Archivos
Producción: 4.
- src/Simulation/Roads/CurveNodesBesideCrossings.cs (nuevo: la consulta, pública y pura; usa `RoadPlanTopology.Near`, `SampleAxis` y la prueba de cruce de `SectionResolver`, que si es privada se llama desde aquí con una función `internal` en el mismo archivo de la consulta, sin tocar el resolvedor)
- src/Presentation/Tools/RoadPlanAssembler.cs (funde los tramos de las uniones nombradas, después de `StrokeNodes.Split`)
- src/Presentation/Tools/PlanGhost.cs (`PlanCut.AssemblerOf` recibe el lector de la red publicada)
- src/Presentation/Tools/RoadPlanController.cs (su ensamblador recibe el mismo lector; a contar al empezar contra `:119-172`: si el controlador no tiene la red publicada a mano al ensamblar, se para y se consulta)
Tests: `tests/Simulation.Tests/Roads/CurveNodesBesideCrossingsTests.cs` (nuevo) y `tests/Presentation.Tests/Tools/PlanCurveNodesTests.cs` (de la 079).

## Texto propuesto para la especificación (regla 11, tras «…no se une ni se quita en silencio.»)
> Excepción: un nodo generado junto a un cruce del trazo con otro camino (o consigo mismo) no se pone si, con él, el tramo del otro lado tocaría la superficie de la rama cruzada, o si queda a menos de `separacion_nodos_min_m` del cruce; con el camino de tierra, son los cruces de menos de unos 48°. El plano se construye como si ese nodo no estuviera y esa curva se borra con su tramo vecino. Si el cruce es un nodo ya construido y el nodo generado queda a menos de `separacion_nodos_min_m` de él, manda la regla anterior (`separacion_nodos`). La herramienta lo decide antes de enviar el trazo: el nodo que no se pone no va en él. [Cambio admin 2026-12-22, decisión del usuario del 2026-12-22: nodo de curva junto a un cruce.]

## Qué cambia en el hash, la huella, los vectores y el soak
- Solo los planos con una unión nombrada: un tramo menos en el comando (otra huella) y un nodo menos en la red. Los demás, igual que con la 079.
- Soak: el hash del día 1 12:00 no cambia (`b8dd4e089ab7259d`; SimCli no construye caminos).

## Fuera de alcance
El coste de fondo (076 y 056); el segundo orden (un nodo que, tras fundir, quedara junto al mismo cruce: no se repite la consulta, y si pasa se rechaza con `overlap` como hoy en la 079).

## Dependencias
- Depende de: 079 (misma rama, antes) y de la excepción en la regla 11 (la escribe la principal).
- Desbloquea: el cierre de CA-H079-9 con el lazo cruzado a 35°.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Consulta de solo lectura: punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (CA-H079b-7; una sesión sin ventana la deja pendiente.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
