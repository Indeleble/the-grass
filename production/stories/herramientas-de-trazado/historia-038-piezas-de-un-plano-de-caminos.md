# Historia 038: Las piezas de un plano de caminos (tramos, quiebros y uniones)

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Bloqueada (historia de núcleo: falta la revisión de criterios de `qa-tester` antes de `Lista`, regla «Revisión independiente y agentes especialistas» 2 de `sesiones.md`; la pide la principal)
> **Capa**: Núcleo (geometría de caminos, sin Godot)
> **Tipo**: Lógica
> **Estimación**: M-L (Opus, como las de caminos 004-005)
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-19

## Contexto
**Origen**: análisis `production/informes/revisiones/analisis-caminos-2026-12-19.md` (prueba del usuario del 2026-12-19, capturas `caminomal.png` y `caminomal2.png`). El plano se dibuja como una cinta por trazo porque **nadie entrega las piezas**: `RoadPlanJunctions.FindCauses` (`src/Simulation/Roads/RoadPlanJunctions.cs:131-154`) construye con `CompoundJunction.Merge` la plataforma y las tiras de cada unión, las usa para las causas y la cota, y las descarta. `PlanEvaluation` no lleva geometría y `PublishedRoadNetwork` solo lleva ejes.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 11 «Camino fantasma» (la geometría «uniones y su partición en polígonos … es exactamente la del clic») y Requisitos visuales «Plano sobre el terreno» («la simulación entrega tramos y uniones como polígonos que no se solapan: cada zona tiene un solo dueño»); `pruebas.md`, invariantes I1, I2, I9 e I10 y catálogo CU-01, CU-02, CU-05, CU-11. `logistica/caminos` (aprobada), regla 1 «Límites de las uniones», «Uniones cercanas» (U2) y Requisitos visuales «Continuidad».
**Prototipo**: `prototypes/geometria-uniones/README.md`, enfoque C (PROCEED): forma A (plataforma con esquinas redondeadas `union_radio_esquina_m` = 2, tope `union_tangente_max_m` = 3, una tira por rama) en la simulación; huecos 0 y solapes 0 en los 8 casos.
**Requisitos**: TR-trazado-001, TR-trazado-003
**ADR**: ADR-0016 (aprobado) D4 (partición topológica con lista de vértices compartida, forma canónica, identificador estable) y D6 (la geometría del fantasma la calcula `Presentation` llamando a la simulación); ADR-0016 D8 (una sola implementación: el evaluador usa la misma función).
**Ensamblado**: Simulation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H038-1: una función pura pública (nombre provisional `RoadPlanPieces.Of(plano, lector de la red, reglas)`) devuelve la partición del plano: una lista de vértices `Mm2` compartida; por pieza, su contorno (índices), su tipo (tira de tramo, plataforma de unión, nodo de 2 ramas: quiebro o cambio de ancho), su identificador según ADR-0016 D4 (provisional en el plano) y la parte del plano a la que pertenece; y **las aristas del borde** (pares de índices que solo tiene una pieza), calculadas dentro de `Simulation` con `SharedVertexList.Border`. `SharedVertexList` es `internal` (`SharedVertexList.cs:10`) y sigue así: lo que la 040 lee desde `Presentation` es esta salida pública, no la clase.
- [ ] CA-H038-2 (I9): las piezas son disjuntas salvo en sus bordes y su unión es la de las bandas de los tramos y los polígonos de unión, en el escenario de `caminomal2.png`: cuatro trazos rectos en zigzag con desvíos de 30°, 60°, 90° y 150° (el de 150° deja 30° entre las ramas: el límite que se admite, como CU-01 y CU-05) y dos trazos que se cruzan a 60°, con anchos 1,5 y 4 m.
- [ ] CA-H038-3: ningún contorno se cruza consigo mismo (polígono simple) en un desvío de 30°, 45°, 90° o 135° con 1,5 y 4 m de ancho: el defecto del borde interior de `caminomal2.png`. Aserción que falla hoy: no hay piezas que medir (la función no existe; las firmas se dejan compilando primero, práctica 7).
- [ ] CA-H038-4 (I9 en cada caso, los del prototipo `geometria-uniones`): dos trazos del plano que se cruzan dan un nodo X con una sola plataforma (CU-02, CU-11; prototipo `x_obl`); un trazo que acaba sobre otro da una plataforma de 3 ramas a 90° y a 30°, el límite exacto que se admite (CU-01; `t90`, `t30`); tres ramas a 120° dan una Y de una plataforma (`y3`); un nodo de 5 ramas, `union_ramas_max`, da una plataforma (CU-04; `star5`); un anillo de 4 nodos da piezas cuya unión tiene el hueco interior sin cubrir (`anillo`); dos uniones a menos de `union_distancia_min_m` dan una unión compuesta con un solo polígono (U2, CU-07; `lateral`); anchos 1,5 y 4 m en la misma unión (CU-10; `anchos`). `ladera10` no aplica a la partición: las piezas son la planta y la cota de la plataforma es de `RoadPlanElevation`; un test lo fija (el mismo plano sobre llano y sobre una ladera del 10 % da las mismas piezas). Con un camino del lector de la red, la plataforma y las tiras del tramo existente partido salen marcadas «existente que cambia» (ADR-0017 D9).
- [ ] CA-H038-5: cada tramo tiene una sola tira aunque tenga uniones en los dos extremos (ninguna zona con dos dueños; caso de TD-245, geometría 018).
- [ ] CA-H038-6: `RoadPlanJunctions` obtiene sus uniones de la misma función (sin un segundo cálculo): las paradas y las aristas del plano que hoy se arman en el constructor de `RoadPlanChecks` (`RoadPlanEvaluator.cs:161-180`: reutilizados, anillos, `Clamped`, `FootbridgePlan.Normalised`) se sacan a una función que usan los dos; los tests de `RoadPlanEvaluator` siguen en verde y la huella del plano no cambia (las piezas son derivadas, no estructurales: ADR-0016 D3 y D8).
- [ ] CA-H038-7 (I7 e I10, determinismo): el hash de las piezas es el de I7: topología y geometría canónicas **sin identificadores**, con las coordenadas cuantizadas a `tolerancia_geometrica_m` (función y escritor de ADR-0002); dos construcciones dan el mismo hash; girar el caso 17° o 90° o trasladarlo a (3900, 3900) da la misma topología y la misma geometría tras deshacer la transformación (± `tolerancia_geometrica_m`).
- [ ] CA-H038-8: extremo libre de un trazo: la tira acaba recta en el nodo, como la construye hoy la simulación. **Decisión del usuario D-1 (2026-12-19): extremo recto.** Un remate redondo sería otra historia con su propagación a `logistica/caminos`.
- [ ] CA-H038-9 (identificador estable, ADR-0016 D4): añadir al plano un trazo lejano (que no toca ninguna unión existente) no cambia el identificador, el contorno ni el orden de los vértices de las piezas que ya había; y en una unión compuesta el identificador es el del menor de sus nodos.
- [ ] CA-H038-10: el coste de la función para el plano de CA-83 (1 km, 40 nodos) se mide y se anota (p95); el presupuesto de ADR-0016 D6 es ≤ 2 ms por fotograma. Si lo pasa, se anota en la ficha y se abre una historia de incremental; no bloquea esta.

## Notas de implementación
- Comprobado en `a79dbf7d`: `JunctionBuilder` exige al menos 2 ramas (`JunctionBuilder.cs:170`) y ya prueba quiebros (`JunctionShapeTests.Build_BendAtAnyAllowedAngle_StillPartitions`); `SharedVertexList.Border` da el contorno de las aristas que solo tiene una pieza, pero es `internal` (`SharedVertexList.cs:10`, revisión previa, hallazgo 3): la función de esta historia, en el mismo ensamblado, lo usa y entrega las aristas del borde en su salida pública (CA-H038-1). Si hiciera falta cambiar `SharedVertexList`, sería el 6.º archivo: se para y se parte (tiras de tramo por un lado, uniones y borde por otro).
- `CompoundJunction.Merge` corta cada tira donde la toma la unión del otro extremo (`BranchAxis.JoinFarEnd`): la función de esta historia junta esas tiras en una por tramo, o las reparte sin solape; no se reescribe el constructor de uniones.
- Sin datos nuevos: los límites y la forma salen de `data/logistics/roads/junctions.jsonc` (caminos 028) por `IRoadRulesReader`.

## Archivos
Producción: 3 seguros y 2 condicionales (5 como mucho), recontados contra `0f66c30e` tras la revisión previa (hallazgo 3).
- src/Simulation/Roads/RoadPlanPieces.cs (nuevo: la partición del plano y las aristas del borde)
- src/Simulation/Roads/RoadPlanJunctions.cs (toma las uniones de la función nueva en lugar de calcularlas aparte)
- src/Simulation/Roads/RoadPlanEvaluator.cs (el constructor de `RoadPlanChecks`, `:161-180`, deja de armar las paradas y aristas aparte: las saca a la función que comparten)
- src/Simulation/Geometry/JunctionPieces.cs (si hay que exponer el corte de cada rama para coser la tira del tramo)
- src/Simulation/Roads/RoadPlanTopology.cs (solo si las aristas del plano con sus cruces no se pueden pedir sin evaluar; si no, no se toca)

## Fuera de alcance
Redondear los quiebros del modo recto (039); dibujar (040); el fantasma hasta el cursor (046); publicar las piezas de la red construida ([052](historia-052-la-red-publicada-lleva-las-piezas.md), propuesta P-1 del informe de análisis); el remate redondo del extremo libre (descartado por D-1); pasarelas (sus pilares y tablero son de ADR-0018).

## Casos de prueba
Los de `pruebas.md` citados (CU-01, CU-02, CU-04, CU-05, CU-07, CU-10, CU-11; I1, I2, I7, I9, I10), los del prototipo `geometria-uniones` (`t90`, `t30`, `x_obl`, `y3`, `anchos`, `star5`, `lateral`, `anillo`; `ladera10` como test de que la cota no cambia la planta) y el escenario de `caminomal2.png` de CA-H038-2.

## Evidencias
**Exigido**: test xUnit antes que la implementación; **Fallo inicial** con la aserción que falla (práctica 7) y **Verde final** (los rellena /dev-story).

## Dependencias
- Depende de: geometría 010, 011 y 018 (Hechas); caminos 004, 005 y 028 (Hechas).
- En serie con 039 por `RoadPlanEvaluator.cs` (la 039 puede ir antes: está `Lista` y esta espera al `qa-tester`); no depende de ella ni la desbloquea.
- Desbloquea: 040, 046 y 052.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (La función es pura y el evaluador no entra en el hash: basta el punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: lo visible es la 040.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
