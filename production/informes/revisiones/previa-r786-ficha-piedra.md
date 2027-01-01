# Revisión previa de r786 (ficha terraformación 051) — 2026-12-25

Diff `main...sesion/r786-ficha-piedra` hasta `5b1f466d`: ficha 051 nueva y «Seguimiento» en la 042. Solo lectura, sin `dotnet`; el filtro de premisas no aplica (no hay código).

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

## Pasadas anteriores
- Menor de `66826465` (origen lleno que no es el más cercano): **cerrado** con `c2b93486` (CA-H051-3, caso de tres acopios).
- H1, medio, de `a0304c63` (la madera quedaba fuera de los acopios): **cerrado** con `e0ff7f48` (conforme a terraformación, regla 9, y recursos, regla 4).
- H2, menor, de `871d3b25` (la retirada del acopio automático vacío no estaba en el recuento): **cerrado** con `5b1f466d`. La ficha suma `StockpileCommands.cs`, comparte `RetireIfSpent` en commit `refactor` aparte y dice «Producción: 3 (≤ 5)»; el orden ocupación → retirada que fija es el de `StockpileHandler.Apply` (`StockpileCommands.cs:183-184`).

## Comprobado sin hallazgos
- El defecto existe: `ApplySegmentHandler.cs:216-235` libera la reserva y no mueve el material.
- `IStorageSites` ya tiene `Move` y `Retire`; la piedra comprometida puede quedar libre sin tocar recursos.
- Los dos tests antiguos citados fijan el comportamiento viejo (`WallDemolitionTests.cs:290-304`, `405-417`); `SessionTerraformingTests` no comprueba adónde va lo demolido.
- CA-H051-1 a 9: comprobables y coherentes con las reglas 5 y 9, CA-94a, CA-94g y CA-05b. Los dos `[PREGUNTA]` con recomendada no cuentan.
- Para la principal (agregado, no hallazgo): falta la fila de la 051 en `production/epics/terraformacion.md`.
