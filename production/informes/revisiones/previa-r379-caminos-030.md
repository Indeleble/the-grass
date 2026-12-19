# Revisión previa: sesion/r379-caminos-030

> **Fecha**: 2026-12-19 · **Revisor**: r381-previa-r379 (Opus, solo lectura) · **Rama**: `sesion/r379-caminos-030` (77671e0b..a0954f73)
> **Historia**: `production/stories/caminos/historia-030-union-sobre-un-tramo-en-reemplazo.md` · **Origen**: M1 de `2026-12-19-caminos-revision-independiente.md`

## Filtro sin modelo
- `comprobar-premisas.ps1` sobre `src/Simulation/Roads/RoadPlanEvaluator.cs` y `tests/Simulation.Tests/Roads/BuildRoadTests.cs`: sin hallazgos.
- Batería: último registro `2026-12-19-bateria-b.md` (main cc04f63f, PASS); la rama no se ha compilado aquí (otra sesión compila). La ficha anota `Roads` 637/637 y rápidas en verde.

## Lo comprobado y correcto
- `BeingReplaced` entra en `CutsOfUnfinishedRoads` (`RoadPlanEvaluator.cs:244-246`): la T por la mitad (`endZ` 100000, extremo exacto sobre el eje, `RoadPlanTopology.cs:173-178`) y la X (`endZ` 120000) dan `unfinished_road` con el id del tramo; vista previa y `roads.build` usan el mismo evaluador, y el rechazo deja el hash igual.
- Original y sustituto: A–B (En reemplazo) ahora rechaza la T; A–B' (Confirmado sin empezar / En obra) ya la rechazaba. Unir al nodo A (compartido con A–B') o a B' (nodo del sustituto) se permite, coherente con cómo se tratan hoy los extremos de un tramo sin terminar (la red los conserva).
- Estados vecinos: Replaced, Split, Cancelled y Dismantled son finales y salen de la rejilla (`RoadNetwork.cs:179-182`), no son candidatos; Dismantling y Cut con T solo podrían darse en pasarelas, que ya rechaza `FootbridgePlan.cs:163` (regla 9); Cut en camino es estable (igual que `SplitSectionHandler`, `EditRoadHandlers.cs:246`).
- CA-H030-3 es una guarda real: protege de ampliar el rechazo a Built (pasaba antes y debe seguir pasando).
- Determinismo y hash: solo cambia la clase de planos que cortan un tramo En reemplazo; una partida sin reemplazos no cambia. Sin Godot, sin números de diseño.
- Fallo inicial con aserción (`Expected: NotBuildable, Actual: Buildable`; `Assert.False` en CA-2); `test(...)` antes que la implementación; 1 archivo de producción; ficha con Evidencias y `## Revisión de código`.

## Hallazgos

### M1 (medio). Unir al nodo que desaparece (B) deja la misma unión huérfana
- **Dónde**: `RoadPlanEvaluator.cs:240-246` solo mira paradas `OnSection`; nada comprueba el estado de una parada `ExistingNode` (`RoadPlanTopology.cs:185-194`, `BuildRoadHandler.cs:124`).
- **Escenario**: A–B construido; mover B a B' deja A–B En reemplazo y A–B' de sustituto (`EditRoadHandlers.cs:79-87`, `Retire` → `Replace`). B ya no tiene ningún tramo vivo que no esté En reemplazo. El jugador traza C de (100000, 80000) a B, o una T sobre A–B a menos de `MinNodeSpacingMm` de B (la regla 1 la convierte en `ExistingNode` B, `RoadPlanTopology.cs:191-194`), o un trazo que pasa junto a B (`PassedNodes`), o uno que reaprovecha A–B (`reused_road`, que además se salta `CutsOfUnfinishedRoads` en `PieceReasons`, `RoadPlanEvaluator.cs:267-272`). Todo es construible. Al terminar A–B', `EndReplacementsBy` pasa A–B a Replaced (`RoadNetwork.cs:197-208`): C acaba en B sin nada más y la unión que el jugador confirmó desaparece sin aviso; es el daño de M1 por la puerta del nodo.
- **Arreglo propuesto** `[PREGUNTA: aplicada la recomendada]`: rechazar con la misma razón la parada `ExistingNode` cuyos tramos vivos están todos En reemplazo (A y B' siguen valiendo porque tienen A–B'), y el reaprovechamiento de un tramo En reemplazo. Tests: unir en B, T a menos del espaciado de B, y unir en A y en B' sigue construible. Mismo archivo de producción.

### m1 (menor). El texto de `unfinished_road` no describe un tramo En reemplazo
- **Dónde**: `data/locale/es/tools.po:139` («El camino al que se une aún no está terminado»), `data/locale/en/tools.po:139`; comentario de `RoadPlanReasons.cs:53-55` («a section whose works are not over»), ya desfasado.
- **Escenario**: el jugador ve A–B construido y recorrido (espec. `caminos`, transición «Construido o Cortado → En reemplazo: se sigue recorriendo como construido»); al unirle C le dicen que no está terminado, lo que contradice lo que ve.
- **Arreglo propuesto**: código propio `road_being_replaced` en `RoadPlanReasons.cs` con texto en `es` y `en` («El camino al que se une va a ser sustituido» / «The road it joins is going to be replaced») y entrada en el glosario; como mínimo, actualizar el comentario de `UnfinishedRoad`. Lo aplicaría también al nodo de M1.

## Descartados (con motivo)
- **CA-H030-2 a nivel de red con `Network.Replace`**: el comando de mover B llama exactamente a `network.Replace(old, replacement)` para un tramo Built o Cut (`EditRoadHandlers.cs:182-185`); el estado de A–B que lee el evaluador es el mismo. La diferencia (A–B' comparte A y tiene encargo) no cambia el rechazo, porque una T sobre A–B' ya se rechazaba. No es un hueco.
- **Prefijo `feat` en vez de `fix`** (57f28deb): `integrar.ps1` solo exige el `test(...)` previo; convención, sin consecuencia.

## Veredicto
Veredicto: CON DEFECTOS
Hallazgos abiertos: 2
