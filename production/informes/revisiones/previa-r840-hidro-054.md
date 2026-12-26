# Revisión previa: r840-hidro-054 (`main...sesion/r840-hidro-054`, `2d3530c3`)

> **Fecha**: 2026-12-26 · **Sesión**: r841 (solo lectura, sin `dotnet`, arnés ni subagentes) · **Pasada**: 3.ª (repaso de `e693ab4c..2d3530c3`)
> **Historia**: hidrología 054, el solver de GPU queda inválido si falla al empezar un paso (TD-488 y TD-489)

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

H1 a H8 cerrados. No he visto errores en el arreglo de H8.

## Repaso de H8
`ad6f4e7c`: `WaterSources.Cells` es pública, `GpuWaterCore.ChunkInputs` la usa y la copia `InputCells` está borrada.
- Las dos listas tenían las mismas celdas (cotas, extracciones, origen y destino de trasvases, depósitos y río). El orden cambia, pero solo se marca un bit por trozo: el resultado es el mismo.
- La guarda de `null` va en un envoltorio y el iterador queda aparte, así que lanza al llamar y no al recorrer.
- Sin copias restantes de la lista en `src/` (Grep).
- Es un commit `refactor(...)` aparte; las evidencias van en `2d3530c3`.

## Decisiones pedidas (se mantienen)
1. **Subida de cotas en `Load`:** necesitaba test propio y lo tiene (`bed-upload-failure-keeps-edits`, que lee el lecho de la GPU tras `Load`).
2. **Tamaño de `GpuWaterSolver.cs`:** se acepta. Tiene 442 líneas (439 en `main`); las 300 son orientativas, el lecho ya salió a `GpuWaterBed` y lo que queda es la fachada de `IWaterSolver`. La rama no añade deuda.
3. **`StepClockTests` `(2,5)`:** va a la suite de regresión, y ya está en la fila de intermitentes junto a `5`.
4. **`.cs.uid` del arnés:** borrados los dos y sin añadir ninguno nuevo.
5. **`using` sin uso:** ninguno en los `.cs` de la rama. En esta pasada he releído `GpuWaterCore.cs` (bien quitado `System.Collections.Generic`), `GpuWaterSolver.cs`, `GpuWaterBed.cs` y `BeginFailureCases.cs`; el resto no ha cambiado desde la 2.ª pasada, que los dio por buenos.

## Filtro sin modelo y estado
- `comprobar-premisas.ps1`: sin hallazgos. `comprobar-historia.ps1 -Rama`: sin problemas.
- Mezcla con `main` (`faac7991`): sin conflictos (`git merge-tree`), y `main` no ha tocado el agua, el arnés, los tests de `Time` ni la suite de regresión.
- El worktree de r840 está limpio.
- **No he ejecutado tests ni el arnés.** Según la ficha, tras H8: 63 casos del arnés pasan; rápidas, Simulation 9884 (1 omitido) y Presentation 2490; lentas `Water` 40 (2 omitidas); build y formato limpios.

## Deuda
`comprobar-deuda.ps1 -Rama`, EXACTAS:
- TD-488 y TD-489: las paga la rama; cerrarlas al integrar.
- TD-490 (`GpuWaterCore.cs`): medida de rendimiento en reposo; la recoge la 046b (`Lista`). La rama no cambia el coste del paso.
- TD-520 (`StepClockTests.cs`): su disparador ya se cumplió. **Apuntada, no se puede resolver en la rama:** la causa sigue sin identificar y no se reproduce a voluntad, así que un arreglo no se podría comprobar. Destino: la tanda C2 del triaje del 2026-12-24; la principal la pasa a historia al integrar.

Las CARPETA (TD-148, 426, 434, 452, 470 y 485) no cambian de estado: en `Simulation` la rama solo abre la visibilidad de dos métodos y añade guardas de `null`.

## Para la principal
- Integrar primero este informe y después `sesion/r840-hidro-054`.
- Cerrar TD-488 y TD-489.
- TD-520: pasarla de «Espera» a historia en el mismo turno, incluyendo el caso `(2,5)`.
