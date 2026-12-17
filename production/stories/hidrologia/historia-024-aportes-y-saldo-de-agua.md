# Historia 024: Aportes contra el saldo de agua retirada

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: En curso
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r251-hidrologia-024
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-17

## Contexto
Parte 2 de 2: el saldo, las peticiones en vuelo y su estado son de la [024a](historia-024a-saldo-de-agua-retirada.md) (partición del 2026-12-17: la ficha entera tocaba 6 archivos de producción contra el código de `main`). Conserva el número 024 porque es la que cierra el conjunto del que dependen 032a, 034b, 036 y 039c.

**Condición previa: concedido** (`src/Simulation/Water/`; permiso del usuario, D128, 2026-12-17, «doy permisos»).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), regla 12 y casos límite
**Pruebas**: `pruebas.md` (en borrador), CA-15d, CA-15f, CA-15h (parte del saldo), CA-15i
**Requisitos**: TR-agua-020
**ADR**: ADR-0020 — Canales y obras hidráulicas (aprobado), D7; ADR-0012 — Guardado y carga (aprobado), D1
**Resumen del ADR**: el saldo por sistema sube con lo servido cuando vuelve el resumen; un traslado cierra el suyo en el acto; las peticiones sin respuesta son estado.
**Versión del ADR**: ADR-0020 2026-12-03
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: saldo por sistema, sin traspaso.
- Prohibido: crear agua.
- Límite: sin impacto esperado.

## Criterios de aceptación
- [ ] CA-15d, CA-15f y CA-15i, por el camino real: un aporte pedido por un sistema se recorta al cerrar la entrada del paso contra el saldo de ese sistema, lo concedido baja el saldo y llega a la celda como depósito.
- [ ] CA-15h (parte del saldo): en el mismo paso, un aporte no puede usar el saldo de una extracción aún sin respuesta (salvo el traslado, que cierra en el acto), y el resultado es igual con cualquier orden de llegada, también con varios aportes del mismo sistema que juntos pasan del saldo.
- [ ] Las peticiones aún sin cerrar, aportes incluidos, entran en el hash y en el guardado con el sistema como ID de texto, igual que las peticiones en vuelo de la 024a (`StateVersion` 3 → 4); guardar y cargar con aportes sin cerrar da el mismo hash y el mismo saldo.

## Notas de implementación
- `WaterRequests.WriteState` y `ReadState` escriben hoy `System` como `int` (`WaterProcesses.cs:73` y `:84`): pasan a usar la tabla de IDs de texto de `WaterLedger`. El motivo y el coste están en la 024a.
- `WaterDeposit` va sumado por celda y no lleva sistema: el aporte con sistema es una petición aparte que, ya recortada, se suma a los depósitos. El solver y su contrato no cambian.

## Hash montado
El agua está montada en `GameSession`: esta historia **cambia otra vez el hash del sistema `water`** (la lista de aportes sin cerrar entra en la sección, aunque esté vacía).
- Se comprueba que dos ejecuciones con la misma semilla dan el mismo hash nuevo, y que los demás sistemas no cambian de hash.
- La línea base del soak se renueva **solo con el OK del usuario** (D18). Si va en la misma tanda que la 024a, un soak y una sola renovación para las dos.

## Fuera de alcance
- Los comandos de riego y de los colonos. La entrada de agua al suelo dentro de un paso (032a).

## Archivos
- src/Simulation/Water/WaterLedger.cs (de 024a)
- src/Simulation/Water/WaterProcesses.cs
- src/Simulation/Water/WaterStateHashing.cs
- src/Simulation/Water/WaterSaving.cs

4 archivos de producción. Tests, que no cuentan: `tests/Simulation.Tests/Water/WaterLedgerTests.cs`, `WaterProcessesTests.cs` y `WaterSavingTests.cs`.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): con firmas que compilan (`Return` solo apunta la petición), `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~WaterLedgerTests|FullyQualifiedName~WaterSavingTests"` → 14 en rojo, 35 en verde. Aserciones que fallan, entre ellas:
- `WaterLedgerTests.AskedReturn_BeyondTheBalance_IsCutToIt` — `Assert.Equal() Failure: Collections differ · Expected: [WaterDeposit { Cell = 27, Units = 75000 }] · Actual: []`
- `WaterLedgerTests.AskedReturn_CannotUseAWithdrawalNotYetAnswered` — `Expected: [WaterDeposit { Cell = 27, Units = 1 }] · Actual: []`
- `WaterLedgerTests.SavedWithReturnsNotYetClosed_HashesTheSameAndReachesTheSameBalance` — `Expected: 74900 · Actual: 75000`
- `WaterLedgerTests.Hash_IncludesTheReturnsNotYetClosed` — `Assert.NotEqual() Failure: Values are equal`
- `WaterLedgerTests.Hash_DoesNotDependOnTheOrderTheSystemsAreRegisteredIn_WithdrawingFromOneCell(steps: 3)` — `Expected: 11244729703081542081 · Actual: 17845149493952641020` (el punto 1 de la revisión de la 024a)
- `WaterSavingTests.SectionOfAnotherVersion_FailsNamingTheWater(savedStateVersion: 3)` — `Assert.Throws() Failure: No exception was thrown`
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: [024a](historia-024a-saldo-de-agua-retirada.md)
- Desbloquea: 032a, 034b, 036, 039c

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
