# Historia 047: Barro y desgaste guardan sus celdas igual

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-H6)
> **Estado**: Implementada
> **Capa**: Núcleo
> **Tipo**: Lógica (refactor)
> **Estimación**: S
> **Rama**: sesion/r1390-calidad-047
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-02

## Contexto
**Origen**: `MudState` y `WearLayer` llevan el mismo almacén (lista ordenada por celda más un índice) y el mismo `ImportState` (`:88` y `:123`).
**Qué hace**: `CellSites<TSite>` guarda la lista y el índice; cada clase conserva sus reglas, sus campos y su formato.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0002 y ADR-0012 (aprobados) · **Ensamblado**: Simulation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [x] CA-H047-1: tests propios, escritos antes: añadir, buscar, quitar en medio, recorrer en orden de celda y sustituirlo todo al cargar. — `CellSitesTests`
- [x] CA-H047-2: una carga que falla no cambia nada, como hoy, en las dos clases. — `CellStateSavingTests.Mud_ThatFailsToLoad_IsLeftAsItWas`, `Wear_ThatFailsToLoad_IsLeftAsItWas`
- [ ] CA-H047-3: los bytes guardados son iguales: se compara el hash de un guardado con barro y desgaste hecho con `main` y con la rama. — `CellStateSavingTests.TheMud_IsWrittenAsBefore`, `TheWear_IsWrittenAsBefore`: comparan byte a byte lo que escribe cada sección (no un hash del archivo entero), con valores que pasan contra el código de `main`.
- [x] CA-H047-4: sin cambio de comportamiento: batería rápida y lentas de `Roads` en verde antes y después, sin tocar aserciones; SimCli día 1 12:00 con el mismo hash que `main`. — ver Evidencias

## Archivos
Contados sobre el código (2027-01-01), 3 de producción (`src/Simulation/Roads/`):
- CellSites.cs (nuevo)
- MudState.cs
- WearLayer.cs

## Fuera de alcance
Unir los formatos o sus errores, que son distintos.

## Dependencias
Espera a `r1330-escalon` (reclama `Roads`).

## Evidencias
**Exigido**: test de `CellSites`, los existentes en verde y los hashes.
**Fallo inicial** (lo rellena /dev-story, con aserción):

`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~Simulation.Tests.Roads&Category!=Slow" -m:1`, con `CellSites` vacío: 5 fallan, 1987 pasan, 1 omitido. Las cuatro pruebas de `CellStateSavingTests` (bytes guardados y carga fallida) pasan contra `MudState` y `WearLayer` de `main`: fijan el formato antes del cambio.

```
CellSitesTests.Set_OnANewCell_AddsItsSite: Assert.Equal() Expected: 1  Actual: 0
CellSitesTests.Set_OnACellAlreadyHeld_ReplacesItsSite: Expected: 1  Actual: 0
CellSitesTests.Sweep_RemovingFromTheMiddle_KeepsTheOthersFindable: Expected: 3  Actual: 0
CellSitesTests.InCellOrder_DoesNotDependOnTheOrderOfArrival: Expected: [10, 20, 30]  Actual: []
CellSitesTests.ReplaceAll_LeavesOnlyTheGivenSites: Expected: [Site { Cell = 10, Value = 8 }, ...]  Actual: []
```

Lentas de `Roads` en Release antes del cambio: 270 pasan, 0 fallan.
**Verde final** (lo rellena /dev-story):

- `dotnet build TheGrass.sln`: 0 avisos. `dotnet format --verify-no-changes`: limpio.
- `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: `Presentation.Tests` 4292 pasan; `Simulation.Tests` 12881 pasan, 1 omitido, 0 fallan. Ningún test existente cambiado.
- `dotnet test tests/Simulation.Tests -c Release --filter "Category=Slow&FullyQualifiedName~Roads" -m:1`: 270 pasan (270 antes del cambio).
- SimCli `--seed 1 --days 1` en Release, 8 hilos: día 1 12:00 `535b9d6f9013378b`, el mismo que `main`.
- Deuda: 10 entradas de CARPETA en `Roads`, ninguna EXACTA; ningún disparador se cumple con este cambio.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Revisión de código
Autorrevisión de la sesión (2027-01-02) sobre `f67f775ee`. No sustituye a la revisión independiente previa a la integración.
- Arquitectura y determinismo: C# puro en `Simulation`; el diccionario solo se consulta, y lo escrito sale ordenado por celda.
- `CellSites` solo guarda y busca; reglas, campos, validación de carga y formato siguen en cada clase. La carga lee todo antes de sustituir.
- `CloseDay` sigue sin asignar memoria en el barrido: las lambdas son `static` y lo que necesitan entra por `state`.
- Veredicto: sin defectos.
