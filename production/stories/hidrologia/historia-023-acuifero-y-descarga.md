# Historia 023: Acuífero por tramos y descarga

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Hecha (2026-12-17)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r249-hidrologia-023
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-17

## Contexto
**Condición previa: concedido** (`src/Simulation/Water/`; permiso del usuario, D128, 2026-12-17, «doy permisos»).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), regla 10 y F5
**Pruebas**: `pruebas.md` (en borrador), CA-14a, CA-14c, CA-15j, CA-44, CA-21e
**Requisitos**: TR-agua-017, TR-agua-018
**ADR**: ADR-0013 — Humedad y acuífero (aprobado), D6
**Resumen del ADR**: V por tramo en `long`, solución exacta con factores de `DetMath` aplicados en enteros; la descarga se vierte repartida por paso al día siguiente; factor por tramo sobre la percolación.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: balance exacto; resto por tramo.
- Prohibido: estado del acuífero en `double`.
- Límite: sin impacto esperado (pocos tramos).

## Criterios de aceptación
- [x] CA-14c: tramos de 500 m a lo largo del cauce; cada celda al del punto más cercano. — `TwoKilometresOfChannelMakeFourReaches`, `ACellBelongsToTheReachOfItsNearestPointOfTheChannel`, `TheDistanceIsMeasuredAlongTheChannelAcrossABend`
- [x] CA-14a: V = 100.000 m³ y k = 0,01 descargan 995 m³ en un día natural (solución exacta, 1 − e^−0,01), a partes iguales entre las celdas de cauce y charca del tramo. Decisión del usuario, 2026-12-12 (D4); ADR-0013 D6. — `AHundredThousandCubicMetresDischarge995InOneNaturalDay`, `EveryChannelAndPondCellOfTheReachGetsTheSameInEveryStep`, `TheDayPoursItsDischargeSpreadOverItsStepsWithoutLosingAny`, `ASmallDischargeIsSpreadAlongTheWholeDay`
- [x] CA-44 y CA-15j: V nunca pasa de V_max ni baja de 0; el exceso sale como descarga; los pozos se sirven en orden de identificador. — `TheVolumeStaysInRangeAndTheBalanceIsExact`, `WhatDoesNotFitLeavesAsDischargeTheSameDay`, `WellsGetNoMoreThanTheReachHolds`, `WellsAreServedInTheOrderOfTheirIdentifier`
- [x] CA-21e: durante el asentamiento V no cambia. — `DuringSettlementTheVolumeDoesNotChangeAndTheDischargeIsThatOfTheFixedVolume`, `TheFirstDayAfterSettlementChangesTheVolumeAgain`

## Notas de implementación
- La línea central del cauce y las celdas llegan como argumento. Los pozos son una lista de peticiones (obras hidráulicas sin implementar).
- Manifiesto 2026-12-12b (ADR-0007 D7, `x-clock`): `aquifer_discharge_per_day` es por **día natural** y no lleva `"x-clock": "game_day"`. El «día natural» de CA-14a es literal; un día de juego integra `factor_calendario` días naturales. No se lee k como tasa por día de juego.

## Fuera de alcance
- El comando de pozos.

## Archivos
- src/Simulation/Water/Aquifer.cs
- src/Simulation/Water/AquiferReaches.cs
- src/Simulation/Water/ReachDischarge.cs
- tests/Simulation.Tests/Water/AquiferTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~Water.AquiferTests"`, con firmas vacías. Los 32 casos fallan por su aserción:
```
TwoKilometresOfChannelMakeFourReaches: Assert.Equal() Failure: Values differ  Expected: 4  Actual: 0
AHundredThousandCubicMetresDischarge995InOneNaturalDay: Assert.Single() Failure: The collection was empty
PercolationEntersAsAConstantRateAlongTheDay: Assert.InRange() Failure  Range: (582,35456 - 582,35476)  Actual: 0
AReachStartsAtTheInitialFractionOfItsCapacity: Assert.Equal() Failure  Expected: 983040000  Actual: 0
DuringSettlementTheVolumeDoesNotChangeAndTheDischargeIsThatOfTheFixedVolume: Assert.Single() Failure: The collection was empty
EveryChannelAndPondCellOfTheReachGetsTheSameInEveryStep: Assert.Equal() Failure: Collections differ
AReachWithoutChannelCellsCannotBeGivenDischarge: Assert.Throws() Failure: No exception was thrown
Con error! - Con error: 32, Superado: 0, Omitido: 0, Total: 32
```
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "Category!=Slow"`: 9.841 pasan, 0 fallan (8.360 de Simulation, con los 34 de `AquiferTests`, y 1.481 de Presentation). `dotnet test tests/Simulation.Tests --filter "Category=Slow&FullyQualifiedName~Water"`: 28 pasan, una vez, antes del arreglo de la revisión (que solo toca `ReachDischarge`, sin usos fuera de sus tests). Build sin warnings y `dotnet format --verify-no-changes` limpio. SimCli semilla 1, día 1 12:00: `f0111ffd7b28c296`, sin cambio; parado ahí, sin soak (D18).

Fallo inicial del defecto de la revisión: `ASmallDischargeIsSpreadAlongTheWholeDay(tenths: 360)`, `Assert.Equal() Failure: Collections differ  Expected: [90, 90, 90, 90]  Actual: [0, 0, 0, 360]`.

**Decisiones propias**:
1. ΣP llega como total del día y entra a ritmo constante: factor (1 − e^−kt)/(kt). La fórmula de D6, `ΣP/k·(1 − e^−kt)`, es esa misma con ΣP como tasa por día natural (`Aquifer`).
2. Los dos factores se aplican en enteros con 48 bits de fracción; lo que redondean sale en la descarga (`Aquifer.CloseDay`).
3. La superficie del tramo es el número de celdas cuyo punto de cauce más cercano cae en él; un empate va aguas arriba (`AquiferReaches`).
4. Los pozos piden y reciben en 0,1 L enteros; el resto en f se queda en V. Ids repetidos se rechazan antes de servir ninguno (`Aquifer.ServeWells`).
5. Por celda y día se vierte un total entero de 0,1 L, repartido por total acumulado entre los pasos; lo que no da una parte entera por celda lo debe el tramo al día siguiente (`ReachDischarge`).

## Revisión de código
Fecha: 2026-12-17 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: Aquifer.cs, AquiferReaches.cs, ReachDischarge.cs, AquiferTests.cs
1. La descarga menor que 0,1 L por celda y paso se acumulaba al final del día, contra el aporte igual por paso de D6 — Consecuencia: un arroyo de estiaje seco medio día — Propuesta: arreglado (test `ASmallDischargeIsSpreadAlongTheWholeDay` y su `feat` posterior).
2. El factor Q16 por tramo sobre la percolación (D6, P-6) no está calculado: aquí solo se expone `Aquifer.RoomOf`, y ni D6 ni F3 dicen contra qué percolación esperada se divide el hueco — Consecuencia: sin él, el tope se cumple solo por exceso a descarga — Propuesta: deuda (disparador: historia 027, que une humedad y acuífero; [PREGUNTA] la fórmula del factor).
3. V y `ReachDischargeState` son estado y todavía no entran en el hash ni en el guardado — Consecuencia: al montarlos sin eso, una partida cargada divergiría — Propuesta: deuda (disparador: historia que los monte en el agua, 027).
4. `ReachDischarge.BeginDay` rechaza descarga en un tramo sin celdas de cauce ni charca; un último tramo de pocos metros podría quedarse sin ninguna — Consecuencia: excepción en el cierre del día en ese mapa — Propuesta: deuda (disparador: 027, al derivar los tramos de un mapa generado).
5. `AquiferReaches` recorre todos los segmentos del cauce por cada celda — Consecuencia: posible coste al cargar un mapa de 4 km — Propuesta: medir con SimCli cuando esté montado.

## Dependencias
- Depende de: production/stories/hidrologia/historia-011-datos-de-hidrologia.md
- Desbloquea: historia 027 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-17 (cierre en lote) · **Evidencias**: 2026-12-17-bateria-b.md (commit 847f69fc), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote 2026-12-17 (bateria-b PASS). Decision propia confirmada: en 024, si varios aportes de un sistema superan su saldo se conceden por orden de celda y peticionario sin reparto proporcional.
