# Revisión previa: r852-hidro-053 (`main...sesion/r852-hidro-053`, `23c849ff`)

> **Fecha**: 2026-12-26 · **Sesión**: r853 (solo lectura, sin `dotnet`, arnés ni subagentes) · **Pasada**: 3.ª, completa sobre toda la rama
> **Historia**: hidrología 053, contratos de `RequestSheet` y `Load` del solver (TD-426)

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

H1 a H5 (1.ª pasada) y H6 (2.ª pasada, `using` sin uso en `SolverFailureTests.cs`, quitado en `23c849ff`) están arreglados. No hay hallazgos nuevos.

## Comprobado
- **Contrato gemela/GPU:** rechazan lo mismo: lámina de un paso pasado desde la última carga, `Load` a medias con el solver sano y, con el solver inválido, avanzar, comenzar, exportar y pedir o tomar resumen y lámina. Las dos copian en el acto solo un paso comenzado desde la carga y terminado. `Load` lanza antes de tocar nada.
- **Llamadores de lámina:** al solver solo pide `WaterPublication.Publish`, después de `water.step` y por el paso recién comenzado. `water.publish` y `terraforming.sheet_requests` llaman a `WaterPublication.RequestSheet`, que solo marca una bandera. Ninguno puede pedir un paso pasado.
- **Llamadores de `Load`:** el constructor de `WaterSimulation`, el guardado y el asentamiento, en frontera de paso. `water.step` avanza el paso entero en la misma llamada.
- **Lanzamientos nuevos por solver inválido:** quien toma resúmenes o lámina solo llega con un solver sano o con uno en el que la partida ya había lanzado.
- **Carga tras fallo:** la gemela limpia `_failed` y los subpasos pendientes; la GPU admite `Load` con `_failure` puesto y olvida el último paso en `Clear`. Cubierto por `LoadAfterAFailure_...` y `load-after-failure-mid-step`.
- **Envoltorios:** `RiverlessWaterSolver` y `RenderThreadWaterSolver` delegan sin más.
- **`using`:** revisados por lectura en los `.cs` de la rama, `tests/` incluido; ninguno sin uso. El `Geometry` de `CpuWaterSolverDeterminismTests.cs` se usa (`GridCell`).
- **Comentarios:** `IWaterSolver`, las dos implementaciones, los tests y el arnés describen lo que hace el código.
- **TDD:** `test(...)` antes que `feat(...)` y que `fix(...)`, con fallo inicial de aserción. 4 archivos de producción.

## Filtro sin modelo y estado
- `comprobar-premisas.ps1` (worktree de r852) y `comprobar-historia.ps1` (ficha 053): sin problemas.
- `git merge-tree` con `main`: sin conflictos. Worktree de r852 limpio.
- **No he ejecutado tests, build ni arnés.** Las cifras en verde son las de la ficha, anteriores a `23c849ff`, que solo quita esa línea.

## Deuda (`comprobar-deuda.ps1 -Rama`, 5 entradas)
- **TD-426 (EXACTA):** pagada; se cierra al integrar.
- **TD-434 (EXACTA):** no se puede ahora (no hay molino ni lectura de caudal). Disparador: la historia o épica que traiga el molino.
- **TD-452 (CARPETA):** disparador no cumplido (la rama no toca el resumen ni el saldo de agua). Destino en el registro: historia 036.
- **TD-485 y TD-490 (CARPETA):** con destino en la historia 046b.

## Para la principal
- Al integrar: cerrar TD-426 y pasar la fila 053 de la épica a `Implementada`.
- Sin comprobar desde la 1.ª pasada: si la historia 036 cita TD-452 y si `obras-hidraulicas` tiene la fila del molino (TD-434).
