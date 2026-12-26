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

## Tests intermitentes fuera de las pasadas rápidas

Llevan `[Trait("Category", "Slow")]` por fallar con la máquina cargada, no por tardar. Siguen en la batería completa.

| Archivo | Método | Motivo | Desde |
|---|---|---|---|
| `tests/Presentation.Tests/Text/PatternValidatorTests.cs` | `ExamplePattern_ValidatesInUnder50MicrosecondsOnAverage` | Cota de tiempo medio (50 µs) que se supera con carga | 2026-12-13 |
| `tests/Presentation.Tests/Time/StepClockTests.cs` | `Frame_RunningClock_AllocatesNothingOverSixHundredFrames` (`5` y `2,5`) | Asignaciones con la solución entera: `5` reservó 8024 bytes una vez (2026-12-22); `2,5` falló una vez (2026-12-26, bytes no conservados). Solos pasan; causa sin identificar | 2026-12-26 |

### Observados, pendientes de etiquetar
Fallaron una vez con la solución entera y pasan solos. La próxima sesión que compile Presentation o Simulation les pone la etiqueta (o arregla la causa) y los pasa a la tabla.

| Método | Motivo observado | Visto |
|---|---|---|
| `SourceSelectionTests.Claim_FiveHundredSettlers_AsksCostsOnlyWhileChoosingAndThenDoesNotAllocate` | Falló con la solución entera | 2026-12-22 |
| `TerrainUploadPumpColourTests.UploadFrame_WithMipmapFrames…` | Falló una vez con la solución entera | 2026-12-24 |
