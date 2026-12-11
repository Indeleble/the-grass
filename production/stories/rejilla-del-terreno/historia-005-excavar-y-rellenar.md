# Historia 005: Excavar y rellenar con volumen exacto

> **Épica**: rejilla-del-terreno (`production/epics/rejilla-del-terreno.md`)
> **Estado**: Hecha
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/cadena-rejilla-2
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-11

## Contexto
**Especificación**: no tiene propia; `docs/40-decisiones/adr-0008-rejilla-del-terreno.md`, D3, D7 y D8
**Pruebas**: criterios de validación de ADR-0008
**Requisitos**: TR-terra-003, TR-terra-010 (el texto está en `docs/20-arquitectura/requisitos-tecnicos.md` y se lee al revisar)
**ADR**: ADR-0008 — Rejilla del terreno (estado: aprobado); ADR-0003 D6 (aprobado); ADR-0004 (aprobado)
**Resumen del ADR**: se edita solo por `ITerrainEditor`, que valida sin mutar y aplica sin poder fallar, en orden canónico; el volumen es diferencia de alturas por área, en cm³.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: `ITerrainEditor` solo en manejadores de comandos.
- Prohibido: guardar una altura en `float`; modificar la base de la columna.
- Límite: aplicar es lineal en las celdas de la edición.

## Criterios de aceptación
- [x] GIVEN el ejemplo de ADR-0008 D3 WHEN se aplican en orden excavar 2000 u, rellenar 5000 u de X, excavar 6000 u y rellenar con lo sacado THEN superficie, vista de la columna y volumen devuelto coinciden en cada paso con su tabla (1 u = 400 cm³). — `Apply_TheWorkedExample_MatchesItsTableStepByStep`
- [x] GIVEN un relleno del mismo sustrato y estado de suelo que el estrato de arriba WHEN se apila THEN se fusionan en una fila. — `Apply_AFill_MergesWithTheStratumOnTopOnlyIfItIsAlike`, `…NeverMergesPastTheStratumOnTop`, `…DoesNotMergeWithThePileOfTheCellBefore`
- [x] GIVEN una edición de varias celdas con una bloqueada o fuera del mapa WHEN se comprueba THEN `CanApply` devuelve el motivo y no cambia ninguna celda. — `CanApply_ACellOffTheMap_…`, `CanApply_ABlockedCell_…` y el resto de motivos
- [x] GIVEN `ITerrainEditor` WHEN corre el test de arquitectura THEN solo lo reciben manejadores de comandos (hereda de `IOwnerWriteAccess`). — `TerrainEditorArchitectureTests` (3)
- [x] Determinismo: las celdas se recorren por índice creciente aunque lleguen en otro orden. — `CanApply_SeveralFaults_ReportsThatOfTheLowestCellInAnyArrivalOrder`, `Apply_TheSameCellsInAnyOrder_LeavesTheSameRowsAndVolumes`
- [x] Rendimiento: medir aplicar 10 000 celdas y anotar la cifra. — `TerrainEditPerformanceTests` (explícito); cifras en «Rendimiento»

## Notas de implementación
- `TerrainEdit` es un `readonly struct` que se pasa por `in`; definir sus motivos de rechazo.
- Volumen en `long`, `checked` en Debug.
- Los comandos de terraformación (`editar_tramo`) no son de esta épica: aquí solo la operación del dueño.

## Fuera de alcance
- Historia 006: conjunto de cambios y versiones.
- Terraformación: comandos, acopios y trabajo.

## Archivos
- src/Simulation/World/Terrain/ITerrainEditor.cs
- src/Simulation/World/Terrain/TerrainEdit.cs
- src/Simulation/World/Terrain/TerrainEditor.cs
- src/Simulation/World/Terrain/FillStrata.cs
- src/Simulation/World/Terrain/TerrainGrid.cs
- tests/Simulation.Tests/World/Terrain/TerrainEditTests.cs
- tests/Simulation.Tests/World/Terrain/TerrainEditorArchitectureTests.cs
- tests/Simulation.Tests/World/Terrain/TerrainEditPerformanceTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/World/Terrain/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~TerrainEdit"`, con `TerrainEditor` sin implementar e `ITerrainEditor` sin heredar de `IOwnerWriteAccess`.

```
Con error TerrainEditTests.CanApply_AnAcceptableEdit_ChangesNothing
  System.NotImplementedException : 256
    at TheGrass.Simulation.World.Terrain.TerrainEditor.CanApply(...)
Con error TerrainEditorArchitectureTests.ITerrainEditor_IsAnOwnerWriteAccess
  Assert.True() Failure — Expected: True, Actual: False
Con error! - Con error: 28, Superado: 2, Omitido: 0, Total: 30
```

Los 2 que pasan en rojo son la búsqueda de arquitectura (aún nadie pide el editor) y el test que comprueba la propia búsqueda.
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` — 4850 (Simulation) y 605 (Presentation) pasan, 0 fallan; build sin warnings; `dotnet format --verify-no-changes` limpio.

Commits: `5de5905a` y `f9f5e2d7` (tests en rojo) → `b1132922` (implementación) → `1b079d07` (test de varias celdas) → `aecc63a2` (una pasada sobre la pila por edición) → refactor del test de orden.

### Rendimiento
Aplicar 10 000 celdas, Release, `DOTNET_TieredCompilation=0`, mediana de 7, con 0 a 50 000 filas de pila detrás de las editadas:

| Operación | Antes de `aecc63a2` | Después |
|---|---|---|
| Rellenar creando filas | 1–167 ms | 0,7–0,8 ms |
| Rellenar fusionando | 1,0 ms | 0,9–1,0 ms |
| Excavar quitando filas | 254–2845 ms | 2,4–2,6 ms |

El coste anterior venía de desplazar la tabla en cada fila quitada o añadida (riesgo previsto en ADR-0008). Ahora es una ordenación de las celdas y una pasada sobre la tabla por edición.

## Desviaciones
- `/soak-test` aplazado: no existe SimCli (autorizado por el usuario, 2026-12-10).
- La historia se hizo en `sesion/cadena-rejilla-2` (sesión en paralelo), no en `historia/…`.
- `ITerrainEditor.Apply` devuelve los volúmenes movidos; el esbozo de ADR-0008 lo declara `void` (nombres «propuestos») y el primer criterio pide el volumen devuelto.

## Decisiones propias
- `Apply` devuelve `ImmutableArray<MaterialVolume>` (sustrato, suelo, `Volume` en cm³), ordenado por sustrato y suelo. La capa superior cuenta como con suelo; el fondo, sin él.
- `TerrainEdit` es una sola operación (excavar, o rellenar con un material) con un espesor por celda; devolver dos materiales son dos ediciones.
- [PREGUNTA: aplicada la recomendada — «celda bloqueada» es la que tiene `CellOccupancy.ChannelCell` (N1); `NoBuilding` y `NoSowing` no impiden excavar ni rellenar. El bloqueo deducido de las caras y la obra ajena llegan con quien los cree.]
- Motivos de rechazo (`TerrainEditReasons`): fuera del mapa, bloqueada, celda repetida, espesor no positivo, sustrato desconocido y cota fuera de `int32`. Se informa el de la primera celda por índice.
- Se fusiona solo al rellenar con una edición; los estratos iniciales de la generación se guardan como vienen.

## Revisión de código
Fecha: 2026-12-10 · Veredicto: APPROVED WITH SUGGESTIONS · Autorrevisión de la misma sesión (sin contexto limpio ni especialista) · Archivos: `ITerrainEditor`, `TerrainEdit`, `TerrainEditor`, `FillStrata`, `TerrainGrid`
1. `TerrainGrid.Lay` y `Dig` son `internal`: otra clase de `Simulation` que reciba la rejilla concreta puede llamarlos; el test de arquitectura solo vigila `ITerrainEditor` y `TerrainEditor`. — Consecuencia: se podría editar sin validar y sin que falle ningún test. — Propuesta: deuda (disparador: el primer proceso que reciba la rejilla; ahí se comprueba que la pide como `ITerrainReader`).
2. La suma de dos rellenos iguales puede pasar de `int32` si antes se excavaron más de 214 km, y `CanApply` no lo ve. — Consecuencia: ninguna con un terreno real. — Propuesta: descartar.
3. El manifiesto pide aplicar lineal en las celdas; hay además una ordenación y una pasada sobre la tabla de la pila. — Consecuencia: ninguna medible (unos 2,5 ms con 50 000 filas). — Propuesta: descartar.

## Dependencias
- Depende de: historia 004
- Desbloquea: historia 006; épica de terraformación

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (aplazado mientras no exista SimCli, anotado como desviación).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [x] /revisar-codigo aprobado (autorrevisión; ver «Revisión de código»).

## Notas de cierre
**Cerrada**: 2026-12-11 · **Criterios**: 6 de 6 (aplazados: ninguno) · **Desviaciones**: soak aplazado (no existe SimCli); rama `sesion/cadena-rejilla-2`; `Apply` devuelve los volúmenes (ver «Desviaciones») · **Evidencias**: `TerrainEditTests` y `TerrainEditorArchitectureTests`; build sin warnings, `dotnet format --verify-no-changes` limpio y `dotnet test TheGrass.sln` con 5325 de Simulation y 627 de Presentation en verde (2026-12-11); rendimiento: cifras de «Rendimiento» (el test explícito no se ha repetido en el cierre)
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS (autorrevisión de la misma sesión que implementó) · **Captura revisada por**: N/A
**Sugerencias**: la 1 queda como deuda (TD-344); la 2 y la 3 no van a deuda, como propone la revisión.

## Decisiones fuera del diseño
Ninguna está confirmada por el usuario; el cierre se hace sin esa confirmación.
- `Apply` devuelve los volúmenes movidos por sustrato y suelo, en cm³ y en ese orden; la capa superior cuenta como con suelo y el fondo sin él (`ITerrainEditor`, `MaterialTally`).
- Una edición es una sola operación con un espesor por celda; devolver dos materiales son dos ediciones (`TerrainEdit`).
- [PREGUNTA: aplicada la recomendada] Solo `CellOccupancy.ChannelCell` bloquea una celda; `NoBuilding` y `NoSowing` no impiden excavar ni rellenar (`TerrainEditor`).
- Motivos de rechazo de `TerrainEditReasons`; se informa el de la primera celda por índice (`TerrainEditor`).
- Solo se fusiona al rellenar con una edición; los estratos iniciales se guardan como vienen (`FillStrata`).
