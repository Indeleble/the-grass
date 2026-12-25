# Historia 043: El cierre al cancelar solo cuenta la tierra que puede reservar

> **Épica**: terraformación (congelada: solo defectos con test) · **Estado**: Hecha (2026-12-25) · **Capa**: Funcionalidad · **Tipo**: Lógica · **Estimación**: S
> **Origen**: hallazgo H2 (medio) de `2026-12-19-terraformacion-revision-independiente.md` (r353): `EarthReservations.cs:82-91` (`AvailableEarthCm3` suma la tierra libre de todos los acopios y lo comprometido) frente a `Reserve` (`:152-160`), que solo mira `SourcesNear` y salta los mojados (`StockpilePlacement.cs:59-60`); lo usa `CancelWorkOrderHandler.cs:110` y `ClosingBatters.cs:194`.
> **Especificación**: `mundo/terraformacion` (aprobada), regla 14 (acopios con agua) y cierre al cancelar · **ADR**: ADR-0001 (aprobado) · Práctica 5 de épica (tests de cruce: cancelar con agua)

## Criterios de aceptación
- [x] CA-H043-1 (`AvailableEarth_CountsWholeUnitsOfEachLot`): `AvailableEarthCm3` usa los mismos candidatos y el mismo filtro de sitio que `Reserve` (acopios mojados fuera, comprometido de un sitio mojado fuera) y redondea a unidades como `Reserve`.
- [x] CA-H043-2 (`Cancel_WhenTheOnlyEarthIsInAWetStockpile_…`; cruce cancelar con agua): un encargo empezado cuya única tierra está en un acopio mojado, al cancelarse, cierra con un escalón abierto por falta de tierra (`NoEarth`) en vez de planear un talud que no puede reservar; el encargo no se queda `Closing` hasta que el acopio se seque.
- [x] CA-H043-3 (`AvailableEarth_WithAWetAndADryStockpile_CountsOnlyTheDryOne`): con tierra en un acopio seco y otro mojado, se cuenta solo la del seco; test con acopio mojado de `AvailableEarthCm3` (no existía).

## Archivos
Producción: 1 (`src/Simulation/World/Terraforming/EarthReservations.cs`; recontado con `git diff main --stat -- src`: 1 archivo, +6/-8); tests (no cuentan): `EarthReservationTests.cs`, `CancelClosingTests.cs`. (El redondeo por lote de H4 va en la limpieza 045, no aquí.)

## Evidencias
- **Fallo inicial** (`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~AvailableEarth|FullyQualifiedName~WhenTheOnlyEarthIsInAWetStockpile"`, 3 fallan por aserción):
  - `AvailableEarth_WithAWetAndADryStockpile_CountsOnlyTheDryOne`: `Expected: 20000000 / Actual: 70000000`.
  - `AvailableEarth_CountsWholeUnitsOfEachLot`: `Expected: 20000000 / Actual: 20000399`.
  - `Cancel_WhenTheOnlyEarthIsInAWetStockpile_LeavesAStepForWantOfEarthAndNothingWaits`: `Assert.Contains() Failure: Filter not matched in collection` (ningún escalón `NoEarth`).
- **Verde final**: `dotnet test TheGrass.sln --filter "Category!=Slow"`: 8678 pasan, 0 fallan; lenta `Category=Slow&FullyQualifiedName~World`: 1/1; `dotnet format --verify-no-changes` OK; build sin warnings; `comprobar-premisas.ps1` sin hallazgos.
- **Cierre de M1 (revisión previa)**: el cruce con agua afirmaba poco (1aceeefd cambió «Cancelled + sin Fill» por «escalón NoEarth + nada en `WaitingForEarth`» porque, con el cierre ya contado solo con tierra reservable, el cierre sí crea rellenos y el orden no termina hasta aplicarlos; las aserciones antiguas describían el comportamiento previo). El test `Cancel_WhenTheOnlyEarthIsInAWetStockpile_LeavesAStepForWantOfEarthAndNothingWaits` (256c39ba) ahora aplica los cortes del cierre, comprueba `Reserve(fill) == 1` con reserva presente, aplica los rellenos y espera `WorkOrderState.Cancelled`.
  - **Fallo inicial de M1** (mutación: `AvailableEarthCm3` restaurada a la suma antigua, sin revertir el test): `CancelClosingTests` 1 falla de 21, `Assert.Contains() Failure: Filter not matched in collection` (con la suma antigua cuenta tierra mojada y no deja escalón `NoEarth`, así que no se llega a `Reserve`/`Cancelled`). Mutación revertida con `git checkout`.
  - **Verde final de M1**: `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~CancelClosingTests" -m:1`: 21/21 (el test llega a `Cancelled`).
- **Hash**: no medido con SimCli (lo hace la principal). `AvailableEarthCm3` solo lo llama `CancelWorkOrderHandler.Close`, así que una partida sin cancelaciones no cambia.

## Revisión de código
Una pasada (sesión que implementó, tras el filtro sin modelo: premisas sin hallazgos, rápidas y lenta en verde). Veredicto: sin defectos.
- Arquitectura y determinismo: sin Godot; el orden lo da `SourcesNear` (distancia, luego id) y las listas; ningún `Dictionary`/`HashSet` iterado nuevo.
- Datos: ningún valor nuevo; la unidad (400 cm³) ya era la constante de `Reserve`.
- Duplicación: `AvailableEarthCm3` y `Reserve` comparten ahora `CandidatesFor`, así que no pueden volver a divergir.
- Riesgo residual: lo comprometido solo cuenta si su acopio es fuente y el lote existe, igual que en `Reserve` (intencionado). El redondeo por lote de H4 sigue en la 045.
- Revisión independiente (`previa-r362-terraformacion-043.md`): **M1 cerrado** (test de cruce con agua con aplicación del cierre, reserva de rellenos y `Cancelled`, comprobado por mutación) y **m1 cerrado** (comentario de `AvailableEarthCm3` al día, f4018992).
- Pendiente para el revisor independiente: medir el hash con SimCli (solo cambia al cancelar).

## Decisiones propias
- `AvailableEarthCm3` reutiliza `CandidatesFor` (ahora recibe el centro en vez del relleno) con origen `(0, 0)`: el origen solo ordena y no cambia la suma.

## Dependencias
Depende de: 016a, 016b-1, 016c-2 (hechas). Registro: `hallazgos-abiertos.md` (r353).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-25 (cierre en lote) · **Evidencias**: 2026-12-25-bateria.md (commit f39cc591), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Lista A del plan de cierre (2026-12-25)
