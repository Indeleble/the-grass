# Revisión previa de r786 (ficha terraformación 051) — 2026-12-25

Diff `main...sesion/r786-ficha-piedra` hasta `e0ff7f48`: ficha 051 nueva y «Seguimiento» en la 042. Solo lectura, sin `dotnet`; el filtro de premisas no aplica (no hay código).

Veredicto: CON DEFECTOS
Hallazgos abiertos: 1
Deuda solucionable pendiente: 0

## Pasadas anteriores
- Menor de `66826465` (origen lleno que no es el más cercano): **cerrado** con `c2b93486` (CA-H051-3, caso de tres acopios).
- H1, medio, de `a0304c63` (la madera quedaba fuera de los acopios): **cerrado** con `e0ff7f48`. Título, CA-H051-7 y 9 y «Fuera de alcance» llevan la madera como la piedra, conforme a terraformación, regla 9 (Material), y recursos, regla 4.

## H2 (menor): la retirada del acopio automático vacío no está en el recuento de archivos
`historia-051-…md`, CA-H051-6 y «Archivos».

- La regla «un automático vacío desaparece» es hoy `RetireIfSpent`/`Retire`, privados de `StockpileHandler` (`src/Simulation/World/Terraforming/StockpileCommands.cs:245-258`).
- La ficha cuenta 2 archivos (`ApplySegmentHandler.cs` y `StockpileSurplus.cs`, que no retira acopios) y dice que este «ya tiene el orden, el acopio automático y la ocupación».
- Escenario: se demuele y el origen automático queda a 0 m³. Para cumplir CA-H051-6 sin salir de la lista, `/dev-story` copia la regla (segunda copia de CA-29d, contra «sin duplicación»).
- Arreglo: añadir `StockpileCommands.cs` (o `Stockpiles.cs`) para compartir la retirada y poner «Producción: 3 (≤ 5)».

## Comprobado sin hallazgos
- El defecto existe: `ApplySegmentHandler.cs:216-235` libera la reserva y no mueve el material.
- `IStorageSites` ya tiene `Move` y `Retire`; la piedra comprometida puede quedar libre con `Unreserve` de grupo y `ReleaseCommitment`, sin tocar recursos.
- Los dos tests antiguos citados fijan el comportamiento viejo (`WallDemolitionTests.cs:290-304`, `405-417`); `SessionTerraformingTests` no comprueba adónde va lo demolido.
- CA-H051-1 a 9: comprobables y coherentes con las reglas 5 y 9, CA-94a, CA-94g y CA-05b. Los dos `[PREGUNTA]` con recomendada no cuentan.
- Para la principal (agregado, no hallazgo): falta la fila de la 051 en `production/epics/terraformacion.md`.
