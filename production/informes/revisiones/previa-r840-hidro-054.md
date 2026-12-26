# Revisión previa: r840-hidro-054 (`main...sesion/r840-hidro-054`, `e693ab4c`)

> **Fecha**: 2026-12-26 · **Sesión**: r841 (solo lectura, sin `dotnet`, arnés ni subagentes) · **Pasada**: 2.ª (repaso de `d6df6829..e693ab4c`)
> **Historia**: hidrología 054, el solver de GPU queda inválido si falla al empezar un paso (TD-488 y TD-489)

Veredicto: CON DEFECTOS
Hallazgos abiertos: 1
Deuda solucionable pendiente: 1

H1 a H7 de la 1.ª pasada están cerrados y no he visto errores en los arreglos. Queda H8, menor: una tercera copia de la lista de celdas de una entrada, que se me pasó en la 1.ª pasada.

## Hallazgo abierto
| Id | Gravedad | Hallazgo y escenario | Arreglo pedido |
|---|---|---|---|
| H8 | Menor (ya existía) | `src/WaterGpu/GpuWaterCore.cs:241-246`: `InputCells` copia `WaterSources.Cells` (`src/Simulation/Water/WaterSources.cs:237`), y su comentario lo dice. Si un tipo de entrada nuevo con celda se añade a `Cells` y no aquí, la validación lo acepta, pero la GPU no activa su trozo: el agua puesta allí no se mueve y difiere de la gemela | Hacer pública `Cells`, usarla en `GpuWaterCore` y borrar la copia. Commit `refactor(...)` aparte, con los casos de activación y fuentes del arnés en verde; repasar después los `using` de `GpuWaterCore.cs`. Con él son 5 archivos de producción: cabe |

## Repaso de H1 a H7
| Id | Resultado |
|---|---|
| H1 | Cerrado. Enganche `BeforeBedUpload` y caso `bed-upload-failure-keeps-edits`, que lee el lecho de la GPU tras `Load` (mirando solo el estado, el paso siguiente lo tapaba) |
| H2 | Cerrado. `Load` marca el fallo después de validar y antes de `Upload`; `StartOver` lo borra. Caso `load-failure-invalid` |
| H3 | Cerrado. Se usa `WaterSources.ThrowIfBeyondTheMap`, ahora pública; `Cells` cubre todas las listas. Mismas excepciones, y el comentario ya no promete de más |
| H4 | Cerrado. El lecho está en `GpuWaterBed`; `GpuWaterSolver.cs` queda en 442 líneas (439 en `main`) |
| H5 | Cerrado. `begin-failure-load` y `LoadKeepsTheEdit` exigen `InjectedFailure` |
| H6 | Cerrado. Cuarentena en el método y fila `5` y `2,5` en la tabla de intermitentes |
| H7 | Cerrado. Borrados los dos `.cs.uid`; nadie cita sus identificadores y el worktree de r840 está limpio |

## Decisiones pedidas
1. **Subida de cotas en `Load`:** necesitaba test propio y ya lo tiene (H1).
2. **Tamaño de `GpuWaterSolver.cs`:** se acepta; no es deuda de esta rama. 300 líneas es orientativo, la rama sale casi como entró y lo que queda es la fachada de `IWaterSolver`.
3. **`StepClockTests` `(2,5)`:** sí va a la suite de regresión, y está hecho.
4. **`.cs.uid`:** se borran y no se añade ninguno; hecho.
5. **`using` sin uso:** ninguno en los `.cs` de la rama (`GpuWaterSolver`, `GpuWaterBed`, `GpuWaterBuffers`, `WaterSources`, `BeginFailureCases`, `GpuHarness`, `SourceCases`, `StepClockTests`), comprobado leyendo.

## Filtro sin modelo
- `comprobar-historia.ps1 -Rama`: sin problemas. `validar-docs.ps1`: 0 errores, 0 avisos. `comprobar-premisas.ps1`: sin hallazgos.
- TDD en los arreglos: `621a254a` (test y enganches) va antes que `8beb7aa8`; los refactors van aparte.
- **No he ejecutado tests ni el arnés.** Según la ficha: 28 casos del arnés pasan; rápidas, Simulation 9884 y Presentation 2490; lentas `Water` 40; `StepClockTests` 13/13.

## Deuda
`comprobar-deuda.ps1 -Rama` avisa de estas EXACTAS:
- TD-488 y TD-489: las paga la rama; cerrarlas al integrar.
- **TD-520** (`StepClockTests.cs`, ahora tocado): su disparador ya se cumplió. La cuarentena la mitiga, pero la causa sigue sin identificar ni se reproduce a voluntad, así que un arreglo («calentar más») no se podría comprobar. **Apuntada, no se puede resolver en la rama.** Destino: la principal la pasa a historia al integrar (tanda C2 del triaje del 2026-12-24) y le añade el caso `(2,5)`.

Del resto (CARPETA), TD-485 y TD-490 las recoge la 046b (`Lista`). Con H8 la rama tocará `GpuWaterCore.cs`; TD-490 es una medida en reposo y sigue en la 046b.

## Para la principal
- Ampliar el reclamo de r840 a `src/WaterGpu/GpuWaterCore.cs`.
- TD-520: historia y caso `(2,5)`, como arriba.
