# Previa: `sesion/r795-repaso-construccion-a` (fichas, 2026-12-25, sesión r800)

Revisión de `main...sesion/r795-repaso-construccion-a` (5 fichas), solo lectura, sin `dotnet`. Repaso hasta `20818aa2`.

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

## Hallazgos cerrados
- Menor (la 034 no nombraba la render 042): cerrado en `b4957831`.
- Menor (la 034 omitía la serie con hidrología 033e): cerrado en `20818aa2`, en la cabecera y en «Conflictos».

## Descartado, con motivo
- La 034 pone en serie la hidrología 046b por `SessionWater.cs`, y los 3 archivos de la 046b no lo incluyen. Ya estaba así en `main` y solo serializa de más: no puede provocar un choque.

## Comprobado contra el código, sin reparos
- 034: 1 mm sobre 2 × 2 m = 4 L = 2.621.440 f; 7 mm = 18.350.080 f; son las unidades de `SoilSubstepInput.Et0PerDay`.
- 033e: `ClosedFaces.Derive` recibe `verticalStepMinUnits`.
- 037: `WaterSettlingRun.cs` y `WaterProcesses.cs` existen; bloqueada tras la 033a.
- 039d: las sumas por trozo son `WaterState.PercolationByChunk`, hoy `internal`, dentro de sus 3 archivos.
- 042: `WholeLayers` existe; `ValleyTerrainFeed` ya entrega la publicación entera al espejo del agua; el hash citado es el vigente.
