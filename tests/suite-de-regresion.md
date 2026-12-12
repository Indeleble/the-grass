# Suite de regresión

> Actualizada: 2026-12-12. Recoge de momento solo los tests apartados; la lista de tests registrados está por hacer (`/regression-suite`).

## Cómo ejecutarla
`dotnet test TheGrass.sln`

## Tests apartados de la batería normal

Miden tiempo de la máquina, así que van marcados `Explicit` y se ejecutan solos, sin otra batería a la vez.

| Archivo | Método | Motivo | Desde |
|---|---|---|---|
| `tests/Simulation.Tests/Randomness/KeyedRandomStatisticsTests.cs` | `Run_WholeBattery_FitsTheTimeBudget` | Presupuesto de 30 s; falla con la máquina cargada por la batería completa (decisión D28 del usuario) | 2026-12-12 |

Cómo ejecutarlo:

```
dotnet test tests/Simulation.Tests/Simulation.Tests.csproj -c Release --filter FullyQualifiedName~Run_WholeBattery_FitsTheTimeBudget -- xUnit.Explicit=only
```
