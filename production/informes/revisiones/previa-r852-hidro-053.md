# Revisión previa: r852-hidro-053 (`main...sesion/r852-hidro-053`, `5ccd4e50`)

> **Fecha**: 2026-12-26 · **Sesión**: r853 (solo lectura, sin `dotnet`, arnés ni subagentes) · **Pasada**: 2.ª, completa sobre toda la rama
> **Historia**: hidrología 053, contratos de `RequestSheet` y `Load` del solver (TD-426)

Veredicto: CON DEFECTOS
Hallazgos abiertos: 1
Deuda solucionable pendiente: 1

H1 a H5 de la 1.ª pasada (`8eb4dbe8`) están arreglados. Queda un menor, anterior a la rama, que la 1.ª pasada no vio. La deuda pendiente es ese mismo H6.

## Hallazgos
**H6 (menor, anterior a la rama). `using` sin uso.** `tests/Simulation.Tests/Water/SolverFailureTests.cs:2`, `using TheGrass.Simulation.Geometry;`.
- El archivo no usa ningún tipo de ese espacio de nombres, que además no tiene métodos de extensión ni hay `global using`. Viene de `3e6ae2ab` (hidrología 041) y la rama toca el archivo.
- La 1.ª pasada dijo «ninguno» y era un error. La ficha dice «IDE0005 sin avisos»: conviene comprobar que esa pasada incluye `tests/`.
- Arreglo: quitar la línea, en un commit `refactor(...)`.

## H1 a H5
- **H1:** gemela y GPU solo copian en el acto si el paso ha empezado desde la carga (`_begunSinceLoad`, `_begunStep`). Con test en la gemela y en `sheet-of-a-past-step`, que comparan el agua.
- **H2:** los cinco métodos de la gemela lanzan tras un fallo, como la GPU; `FailedAdvance_RefusesSheetsAndSummaries` cubre los cinco.
- **H3:** `load-after-failure-mid-step` carga con el solver inválido y subpasos pendientes, y comprueba antes que lo está.
- **H4:** `IWaterSolver` y la ficha, al día. No veo otros comentarios desfasados.
- **H5:** `AssertSameState` y `Throws<T>` en un solo sitio, en un commit `refactor(...)`.

## Comprobado, sin hallazgos
- **Contrato:** gemela y GPU rechazan lo mismo (lámina de un paso pasado, `Load` a medias con el solver sano, todo con el solver inválido). `Load` lanza antes de tocar nada.
- **Llamadores de lámina:** `water.publish` va después de `water.step` y es el único que pide, siempre el paso recién empezado. No puede lanzar.
- **Lanzamientos nuevos de la gemela:** quien toma resúmenes o lámina (`WaterSimulation`, `WaterPublication`, el guardado) solo llega con un solver sano o con uno en el que la partida ya había lanzado.
- **Llamadores de `Load`:** el constructor de `WaterSimulation`, el guardado y el asentamiento, en frontera de paso.
- **Carga tras fallo:** la gemela limpia `_failed`; la GPU admite `Load` con `_failure` puesto y olvida el último paso en `Clear`.
- **Envoltorios:** `RiverlessWaterSolver` y `RenderThreadWaterSolver` delegan sin más.
- **`using`:** en los otros 11 `.cs` de la rama no veo ninguno sin uso (por lectura).
- **TDD:** `test(...)` antes que `feat(...)` y que `fix(...)`, con fallo inicial de aserción. 4 archivos de producción.

## Filtro sin modelo y estado
- `comprobar-premisas.ps1` (`src/Simulation/Water`): sin hallazgos. `comprobar-historia.ps1 -Rama`: sin problemas.
- `git merge-tree` con `main`: sin conflictos. Worktree de r852 limpio.
- **No he ejecutado tests ni el arnés.** Las cifras en verde son las de la ficha.

## Deuda
- **TD-426 (EXACTA):** sus tres partes están atendidas. Se cierra al integrar.
- **TD-434 (EXACTA) y TD-452 (CARPETA):** la rama no cumple sus disparadores (falta el molino y el saldo de agua).

## Para la principal
- Tras quitar el `using`, repaso solo de eso.
- Al integrar: cerrar TD-426 y pasar la fila 053 de la épica (dice `Lista`) a `Implementada`.
- Destinos del triaje del 2026-12-24: en la 1.ª pasada, la historia 036 no citaba TD-452 y `obras-hidraulicas` no tenía la fila del molino (TD-434). No lo he vuelto a mirar.
