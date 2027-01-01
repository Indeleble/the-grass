# Historia 068d: Una recta de milímetros entre dos curvas no da solape

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-27)
> **Rama**: sesion/r974-068b
> **Capa**: Simulación (nodos de curva del plano)
> **Tipo**: Lógica
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-27

## Contexto
**Origen**: «Límites conocidos» de la [068b](historia-068b-las-curvas-de-dos-quiebros-juntos-bajan-del-radio-minimo.md) y deuda solucionable de `production/informes/revisiones/previa-r974-068b.md`. Llega con la herramienta.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 11 (nodo único entre dos curvas seguidas); `logistica/caminos`, reglas 1 y 2. ADR-0016 (nota del 2026-12-21: nodo de curva).

**Causa**: `StrokeNodes` pone el único nodo entre el arco y la recta. En una recta de 11 mm el redondeo al milímetro gira el rumbo 3,4°, más que un giro suave (unos 3°). `SmoothJoin.IsOne` no lo toma por nodo de curva, el nodo pasa a ser una unión de dos ramas y su plataforma no cabe: `overlap`. `RoadPlanLimits` ya acepta esa misma unión como tangente (`StraightStroke.AreTangent`, que cuenta el redondeo). No es el contacto de la 079b: el eje no se pisa.

## Criterios de aceptación
Caso (mm): `(80000,100000) → (100000,100000) → (101275,102208) → (101275,122208)`, camino de tierra.
- [x] CA-H068d-1: ese plano, partido por `StrokeNodes`, se construye sin motivos, al derecho y al revés (fallo inicial: `overlap`). — `MillimetreLineBetweenTwoCurves_IsBuilt`
- [x] CA-H068d-2: lo mismo con giros de 20° a 80° en los dos sentidos, cualquier rumbo y una recta de 1 a 40 mm entre dos curvas de radio completo (barrido con semilla fija). — `MillimetreLinesBetweenTwoCurves_AreNeverRejected` (4.000 trazos, giros de 20° a 80°)
- [x] CA-H068d-3: las piezas de esos planos tienen contorno simple. — `PiecesWithAMillimetreLineBetweenTwoCurves_HaveSimpleContours`
- [x] CA-H068d-4: un solape real se sigue rechazando con `overlap`: otro camino pegado a esas curvas sin nodo común, y el propio trazo que vuelve junto a sí mismo. — `RoadBesideTheCurves_StillOverlaps`, `StrokeThatComesBackBesideItself_StillOverlaps`
- [x] CA-H068d-5: una esquina de verdad entre una recta y un arco sigue siendo una unión, no un nodo de curva. — `CornerBetweenALineAndAnArc_IsANodeOfACurveOnlyWithinTheRounding`
- [x] CA-H068d-7 (previa r985, D1 y D3): el nodo entre dos arcos o entre dos rectas que solo gira el redondeo es de curva; una esquina de verdad entre ellos, no. — `NodeThatOnlyTheRoundingTurns_IsBuilt`, `CornerBetweenTwoArcs_IsAJunction`, `NodeBetweenTwoLines_IsOfACurveOnlyIfItIsAligned`
- [x] CA-H068d-8 (previa r985, D2): una recta de milímetros no esconde una esquina, en un tramo, en dos o en tres, ni si la recta ya está construida. — `CornerHiddenInALineOfMillimetres_IsRejected`, `CornerOfTwoLinesHiddenInAThird_IsRejected`, `CornerHiddenInALineOfTheNetwork_IsRejected`
- [x] CA-H068d-9 (regla 4 de los nodos): un quiebro que se quedó sin arco no es un nodo, aunque ahí arranque otro arco o parezca alineado; una esquina junto a un arco de radio completo lo sigue siendo. — `KinkWithNoArcWhereAnotherArcStarts_IsNoNode`, `CornerBesideAnArcOfTheRadius_IsANode`
- [x] CA-H068d-10: barrido con semilla, cualquier rumbo, dos o tres giros de 3° a 145° y tramos de 0,5 a 2,5 m: ningún motivo, con la separación de nodos de `data/` y con la mínima del esquema; y un trazo que vuelve sobre sí a menos de su ancho se rechaza siempre. Incluye las U de 150° a 180° con más de un ancho entre sus lados. — `ShortLegsOnAnyHeading_AreNeverRejected`, `UWithItsSidesMoreThanAWidthApart_IsNeverRejected`, `SquareUWiderThanTheRoad_IsBuilt`, `SlightTurnBesideASharpOne_IsNeverRejected`, `StrokeThatComesBackWithinItsWidth_IsAlwaysRejected`
- [x] CA-H068d-6: hash del día 1 sin cambios (12:00, `1622e6deff71784a`). — medido, igual

## Archivos (6)
- `src/Simulation/Geometry/StraightStroke.cs`: el criterio único: `GoOn` (qué giro es redondeo), `HidesACorner` (una recta de milímetros que tapa una esquina) y `TurnsAt`.
- `src/Simulation/Geometry/StrokeNodes.cs`: no corta en un quiebro que se quedó sin arco.
- `src/Simulation/Geometry/JointWay.cs`: `Of`, sacado de `RoadPlanLimits` (refactor).
- `src/Simulation/Roads/RoadPlanJunctions.cs`: `SmoothJoin` usa ese criterio, y el corte del nodo toma el rumbo del lado más largo.
- `src/Simulation/Roads/RoadPlanLimits.cs`: rechaza la esquina escondida dentro de un tramo.
- `src/Simulation/Roads/SectionEnds.cs`: usa el mismo criterio.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (basta el punto del día 1).
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Evidencias
**Fallo inicial** (`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~MillimetreLine" -m:1`): 4 fallan, 5 pasan.
```
MillimetreLineBetweenTwoCurves_IsBuilt: Assert.Empty() Failure: Collection: ["overlap", "overlap"]
MillimetreLinesBetweenTwoCurves_AreNeverRejected: 589 of 4000
CornerBetweenALineAndAnArc_IsANodeOfACurveOnlyWithinTheRounding(11, True): Expected: True, Actual: False
```
Los tests del solape real pasaban antes y siguen pasando.

**Verde final**:
- Rápidas de la solución: Simulation 10.873 (1 omitido) y Presentation 3.093; 0 fallan. `dotnet format` limpio en las carpetas tocadas.
- Lentas en Release: `Geometry` 44 y `Roads` 30; 0 fallan.
- SimCli Release, semilla 1, día 1: 12:00 `1622e6deff71784a`, 24:00 `1ba03d3a9faf04ae`, los de la línea base.

**Arreglos de la previa `r985`** (D1, D2, D3 y la deuda de los clics a menos de 2 m). Fallo inicial:
```
NodeThatOnlyTheRoundingTurns_IsBuilt("two arcs", False): Assert.Empty() Failure: Collection: ["overlap", "overlap"]
CornerHiddenInALineOfMillimetres_IsRejected (los 5 casos): Assert.All() Failure: 3 out of 4 items in the collection did not pass
NodeBetweenTwoLines_IsOfACurveOnlyIfItIsAligned(12, 1): Expected: True, Actual: False
KinkWithNoArcWhereAnotherArcStarts_IsNoNode: Assert.DoesNotContain() Failure: Item found in collection
SlightTurnBesideASharpOne_IsNeverRejected(4, 135): 17 of 8000
```
- **D3**: el plano exacto del informe ya se construía antes del arreglo; el defecto se reproduce con `NodeBetweenTwoLines_…(12, 1)`.
- **Dos causas, no una.** La primera es la del informe: `SmoothJoin` solo admitía una recta con un arco. La segunda la encontró el barrido: con giros de 3,0° a 3,3° junto a otros de más de 142°, el quiebro suave se queda sin arco y `StrokeNodes` ponía el nodo justo en él. También llegaba con clics a 2 m o más.
- **Barrido grande** (una vez, con otras semillas y el código final): 21.000 trazos de `ShortLegs…` y 18.000 de `SlightTurn…`, 0 rechazados. En los tests quedan 1.500 y 2.500 por caso, para que sean rápidos.
- **Fuera del barrido**, solo lo que puede pisarse o tiene los extremos demasiado juntos: dos giros cerrados seguidos hacia el mismo lado que suman más de 150° y dejan menos de un ancho entre sus lados; los trazos cuyo primer y último lado se cruzan o quedan a menos de un ancho; y los que tienen sus extremos, que son nodos, a menos de la separación mínima (`node_spacing`).

**Verde final de los arreglos**: rápidas de la solución, Simulation 10.901 (1 omitido) y Presentation 3.093, 0 fallan; lentas de `Geometry` y `Roads` en Release, 71, 0 fallan; SimCli Release, semilla 1, día 1: 12:00 `1622e6deff71784a`, 24:00 `1ba03d3a9faf04ae`, sin cambios.

**E1 de la previa `r991`** (2026-12-27): era un filtro de más y un texto falso, no un rechazo falso. Solo cambian tests y fichas, así que no hay fallo inicial: el código de `src/` ya lo hacía bien.
- La U cuadrada de 2 a 4 m se construye, al derecho y al revés. La de 1,5 m o menos da `min_ring`, y la de 1,51 a 1,8 m, `node_spacing`: sus extremos quedan a menos de 2 m (`NarrowerSquareU_IsRejected`).
- Sondeo con clics a 2-2,5 m y dos giros que suman de 150° a 180°: 9.919 trazos con un ancho o más entre los lados, 0 rechazados. De los 994 con menos, 977 también se construyen (el arco recorta la esquina que se acercaba) y 17 dan `min_ring`.
- El barrido descartaba esas U por dos sitios, `FoldsBack` (solo miraba los ángulos) y `ComesBack` (pedía dos anchos). Ahora los dos miden la distancia entre los lados y piden uno.

**Límites conocidos**: ninguno por debajo ni por encima de 2 m en lo barrido. Se corrige lo que decía esta ficha: el `overlap` de un giro suave junto a uno cerrado sí llegaba con la herramienta.

**Decisiones propias**: ninguna de diseño. Una esquina junto a un arco que cumple el radio mínimo sigue siendo un nodo (modo curva); solo los arcos por debajo del mínimo, que vienen de dos quiebros juntos, señalan un quiebro sin arco.

**Deuda**: TD-497 (EXACTA, M) ya tiene historia, la 090.

## Revisión de código
Pendiente de la revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-27 (cierre en lote) · **Evidencias**: 2026-12-27-bateria-e.md (commit 56c23eaf5), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: el usuario acepta las capturas de 085, 096, 097, 101, 101b, 149, 149b, 152 (con Terreno abriendose en Excavar) y 089b, y aprueba cerrar el lote de 20 (2026-12-27)
