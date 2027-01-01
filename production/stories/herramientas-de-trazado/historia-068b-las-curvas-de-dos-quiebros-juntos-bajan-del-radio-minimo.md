# Historia 068b: Las curvas de dos quiebros muy juntos bajan del radio mínimo

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-27)
> **Rama**: sesion/r974-068b
> **Capa**: Simulación (redondeo y evaluador de caminos)
> **Tipo**: Lógica
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-27

## Contexto
**Decisión del usuario (2026-12-24): «Curvas sin limite»** (`interfaz/herramientas-de-trazado`, regla 11, «Dos quiebros muy juntos»; `logistica/caminos`, regla 2): si las curvas de radio mínimo de dos quiebros seguidos no caben en el tramo que comparten, las dos bajan del radio mínimo lo que haga falta, sin tope, y el plano se puede construir. Solo en ese caso.

**Cómo está hoy**: `StraightStroke.DropOverlapping` descarta las dos curvas que se pisan, `Fillet.Round` no da arco si no cabe en el lado, y `RoadPlanLimits.ReasonsOf` rechaza todo arco bajo el mínimo. La orden de construir solo lleva trazos (`BuildRoadSection`), y el evaluador los recibe partidos en un tramo por cada par de nodos (079): la excepción se **reconoce por la geometría de todo el plano** (dos curvas tangentes, seguidas o separadas por una recta, cuyas curvas de radio mínimo no cabrían), sin campo nuevo en la orden, para que un mod no pueda quitarse el radio mínimo. Un arco partido en dos mitades por un nodo cuenta como uno.

[PREGUNTA: aplicada la recomendada] (especificación, Preguntas abiertas, 22–25): mismo radio para las dos curvas; sin aviso nuevo; si no sale arco en milímetros, el quiebro queda como se dibujó y se acepta; solo modo recto, sin cambiar mover un nodo.

## Criterios de aceptación
Caso mínimo (mm): `(100000,100000)→(120000,100000)→(106000,110000)→(126000,110000)`, camino de tierra (radio mínimo 3 m).
- [x] CA-H068b-1: `StraightStroke.Round` da dos arcos tangentes, en orden y sin pisarse, de radio menor que el mínimo e iguales entre sí (± 1 mm de flecha), que juntos usan el tramo compartido (test sin Godot; fallo inicial: no hay ningún arco). — `TwoKinksWithoutRoom_ShareTheLegWithArcsOfOneRadius`, `TwoUnevenKinks_HaveTheSameRadius`, `KinksInARow_HaveTheirArcsInOrderAndTangent`
- [x] CA-H068b-2: ese plano, partido por `StrokeNodes` como lo manda la herramienta, sale Ajustada, sin `min_radius` ni motivo nuevo, y `roads.build` lo acepta (test sin Godot; fallo inicial: `min_radius`). — `KinksWithoutRoomForTheirArcs_AreBuilt("smallest")`. El evaluador no da motivo ni ajuste; el «Ajustada» lo pone la marca de la herramienta (`IsAdjusted`)
- [x] CA-H068b-3: lo mismo con el plano recorrido al revés, con los dos quiebros en el mismo sentido y con tres quiebros seguidos. — `KinksWithoutRoomForTheirArcs_AreBuilt` (al revés, mismo sentido, tres seguidos), `…_AreBuiltHoweverThePlanIsWritten`
- [x] CA-H068b-4: sin tope: con el tramo compartido tan corto que no sale arco en milímetros, el quiebro queda como se dibujó y el plano se construye. Si el otro quiebro sí saca arco y llega a ese vértice sin tangencia, esa unión queda exenta del `min_radius` de la 084 (CA-H084-2 y 2b), dentro de un tramo o entre dos. — `NoLegIsTooShort`, `KinksTooCloseForAnyArc_AreLeftAsDrawn`, `ArcThatReachesAKinkLeftAsDrawn_IsBuilt`, `KinksInARowWithLongEnds_AreNeverRejectedForTheRadius`.
- [x] CA-H068b-5: solo en ese caso: un quiebro solo con un lado corto, un quiebro que no cabe en un lado no compartido y un arco suelto bajo el mínimo escrito a mano en la orden siguen dando `min_radius`. — `KinkWithoutRoomOnASideItDoesNotShare_IsStillRejected`, `ArcUnderTheRadiusOnItsOwn_IsStillRejected`, `ArcsUnderTheRadiusOnTheirOwn_AreAlwaysRejected`, `ArcTighterThanTheLegAsksFor_IsStillRejected`, `KinksInARowWithAShortEnd_AreRejectedForTheRadius`
- [x] CA-H068b-6: las piezas del caso mínimo y de radios menores que medio ancho tienen contorno simple y antihorario. — `PiecesOfTightKinks_HaveSimpleContours` (anchos de 1,5 y 4 m)
- [x] CA-H068b-7: los planos construibles de los tests de 038/039/040/057/066/067 no cambian; hash del día 1 sin cambios (`b8dd4e089ab7259d` a las 12:00). — tests de `Geometry` y `Roads`; cambian solo los que fijaban el rechazo de antes (ver Evidencias). Valor vigente del hash: `1622e6deff71784a`; medido, igual

- [x] **Hecho en la [068b-2](historia-068b-2-la-etiqueta-no-dice-radio-minimo-en-las-curvas-mas-cerradas.md)** — CA-H068b-8 (previa de la 041, 2026-12-26): la etiqueta del plano del caso mínimo sale «Ajustada» **sin** `tools.reason.min_radius`, aunque sus arcos lleven `IsAdjusted` (CA-H068b-2 y `pruebas.md` CU-05): el texto «Limitada por el radio mínimo» (041c) sería falso, porque quedan por debajo y el mínimo no las limita. Una curva abierta al radio mínimo sigue diciéndolo (test en `tests/Presentation.Tests`).

**Antes de desarrollar, contar o partir** (práctica de épica 1): CA-H068b-8 toca al menos `src/Presentation/Tools/PlanMarkBuilder.cs`, que hoy solo sabe de cada tramo si se ajustó (`SectionSource.IsAdjusted`, `PlanGhost.cs`), no si bajó del mínimo. Con los 5 de abajo son 6 o 7: la principal decide si el criterio pasa a una parte de Presentación de esta historia.

## Archivos
**Reales: 6.** Los cinco de abajo y `src/Simulation/Roads/PlanRows.cs` (nuevo: vuelve a unir los tramos del plano en trazos), separado de `TightKinks.cs` por tamaño.

Producción, contada contra `main` en `1827662c` (5, sin CA-H068b-8):
1. `src/Simulation/Geometry/StraightStroke.cs`: repartir el tramo en vez de `DropOverlapping`.
2. `src/Simulation/Geometry/Biarc.cs` (`Fillet`): arco con el alcance dado, sin radio mínimo.
3. `src/Simulation/Roads/TightKinks.cs` (nuevo): qué arcos del plano entran en la excepción.
4. `src/Simulation/Roads/RoadPlanLimits.cs`: `Clamped`, que ya recibe el plano entero, marca esos arcos (siempre recalculados) y `ReasonsOf` no los rechaza.
5. `src/Simulation/Roads/RoadPlan.cs`: la marca en `RoadPlanSection`.

Repaso r788 contra `af97825f` (leído, sin ejecutar): `DropOverlapping` sigue en `StraightStroke.cs:202-212` y los cinco archivos están libres.

**No toca** `RoadPlanEvaluator.cs` (reclamado por `r691-079b`) ni `RoadPlanJunctions.cs` / `RoadPlanTopology.cs` (`r778-caminos-074`, sin integrar): `RoadPlanTopology` ya llama a `Clamped`. Si para CA-H068b-2 o 6 hiciera falta alguno (por ejemplo, un motivo de solape del evaluador), la sesión para y avisa: no cabe en los 5.

## Fuera de alcance
Modos curva y libre (`StrokeFitting.cs`), mover un nodo en Editar y la esquina interior (pregunta 19).

## Dependencias
- Depende de: 068 (las piezas aguantan quiebros cerrados). Tras la 084 (mismos `StraightStroke.cs` y `RoadPlanLimits.cs`).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (basta el punto del día 1).
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Evidencias
**Fallo inicial**: `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~TightKinksTests|FullyQualifiedName~TightStraight|FullyQualifiedName~StraightStrokeTests|FullyQualifiedName~RoadPlanLimitsTests" -m:1`: 30 fallan, 66 pasan.
```
TwoKinksWithoutRoom_ShareTheLegWithArcsOfOneRadius: Expected: [False, True, True, False], Actual: [False, False, False]
KinksWithoutRoomForTheirArcs_AreBuiltHoweverThePlanIsWritten(name: "smallest"): Assert.Empty() Failure: Collection: ["min_radius", "min_radius"]
TwoKinksCloserThanTheirCuts_AreBuilt(offsetMm: -10): Expected: Buildable, Actual: NotBuildable
```

**Verde final** (código en su último commit):
- `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Simulation 10.844 (1 omitido) y Presentation 3.045; 0 fallan. Build sin warnings y `dotnet format` limpio.
- Lentas de `Geometry` y `Roads` en Release: 71, 0 fallan.
- SimCli Release, semilla 1, día 1: 12:00 `1622e6deff71784a`, 24:00 `1ba03d3a9faf04ae`, los de la línea base.
- Sonda temporal (borrada; anterior al último `fix`, que repite el barrido de 20.000 del test): 120.000 trazos al azar de 2 a 4 quiebros con tramos de 1 mm a 15 m, enteros, partidos y al revés: ninguno da `min_radius`.

**Segundo fallo inicial** (visto al releer el código): dos curvas que caben justas bajaban del radio mínimo por 1 mm de flecha. `KinksWithJustTheRoomOfTheirArcs_KeepTheMinimumRadius`: `Assert.All() Failure: 1 out of 4 items in the collection did not pass`.

**Arreglos de la previa `r979`** (hallazgos 1 a 4). Fallo inicial, `TightKinksTests`: 7 fallan, 46 pasan.
```
RingWithTwoKinksWithoutRoom_IsBuiltWhereverItStarts: Assert.Empty() Failure: Collection: ["min_radius"]
RingWithAKinkWithoutRoomBeforeItsClosingCorner_IsStillRejectedWhereverItStarts: Assert.Contains() Failure: Not found: "min_radius"
ArcUnderTheRadiusBesideACornerBetweenSections_IsStillRejected: Assert.Contains() Failure: Not found: "min_radius"
LegAsShortAsTheDataAllow_IsBuilt(5, 120): Assert.Empty() Failure: Collection: ["overlap", "overlap"]
```
El último no se arregla aquí: es el `overlap` de un quiebro suave junto a uno cerrado, y el caso sale del test (la 068d lo arregla y lo devuelve). Verde final: rápidas de la solución, Simulation 10.857 (1 omitido) y Presentation 3.088, 0 fallan; lentas de `Geometry` y `Roads` en Release, 71, 0 fallan; hash del día 1 igual (12:00 `1622e6deff71784a`, 24:00 `1ba03d3a9faf04ae`); `dotnet format` limpio.

**Tests anteriores que cambian**: `TwoKinks_…` (039) y `TwoKinksCloserThanTheirCuts_…` (caminos 008) fijaban el rechazo que la decisión del usuario quita; `GridStrokes_…` ya no exige el radio mínimo; `RoundedStrokes_…` admite quiebros sin arco junto a uno cerrado. Dos recuentos medidos: 829 → 846 rectas cortas entre curvas (077) y la tabla de motivos de la 079 (165, 53 → 164, 50). En esa tabla aparece un trazo «construible → `junction_branches`»: antes se rechazaba por `min_radius`, y cruza otro trazo que ya se rechazaba.

**Cómo se reconoce**: `TightKinks` une los tramos en trazos, deduce los clics desde los arcos y comprueba la misma regla que `StraightStroke`, con el error que mete el milímetro. Nada en la orden lo pide.

**Límites conocidos**:
- Dos arcos cerrados y seguidos escritos a mano que equivalgan a dos quiebros juntos se aceptan: son lo mismo que dibuja la herramienta. Un arco suelto, entero o partido por la mitad, se rechaza; partido fuera de la mitad o en tres se acepta, porque cada trozo cumple el reparto y no se distingue de dos quiebros. Para que dos quiebros iguales no se confundan con un arco partido, la herramienta sube 1 mm la flecha de uno.
- El `overlap` de un quiebro suave junto a uno cerrado **sí llegaba con la herramienta**, con los clics a 2 m o más, y no solo por debajo, como decía esta ficha. Lo arregla la [068d](historia-068d-una-recta-de-milimetros-entre-dos-curvas-no-da-solape.md) en esta misma rama, también con `min_node_spacing_m` a 0,5 m: no queda deuda. `LegAsShortAsTheDataAllow_IsBuilt` recupera los casos (4, 140) y (5, 120).
- El `overlap` con una recta de milímetros entre dos curvas de radio completo, que sí llegaba con la herramienta, lo arregla la [068d](historia-068d-una-recta-de-milimetros-entre-dos-curvas-no-da-solape.md) en esta misma rama.
- Un trazo en U con menos de un ancho entre sus lados puede dar `min_ring` u `overlap`, y con los extremos a menos de `min_node_spacing_m`, `node_spacing`. Con más sitio se construye: una U cuadrada con clics a 2 m deja medio metro libre (test en la [068d](historia-068d-una-recta-de-milimetros-entre-dos-curvas-no-da-solape.md)).

**Decisiones propias**
`[PREGUNTA: aplicada la recomendada: por debajo de 10 mm de alcance no se hace arco (`Fillet.LeastReachMm`): el redondeo al milímetro lo gira tanto como el propio arco]`
`[PREGUNTA: aplicada la recomendada: un clic alineado entre dos quiebros cuenta como nodo, no como quiebro: no hay tramo compartido y se rechaza como antes]`

**Deuda**: TD-528 y TD-529 (EXACTAS) las pagó la 084 y constan cerradas. TD-171 (EXACTA, M) trata del trazo libre, que no cambia. Ninguna CARPETA trata de lo que cambia aquí.

## Revisión de código
Pendiente de la revisión independiente previa a la integración. `StraightStroke.cs` (unas 370 líneas) y `Biarc.cs` (unas 340) pasan del umbral orientativo de 300; partirlos subiría a más de 6 archivos.

## Notas de cierre
**Cerrada**: 2026-12-27 (cierre en lote) · **Evidencias**: 2026-12-27-bateria-e.md (commit 56c23eaf5), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: el usuario acepta las capturas de 085, 096, 097, 101, 101b, 149, 149b, 152 (con Terreno abriendose en Excavar) y 089b, y aprueba cerrar el lote de 20 (2026-12-27)
