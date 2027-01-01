# Historia 054: El solver de GPU queda inválido si falla al empezar un paso

> **Épica**: hidrología · **Estado**: Hecha (2026-12-26) · **Rama**: sesion/r840-hidro-054 · **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: S
> **Origen**: tanda A21 de `triaje-deuda-y-errores-2026-12-24.md`. **Paga**: TD-488 y TD-489
> **Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobada) · **ADR**: ADR-0001, ADR-0002 (aprobados)
> **Cambia la simulación**: no (solo tras un fallo del dispositivo). Criterios revisados por `qa-tester` (r769, 2026-12-25).

## Defecto comprobado en el código
`WaterGpu/GpuWaterSolver.cs:133-166` (vigente en `af97825f`, r789): `BeginStep` despacha las fuentes (`_sources.Apply`) y después aplica las cotas y empieza el núcleo sin capturar errores. Si algo falla ahí, el solver no queda inválido (`Advance` sí lo hace) y el agua ya se ha tomado sin paso.

## Criterios de aceptación
El fallo se fuerza con un enganche `internal Action? AfterSources { get; init; }` en `GpuWaterSolver` (como `ComputeEveryChunk`), que se llama justo después de `_sources.Apply`. El arnés `tests/WaterGpu.Harness` ya ve los `internal`.

- [x] CA-H054-1: con `AfterSources` lanzando en el paso N, `BeginStep` lanza la excepción original; después, `BeginStep`, `Advance`, `WaitSummary` y `ExportState` lanzan `InvalidOperationException` cuyo mensaje contiene «Step N» (el que falló, no el anterior) y «Load a state». Hoy falla: el `BeginStep` siguiente se acepta.
- [x] CA-H054-2: tras ese fallo (paso sin cotas) y `Load(S)`, un paso da el mismo `ExportState`, bit a bit, que un solver nuevo con `Load(S)` y la misma entrada.
- [x] CA-H054-3: lluvia de otra región, zanjas, trabajo del suelo, cota fuera de los 32 bits y celda fuera del mapa en cotas, desagües, extracciones, depósitos, trasvases y entradas de río: cada uno lanza su excepción de hoy. Cada entrada lleva además una cota válida en otra celda. Después, sin `Load`, un paso normal da el mismo estado, bit a bit, que un solver que no recibió el rechazo. En los trasvases se prueban origen y destino. Es una guarda: nace en verde y vigila que adelantar las cotas no cambie el lecho con una entrada rechazada. Amplía `sources-beyond-the-map`, `channels-rejected` y `soil-rejected`.
- [x] CA-H054-4 (TD-489): con el fallo de CA-H054-1 en un paso que sube una celda junto al agua, tras `Load(S)` un paso sin cotas da el mismo `ExportState`, bit a bit, que un solver nuevo construido con el lecho ya editado, y distinto del de uno con el lecho original. Hoy falla: las cotas se aplican después de las fuentes y se pierden.

## Notas de implementación
- Las cotas se aplican **antes** de despachar las fuentes, como en la gemela. Envolverlo todo en un `try` no basta: las cotas se seguirían perdiendo.
- Las celdas de las fuentes se validan hoy dentro de `_sources.Apply`: con las cotas ya aplicadas, una entrada rechazada cambiaría el lecho. Se validan antes, en `ThrowIfBeyondTheMap`; la protección que invalida empieza después.
- Si falla la subida de las cotas a medias: `GpuWaterBed` actualiza su copia entera antes de subir y `Load` vuelve a subir lo pendiente. Lo prueba `bed-upload-failure-keeps-edits`, con el enganche `BeforeBedUpload` y la lectura `ReadBed` (previa r841, H1).

## TD-489: qué no se hace
El lecho sigue al terreno (`CpuWaterSolver.ApplyEdits`), que conserva el cambio aunque el paso falle: `Load` **no** deshace las cotas. La gemela no cambia: las aplica al correr el primer subpaso, sin nada que pueda fallar antes.

## Archivos (5)
`src/WaterGpu/GpuWaterSolver.cs`, `src/WaterGpu/GpuWaterBed.cs` (nuevo), `src/WaterGpu/GpuWaterBuffers.cs` (`DownloadBed`), `src/Simulation/Water/WaterSources.cs` (la comprobación de celdas y `Cells` pasan a públicas) y `src/WaterGpu/GpuWaterCore.cs` (usa `Cells`; previa r841, H8). Del arnés: `BeginFailureCases.cs` (nuevo), `GpuHarness.cs`, `SourceCases.cs`. Además, `StepClockTests.cs` en cuarentena y dos `.cs.uid` borrados.

## Evidencias
**Tipo**: Lógica. El arnés no es xUnit y necesita GPU: `dotnet test` no lo cubre. Se anotan los nombres de los casos y la orden `--case <name>` con que se pasan; el **Fallo inicial** es el mensaje del caso, con el enganche ya puesto para que compile. Casos: `begin-failure-invalid` (CA-1), `begin-failure-load` (CA-2), `rejected-keeps-the-bed` (CA-3) y `begin-failure-keeps-edits` (CA-4).
**Fallo inicial** (lo rellena /dev-story): `Godot_v4.7.2-stable_mono_win64_console.exe --path tests/WaterGpu.Harness -- --case begin-failure-invalid,begin-failure-load,rejected-keeps-the-bed,begin-failure-keeps-edits` (con ventana), `GpuWaterSolver` solo con el enganche:
```
case begin-failure-invalid: FAIL - BeginStep after the failure: accepted
case begin-failure-load: PASS
case rejected-keeps-the-bed: PASS
case begin-failure-keeps-edits: FAIL - edited bed: water 137 is 37, expected 114 (first 3 expected: 0, 0, 0)
```
CA-H054-2 y 3 nacen en verde (son guardas).
Arreglos de la previa r841, mismos pasos:
- `load-failure-invalid` (H2), con los enganches ya puestos: `FAIL - BeginStep after the failure: accepted`.
- `bed-upload-failure-keeps-edits` (H1), guarda: quitando la subida de `StartOver`, `FAIL - the load left the bed of the GPU without the edit`. Mirando solo el estado tras un paso pasaba igual (el `BeginStep` siguiente sube lo pendiente), por eso lee el lecho de la GPU tras `Load`, que es lo que ve el dibujo.
**Verde final** (tras los arreglos de la previa):
- `--case` con los 6 casos de `BeginFailureCases`, `sources-beyond-the-map`, `channels-rejected`, `soil-rejected`, `sources-other-region`, `sources-006`, `sources-p2`, `sources-p9`, `sources-order`, `sources-many-arrivals`, `sources-overflow`, `int64-emulation`, `load-export`, `bed-overflow`, `sheet-reads`, `sheet`, `late-readback`, `owed-on-exit`, `save-gpu-load-cpu`, `summary-equals-twin`, `render-thread`, `invalid-in-game`, `surface-released`: 28 `PASS`.
- `dotnet build TheGrass.sln` sin warnings; `dotnet format --verify-no-changes` (solución y arnés) limpio.
- Rápidas (`Category!=Slow`): Simulation 9884 pasan y 1 omitido; Presentation 2490 pasan. Lentas de `Water`: 40 pasan y 2 omitidas. `StepClockTests`: 13 de 13.
- Sin soak ni punto del día 1: en `Simulation` solo cambia la visibilidad de una comprobación y de `Cells`, y sus guardas de null.
- Tras H8 (refactor): los 63 casos del arnés sin contar los `measure-*` pasan (los tres sin cómputo, con `gl_compatibility`); `dotnet build TheGrass.sln` y arnés sin warnings; formato limpio en los dos archivos; rápidas: Simulation 9884 pasan y 1 omitido, Presentation 2490; lentas de `Water`: 40 pasan y 2 omitidas.

## Revisión de código
Autorrevisión tras `comprobar-premisas.ps1` (sin hallazgos). La revisión independiente previa a integrar queda pendiente.
- Las validaciones van antes de tocar nada; el `try` de `BeginStep` cubre cotas, fuentes, enganche y núcleo. `Load` marca el fallo antes de subir y lo borra al acabar.
- Previa r841 (H1 a H8): cerrados en la rama; queda el repaso del revisor sobre H8.
- La comprobación de celda de `GpuWaterSources.AddGroup` queda como segunda guarda del búfer; desde el solver ya no se llega a ella.
- `GpuWaterSolver.cs` sigue por encima de las 300 líneas orientativas (es la fachada de `IWaterSolver`); el lecho sale a `GpuWaterBed`.
- Sin `using` sin uso en los `.cs` cambiados (comprobado leyendo).

Deuda: paga TD-488 y TD-489. TD-485 y TD-490 (misma carpeta, historia 046b): su disparador no lo cambia esta historia.

## Dependencias
052 integrada. La 046b y la 053 también son de hidrología: comprobar solapes al repartir.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit bc7a4362), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: sí del usuario 2026-12-26; precierre limpio
