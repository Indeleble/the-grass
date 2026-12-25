# Revisión previa: sesion/r795-repaso-construccion-a (r800, 2026-12-25)

Diff `main...sesion/r795-repaso-construccion-a` (`8f5cbd61`, 5 fichas). Solo lectura, sin `dotnet`.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 1
Deuda solucionable pendiente: 0

## Hallazgos
1. **Menor** · `production/stories/vegetacion/historia-034-evaporacion-por-estacion.md:4` y `:60`. La rama pone en la render 042 «en serie con vegetación 034» (`SessionWater.cs`), pero la 034, que la rama también edita, no nombra la 042 ni en el estado ni en «Conflictos».
   - Escenario: `/repartir` lee solo la 034, la lanza a la vez que la 042 y las dos chocan en `SessionWater.cs`.
   - Arreglo: añadir «render 042» a las dos líneas.

## Comprobado contra el código, sin hallazgo
- 034: 1 mm en 4 m² = 4 L = 2.621.440 f (f = 0,1 L / 65.536) y 7 mm = 18.350.080 f; `SoilSubstepInput.Et0PerDay` existe (`WaterStepInput.cs:41`).
- 042: `ValleyTerrainFeed.cs:94-95` ya pasa la publicación entera a `_water.Apply`; `WholeLayers` existe; el hash `85950f9b58720786` es el de `sesiones.md`.
- 033e: `ClosedFaces.Derive(terrain, walls, verticalStepMinUnits)` existe.
- 033e, 037 y 039d: sin contradicción con documentos aprobados.
- No se ha pasado `validar-docs.ps1`.
