# Historia 044: La rejilla sabe qué caras son boca, y ocupa la celda de tierra

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH1
> **Estado**: Implementada
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r1166-marca-boca
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-30 (r1166: implementada)

## Contexto
**Origen**: detectada al contar los archivos de la 037 (r1137). Una cara de acequia ocupa la más baja de sus dos celdas; en una boca sería la del río y debe ser la de tierra. La [propuesta](../../../docs/30-investigacion/toma-y-tamano-de-acequias-2026-12-29.md) (§6) decía que las filas de cara no cambian de forma, pero el signo de la solera no basta para saber si es boca: con un cauce de 0,5 m y una acequia de 0,6, la solera sale positiva como en cualquier otra cara.
**Especificación**: `agua/obras-hidraulicas` (aprobada), regla 3, Ocupación.
**Pruebas**: CA-33 (ocupación). `[PREGUNTA: aplicada la recomendada: criterios sacados de la regla 3, Ocupación; falta el sí del usuario para un CA nuevo: en una boca se rechaza sembrar o edificar en la celda de tierra y se acepta en la del hueco; la terraformación se rechaza en las dos]`
**Requisitos**: TR-ohid-001.
**ADR**: ADR-0008 (aprobado), D4, D9 y nota del 2026-12-29; ADR-0012 (aprobado), guardado; ADR-0020 (aprobado), nota del 2026-12-29.
**Ensamblados**: Simulation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código)
- `FaceChannelRow` (`FaceChannels.cs`): cara, ancho, solera, largo, apertura y marca de conducto. `TakesUp` elige la celda más baja y, en empate, la de menor índice.
- `TerrainGridSnapshot.cs` escribe las filas en el hash y el guardado; `TerrainGridSaving.cs` las lee (versión actual 2, lee desde la 1).

## Criterios de aceptación
- [x] La fila lleva la marca de boca, falsa por defecto: el código que hoy crea filas no cambia. Test antes (aserción que falla: en una cara marcada, con la primera celda a 9,50 y la segunda a 10,00, `TakesUp` da la de 9,50). — `FaceChannelTests.Apply_AnIntake_TakesUpTheHigherCellAndLocksBoth`
- [x] En una boca queda ocupada la celda más alta de las dos, que es la de tierra; sin marca, la más baja, como hoy. Las dos siguen con la columna bloqueada en ambos casos. — el mismo test (dos sentidos, cara este y sur, sin marca)
- [x] Una boca con las dos celdas a la misma cota se rechaza al editar: no hay hueco. El comando ya lo impide (040); aquí es la última red. — `CanApply_AnIntakeBetweenCellsAtTheSameElevation_IsRefused`, `Import_AnIntakeBetweenCellsAtTheSameElevation_IsRejected`
- [x] La marca entra en el hash: dos rejillas que solo se diferencian en ella dan hash distinto. **Sin acequias, el hash no cambia** (punto del día 1 a las 12:00). — `Hash_TwoGridsThatOnlyDifferInTheIntakeMark_Differs`; sin acequias, SimCli (abajo)
- [x] El guardado de la rejilla sube a versión 3 y conserva la marca. Uno de versión 1 o 2 se lee con la marca en falso. — `ExportThenImport_KeepsTheIntakeMark`, `Import_ASaveFromBeforeTheIntakeMark_ReadsItAsUnset`
- [x] Quitar la fila libera la celda que ocupaba, también en una boca. — `Apply_RemovingAnIntake_FreesTheCellItTookUp`

## Archivos
Producción: 5 (≤ 5).
- src/Simulation/World/Terrain/FaceChannels.cs
- src/Simulation/World/Terrain/TerrainGridSnapshot.cs
- src/Simulation/World/Terrain/TerrainGridSaving.cs
- src/Simulation/World/Terrain/TerrainEditor.cs (el rechazo de la boca sin desnivel)
- src/Simulation/World/Terrain/TerrainGridEditing.cs (`CellsOf` para el editor)
Tests: `tests/Simulation.Tests/World/Terrain/FaceChannelTests.cs` y los de guardado de la rejilla.

## Fuera de alcance
- Poner la marca al construir ([040](historia-040-construir-acequia-con-tamano-y-toma.md)). Para el caudal, el agua no la usa: le basta la solera (037). La 046 la lee para no abrir la celda del hueco.

## Deuda
- `comprobar-deuda.ps1`: TD-389 y TD-517 solo por carpeta; disparadores sin cumplir (sin dueños de huella nuevos ni cambios en `InitialTerrain`).

## Qué cambia en el hash, la huella y el soak
El hash con acequias. Sin ellas, nada.

## Dependencias
- Depende de: nada.
- Desbloquea: 040 y 046.
- En serie con: cualquier historia que suba la versión de guardado de la rejilla.

## Evidencias
**Tipo**: Lógica · **Exigido**: tests en verde; el test antes que la implementación.
**Fallo inicial** (2026-12-30; `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~FaceChannelTests|FullyQualifiedName~TerrainSavingTests|FullyQualifiedName~TerrainHashTests"`, solo con la firma `IsIntake`):
- `Apply_AnIntake_TakesUpTheHigherCellAndLocksBoth` (9,50 / 10,00): `Expected: [166] Actual: [165]` (ocupa la baja).
- `CanApply_AnIntakeBetweenCellsAtTheSameElevation_IsRefused`: `Assert.False() Failure, Expected: False`.
- `Hash_TwoGridsThatOnlyDifferInTheIntakeMark_Differs`: `Expected: Not 8230212740299361095, Actual: 8230212740299361095`.
- Guardado: `System 'world.terrain' cannot read state version 3 (it reads 1 to 2)`.
**Verde final** (2026-12-30, código en `e255f807d`): `dotnet build` sin avisos; `dotnet format --verify-no-changes` limpio; rápidas de `TheGrass.sln`: Presentation 3.801, Simulation 11.814 y 1 omitido, 0 fallos. Lentas en Release de `World`: 9, 0 fallos. SimCli con río, semilla 1, día 1: `53c88b320adbd892` (12:00) y `0c6d60f624eafa2c` (24:00), sin cambios.

**Decisiones propias** (`[PREGUNTA: aplicadas las recomendadas]`): la boca sin desnivel se rechaza con `TerrainEditReasons.InvalidChannel`, sin código de motivo nuevo; también al cargar una partida.

## Revisión de código
Pendiente de la revisión independiente (simulación): la reparte la principal.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
