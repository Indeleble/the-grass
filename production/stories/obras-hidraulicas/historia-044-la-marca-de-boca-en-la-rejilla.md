# Historia 044: La rejilla sabe qué caras son boca, y ocupa la celda de tierra

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH1
> **Estado**: En curso
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r1166-marca-boca
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-29 (r1137: creada)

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
- [ ] La fila lleva la marca de boca, falsa por defecto: el código que hoy crea filas no cambia. Test antes (aserción que falla: en una cara marcada, con la primera celda a 9,50 y la segunda a 10,00, `TakesUp` da la de 9,50).
- [ ] En una boca queda ocupada la celda más alta de las dos, que es la de tierra; sin marca, la más baja, como hoy. Las dos siguen con la columna bloqueada en ambos casos.
- [ ] Una boca con las dos celdas a la misma cota se rechaza al editar: no hay hueco. El comando ya lo impide (040); aquí es la última red.
- [ ] La marca entra en el hash: dos rejillas que solo se diferencian en ella dan hash distinto. **Sin acequias, el hash no cambia** (punto del día 1 a las 12:00).
- [ ] El guardado de la rejilla sube a versión 3 y conserva la marca. Uno de versión 1 o 2 se lee con la marca en falso.
- [ ] Quitar la fila libera la celda que ocupaba, también en una boca.

## Archivos
Producción: 3 (≤ 5).
- src/Simulation/World/Terrain/FaceChannels.cs
- src/Simulation/World/Terrain/TerrainGridSnapshot.cs
- src/Simulation/World/Terrain/TerrainGridSaving.cs
Tests: `tests/Simulation.Tests/World/Terrain/FaceChannelTests.cs` y los de guardado de la rejilla.

## Fuera de alcance
- Poner la marca al construir ([040](historia-040-construir-acequia-con-tamano-y-toma.md)). Para el caudal, el agua no la usa: le basta la solera (037). La 046 la lee para no abrir la celda del hueco.

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los tres.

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
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
