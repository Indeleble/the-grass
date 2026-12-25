# Revisión previa: sesion/r776-fichas-construir (r779, 2026-12-25)

Alcance: `main...sesion/r776-fichas-construir` (771f6b64 y ca331ba4, solo fichas), contrastado con el código de `82291af3`. Sin `dotnet` (no hay código que compilar). Repaso: solo `771f6b64..ca331ba4`; `validar-docs.ps1` sobre la rama, 0 errores y 0 avisos.

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

## Recuentos de las repartibles: correctos
- **023c, 4**: `ValleyRoadField` (nuevo), `ValleyTerrainFeed`, `RoadFieldTile`, `ValleyView`. `roads.Field`, `view.RoadTilesPerFrameMax` y `_terrain` como `IRoadFieldTarget` ya existen.
- **007, 1**: `HerbaceousGrowth` (nuevo); `HerbParameters` ya tiene los parámetros.
- **034, 5**: los dos de datos, `HydrologyParameters`, `HydrologyBinding`, `SessionWater` (la fecha sale de `Calendar.DateAt`).
- **050, 3**: `Walls`, `ConfirmWorkOrderCodec`, `ConfirmWorkOrder` (`Version: 6` en la línea 29).
- **050b, 5**: `Walls`, `WorkOrders`, `WorkOrders.Saving`, `CommittedEarth`, `WallDemolition`.

## Partición de la presa
Cada trazo baja hasta el suelo (`WallPlan.Of` con `FlatCrown`) y solo se elige la altura.

## Hallazgos (cerrados en ca331ba4)
- **H1 (medio), corregido:** una sola coronación para todo el muro, la del primer punto del primer trazo (088d CA-1, 088d2 CA-2, 088d3 CA-1), con test de dos trazos.
- **H2 (menor), corregido:** `WallProfile` marca los paños que pasan del máximo (088d3 CA-1 y CA-3); la 088d remite al alzado.
- **H3 (menor), corregido:** la 050 dice «antes de cerrar la 088d3», como la 050b y la 088d3.
- **H4 (menor), corregido:** pie y cabecera de la 023c, con fecha 2026-12-25 y `82291af3`.

## Apuntado (no es deuda de la rama)
- 088d3 (Bloqueada, se recuenta al desbloquear, tras la 097): `new TerrainTool(...)` está hoy en `ValleyView.cs:181`; para montar `WallOptions`, con la altura máxima del material, pueden salir 6 archivos.
- Para la principal al integrar: añadir 088d2, 088d3 y 088d4 a la tabla de la épica.
