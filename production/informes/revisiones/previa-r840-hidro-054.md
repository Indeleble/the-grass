# Revisión previa: r840-hidro-054 (`main...sesion/r840-hidro-054`, `d6df6829`)

> **Fecha**: 2026-12-26 · **Sesión**: r841 (solo lectura, sin `dotnet`, arnés ni subagentes) · **Pasada**: 1.ª
> **Historia**: hidrología 054, el solver de GPU queda inválido si falla al empezar un paso (TD-488 y TD-489)

Veredicto: CON DEFECTOS
Hallazgos abiertos: 7
Deuda solucionable pendiente: 7

El arreglo es correcto: no he encontrado ningún error en lo que la rama cambia. Lo abierto es un hueco de prueba (H1), un fallo vecino del mismo tipo que ya existía (H2) y cinco menores. Todo se puede resolver en la rama. La deuda pendiente son los mismos siete puntos.

## Hallazgos
Rutas: `GpuWaterSolver.cs` está en `src/WaterGpu/`; `BeginFailureCases.cs`, en `tests/WaterGpu.Harness/`.

| Id | Gravedad | Hallazgo y escenario | Arreglo pedido |
|---|---|---|---|
| H1 | Medio | `GpuWaterSolver.cs:384`: la subida de cotas pendientes en `Load` no tiene test. Si alguien quita ese `UploadBed()`, pasan todos los casos, y vuelve TD-489 cuando falla la propia subida: `_bedUnits` tiene la cota nueva y la GPU la vieja, sin aviso | Un enganche `internal Action? BeforeBedUpload { get; init; }` al principio de `UploadBed` y un caso: falla al subir la cota, `Load(S)`, un paso, igual que un solver nuevo con el lecho editado. Fallo inicial: quitando la línea 384 |
| H2 | Menor (ya existía) | `GpuWaterSolver.cs:123`: si `_buffers.Upload` falla a medias en un solver válido, `_failure` sigue en null. Quedan, por ejemplo, el agua nueva con los flujos viejos, y `Advance`, `BeginStep` y `ExportState` los aceptan. Es el defecto de TD-488, en `Load` | Marcar `_failure` después de las validaciones y antes de `Upload`; `StartOver` ya lo borra al final. Un `Load` rechazado sigue sin cambiar nada (`bed-overflow`). Se prueba con el enganche de H1: falla dentro de `Load` y las llamadas siguientes lanzan |
| H3 | Menor | `GpuWaterSolver.cs:420-433`: `ThrowIfBeyondTheMap` repite `WaterSources.ThrowIfBeyondTheMap` (`src/Simulation/Water/WaterSources.cs:107`), con las mismas celdas y excepción. Un tipo de entrada nuevo habría que añadirlo en los dos. Además, su comentario dice que la GPU rechaza todo lo que rechaza la gemela, y no es así: el desborde de llegadas se marca después (`sources-overflow`) | Hacer pública la de `WaterSources`, que ya da a la GPU `RequestsByCell` y `ArrivalsByCell`, usarla y borrar la copia. Corregir el comentario |
| H4 | Menor | `GpuWaterSolver.cs` pasa de 439 a 483 líneas (orientativo: 300) y la 053 y la 011 le añadirán más | Ver «Decisiones», punto 2 |
| H5 | Menor | `BeginFailureCases.cs:83` y `:129` no miran si el paso falló. Si el enganche dejara de llamarse, `begin-failure-load` y `begin-failure-keeps-edits` pasarían sin probar nada | Exigir `InjectedFailure` en los dos, como en la línea 49 |
| H6 | Menor | `StepClockTests` `(2,5)` falló en esta sesión y solo consta en la ficha | Ver «Decisiones», punto 3 |
| H7 | Menor | Dos `.cs.uid` sueltos en el arnés | Ver «Decisiones», punto 4 |

## Decisiones pedidas
1. **Subida de cotas en `Load`: necesita test (H1).** La ficha la dejaba «sin test propio» porque pedía un segundo enganche. Son pocas líneas, protege justo lo que paga TD-489 y sirve también para H2. Leyendo el código, la subida es correcta: `_bedUnits` cambia entero antes de subir, la lista solo se vacía al acabar, repetir una celda no altera nada, y `_failure` se borra después.
2. **Tamaño: extraer el lecho, no más (H4).** Una clase `internal` `GpuWaterBed` con `_bedUnits`, `_bedToUpload`, aplicar, subir, `BedUnits` y la comprobación de desborde (unas 60 líneas). Con H3, el archivo queda más o menos como antes de la rama. Va en un commit `refactor(...)` aparte, con los casos en verde. El resto del exceso se justifica: es la fachada de `IWaterSolver`, y extraer los resúmenes es otra historia, si el usuario la quiere (`previa-r836-hidro-052.md`).
3. **`(2,5)` va a la suite (H6).** `tests.md` pide cuarentena y anotación para todo intermitente. Además, `tests/suite-de-regresion.md` encarga etiquetar los «Observados» a la próxima sesión que compile Presentation, y esta lo hizo. En la rama:
   - `[Trait("Category", "Slow")]` en el método, que cubre `5` y `2,5`;
   - pasar la fila a la tabla de intermitentes con los dos casos y, si se conserva la salida, los bytes reservados.

   No pido arreglar la causa: no está identificada ni se reproduce a voluntad.
4. **`.cs.uid`: no se añade ninguno y se borran los dos (H7).** `GpuHarness.cs.uid` y `HarnessCases.cs.uid` vienen de la 029. Nadie cita sus identificadores, la escena carga el script por ruta, y ni los otros scripts del arnés ni los de `src/Game` tienen uno versionado.
5. **`using` sin uso: ninguno** en los cuatro `.cs` de la rama (`GpuWaterSolver`, `BeginFailureCases`, `GpuHarness`, `SourceCases`), comprobados uno a uno leyendo.

Archivos de producción tras los arreglos: 3 (`GpuWaterSolver.cs`, `GpuWaterBed.cs`, `WaterSources.cs`); cabe en el límite de 5.

## Comprobado leyendo
| Punto | Resultado |
|---|---|
| CA-H054-1 | El `try` cubre cotas, fuentes, enganche, superficie y núcleo. El mensaje lleva el paso que falló; `_step` no cambia. Se relanza la excepción original |
| CA-H054-2 | `Load` olvida resúmenes, lámina y subpasos; las fuentes del paso fallido se liberan en el siguiente `Apply` |
| CA-H054-3 | Todos los rechazos van antes de tocar el lecho. El caso comprueba primero que la cota se nota en el estado |
| CA-H054-4 | Cotas antes que fuentes, como `CpuWaterSolver.Substep`. En un paso sin fallos el resultado no cambia: las fuentes solo tocan agua y las cotas solo lecho |
| `Load` rechazado tras un fallo | El solver sigue inválido y conserva las cotas pendientes |
| `WaterSimulation.BeginStep` | Si el solver lanza, no gasta el resumen ni avanza el paso |

## Filtro sin modelo
- `comprobar-historia.ps1 -Rama`: sin problemas. `validar-docs.ps1`: 0 errores, 0 avisos. `comprobar-premisas.ps1`: sin hallazgos (solo mira `Simulation` y `ModApi`, que la rama no toca).
- Los commits de test (`2e8086f1`, `2df0dcb5`) van antes que el de implementación (`0eb40d58`). El fallo inicial es de aserción.
- **No he ejecutado tests ni el arnés.** Según la ficha: 26 casos del arnés pasan; rápidas, Simulation 9884 y Presentation 2491 con 1 fallo (H6), que aislado pasa 13 de 13.

## Deuda
- TD-488 y TD-489: las paga la rama; cerrarlas al integrar.
- Apuntado porque no se puede resolver aquí: TD-485 y TD-490, que recoge la 046b (`Lista`); la segunda es una medida en reposo.

## Para la principal
- Para los arreglos, ampliar el reclamo de r840 a `src/WaterGpu/GpuWaterBed.cs`, `src/Simulation/Water/WaterSources.cs`, `tests/Presentation.Tests/Time/StepClockTests.cs`, `tests/suite-de-regresion.md` y los dos `.cs.uid`.
- TD-520: añadir el caso `(2,5)`. Sigue en «Espera» con su disparador («segunda vez que falla») cumplido.
