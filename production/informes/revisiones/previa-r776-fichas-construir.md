# Revisión previa: sesion/r776-fichas-construir (r779, 2026-12-25)

Alcance: `main...sesion/r776-fichas-construir` (771f6b64, solo fichas), contrastado con el código de `82291af3`. Sin `dotnet` (no hay código que compilar).

Veredicto: CON DEFECTOS
Hallazgos abiertos: 4
Deuda solucionable pendiente: 4

## Recuentos de las repartibles: correctos
- **023c, 4**: `ValleyRoadField` (nuevo), `ValleyTerrainFeed`, `RoadFieldTile`, `ValleyView`. `roads.Field`, `view.RoadTilesPerFrameMax` y `_terrain` como `IRoadFieldTarget` ya existen.
- **007, 1**: `HerbaceousGrowth` (nuevo); `HerbParameters` ya tiene los parámetros.
- **034, 5**: los dos de datos, `HydrologyParameters`, `HydrologyBinding`, `SessionWater` (la fecha sale de `Calendar.DateAt`).
- **050, 3**: `Walls`, `ConfirmWorkOrderCodec`, `ConfirmWorkOrder` (`Version: 6` en la línea 29).
- **050b, 5**: `Walls`, `WorkOrders`, `WorkOrders.Saving`, `CommittedEarth`, `WallDemolition`.

## Partición de la presa
Cada trazo baja hasta el suelo (`WallPlan.Of` con `FlatCrown`) y solo se elige la altura. Quedan H1 y H2.

## Hallazgos
- **H1 (medio)** `historia-088d-muro-libre-para-embalsar.md`, CA-H088d-1 (y 088d3, CA-1): la coronación sale del primer punto de **cada trazo**, sin marcar como decisión. Si el jugador cierra un trazo y sigue la misma presa desde una vaguada 2 m más baja, el segundo tramo corona 2 m por debajo y el agua rebosa por el escalón. Choca con «mantenga la altura inicial»; la ficha anterior decía una sola C para todo. Arreglo: fijar una cota para todo el plano, o por trazo, marcado `[PREGUNTA: aplicada la recomendada]` con su alternativa y un test de dos trazos.
- **H2 (menor)** misma ficha, CA-H088d-1: pide `wall_too_high` «con la zona marcada (D100)», pero `PlanEvaluation` no lleva celdas (`TooHigh` se queda en `WorkOrderEvaluation`) y ni 088d2 ni 088d3 la dibujan (088d3, CA-3, pinta todo el alzado). El jugador no ve qué paño se pasa. Arreglo: que `WallProfile` marque los paños que pasan del máximo (criterio en 088d3) y quitar la marca del CA de la 088d.
- **H3 (menor)** `terraformacion/historia-050-cara-de-un-muro-oblicuo.md`, «Fuera de alcance»: dice «antes de cerrar la 088d»; la 050b y la 088d3 dicen la 088d3. Con la 088d a secas, la principal puede cerrar en mal orden.
- **H4 (menor)** `historia-023c-…md`, «## Archivos» y cabecera: el pie sigue diciendo «recontados el 2026-12-24 contra `9b27c417`» y «Última actualización: 2026-12-24», contra el recuento r776 en `82291af3`.

## Notas (no cuentan: fichas Bloqueadas, se recuentan al desbloquear)
- 088d3: la 097 solo mueve los métodos de montaje; `new TerrainTool(...)` (`ValleyView.cs:181`) se queda en `ValleyView`. Para montar `WallOptions` pueden salir 6 archivos, no «uno por otro».
- Para la principal: añadir 088d2, 088d3 y 088d4 a la tabla de la épica.
