# Previa: `sesion/r795-repaso-construccion-a` (fichas, 2026-12-25, sesión r800)

Revisión de `main...sesion/r795-repaso-construccion-a` (5 fichas), solo lectura, sin `dotnet`.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 1
Deuda solucionable pendiente: 0

## Hallazgos

1. **Menor.** `production/stories/vegetacion/historia-034-evaporacion-por-estacion.md` (cabecera y «Dependencias / Conflictos»): la rama reescribe la lista de series y omite la **hidrología 033e**, que dice ir «en serie con vegetación 034 (mismos cuatro archivos)»: `hydrology.jsonc`, su esquema, `HydrologyParameters.cs`, `HydrologyBinding.cs`, y además `HydrologyParametersTests.cs`. Escenario: leyendo la 034 («No espera a nada») se lanzan las dos a la vez y chocan los reclamos o la fusión. Arreglo: añadir la 033e en las dos líneas de la 034.

De la primera pasada (`41b4604d`): 1 menor (la 034 no nombraba la render 042), **cerrado** en `b4957831`. El de arriba es nuevo: se escapó entonces.

## Comprobado contra el código, sin reparos
- 034: 1 mm sobre 2 × 2 m = 4 L = 40 × 65.536 = 2.621.440 f (`SoilLayers.cs:29`); 7 mm = 18.350.080 f; `SoilSubstepInput.Et0PerDay` usa esas unidades (`WaterStepInput.cs:40-41`).
- 033e: `ClosedFaces.Derive` recibe `verticalStepMinUnits` (`ClosedFaces.cs:28`).
- 037: `WaterSettlingRun.cs` y `WaterProcesses.cs` existen; bloqueada tras la 033a.
- 039d: las sumas por trozo son `WaterState.PercolationByChunk`, hoy `internal` (`WaterState.cs:76`), dentro de sus 3 archivos.
- 042: `WholeLayers` existe (`PublisherRegistry.cs:134`); `ValleyTerrainFeed.cs:95` ya entrega la publicación entera al espejo del agua; el hash citado es el vigente.
