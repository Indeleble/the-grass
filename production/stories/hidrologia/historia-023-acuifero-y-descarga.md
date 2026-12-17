# Historia 023: Acuífero por tramos y descarga

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: En curso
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
- [ ] CA-14c: tramos de 500 m a lo largo del cauce; cada celda al del punto más cercano.
- [ ] CA-14a: V = 100.000 m³ y k = 0,01 descargan 995 m³ en un día natural (solución exacta, 1 − e^−0,01), a partes iguales entre las celdas de cauce y charca del tramo. Decisión del usuario, 2026-12-12 (D4); ADR-0013 D6.
- [ ] CA-44 y CA-15j: V nunca pasa de V_max ni baja de 0; el exceso sale como descarga; los pozos se sirven en orden de identificador.
- [ ] CA-21e: durante el asentamiento V no cambia.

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
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/hidrologia/historia-011-datos-de-hidrologia.md
- Desbloquea: historia 027 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
