# Historia 024: Aportes contra el saldo de agua retirada

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Hecha (2026-12-17)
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
- [x] CA-15d, CA-15f y CA-15i, por el camino real: un aporte pedido por un sistema se recorta al cerrar la entrada del paso contra el saldo de ese sistema, lo concedido baja el saldo y llega a la celda como depósito.
- [x] CA-15h (parte del saldo): en el mismo paso, un aporte no puede usar el saldo de una extracción aún sin respuesta (salvo el traslado, que cierra en el acto), y el resultado es igual con cualquier orden de llegada, también con varios aportes del mismo sistema que juntos pasan del saldo.
- [x] Las peticiones aún sin cerrar, aportes incluidos, entran en el hash y en el guardado con el sistema como ID de texto, igual que las peticiones en vuelo de la 024a (`StateVersion` 3 → 4); guardar y cargar con aportes sin cerrar da el mismo hash y el mismo saldo.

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
**Verde final** (lo rellena /dev-story), sobre `b04dee44`:
- `dotnet test TheGrass.sln --filter "Category!=Slow"`: 8404 en `Simulation.Tests` y 1481 en `Presentation.Tests`, 0 fallan. Build sin warnings; `dotnet format --verify-no-changes` limpio.
- `dotnet test tests/Simulation.Tests --filter "Category=Slow&FullyQualifiedName~Water"`: 28 pasan, 0 fallan.
- `dotnet test tests/Simulation.Tests --filter "Category=Slow&FullyQualifiedName~Session"`: 14 pasan, 0 fallan.

**Hash montado** (`dotnet run --project tools/SimCli -c Release -- --seed 1 --days 1 --per-system`, dos ejecuciones seguidas sobre `b04dee44`, idénticas en total y en los nueve sistemas; `conservation_violation: none`):

| Punto | total (tras 024a → nuevo) | `water` (tras 024a → nuevo) |
|---|---|---|
| día 1 12:00, paso 360 | `8bb943b6427d9e34` → `75f436f35ca71a5f` | `ec6a476f3f37c8ee` → `0c3448640ea334df` |
| día 1 24:00, paso 1080 | `37ec49c5baaf8b36` → `92f32ce7f666a758` | `ffb66cdd2a029c3f` → `56f4410dbbee2438` |

Los otros ocho sistemas dan en ambos puntos el hash de `tests/Simulation.Tests/soak/baseline-s1-d30.json`. Divergencia esperada: **sin soak y sin renovar la línea base** en esta sesión; lo hace la principal al final de la cadena 024a → 024.

**Tests por criterio** (`WaterLedgerTests` salvo que se diga otro):
- CA-15d: `AskedReturn_WithinTheBalance_LeavesItAndReachesTheCellAsADeposit`; CA-15f: `AskedReturn_BeyondTheBalance_IsCutToIt`; CA-15i: `AskedReturn_ByAnotherSystem_GetsNothingAndLeavesTheOwnersBalance`.
- CA-15h: `AskedReturn_CannotUseAWithdrawalNotYetAnswered`, `AskedReturns_TogetherBeyondTheBalance_AreTheSameInAnyOrderOfArrival`; el traslado, `Transfer_DoesNotMoveTheBalance` (de la 024a).
- Hash y guardado: `Hash_IncludesTheReturnsNotYetClosed`, `SavedWithReturnsNotYetClosed_HashesTheSameAndReachesTheSameBalance`, `SaveWithAReturnOfASystemTheGameDoesNotKnow_FailsNamingIt`, `WaterSavingTests.Section_RoundTrips_UnderItsEnglishNameAndVersion`.
- ID de texto: `Hash_DoesNotDependOnTheOrderTheSystemsAreRegisteredIn_WithRequestsNotYetClosed` y, para el punto 1 de la revisión de la 024a, `Hash_DoesNotDependOnTheOrderTheSystemsAreRegisteredIn_WithdrawingFromOneCell`.

**Decisiones propias**:
- El punto 1 de la revisión de la 024a queda arreglado dentro de los 4 archivos: `WaterLedger` numera los sistemas en orden ordinal de ID y `WaterRequests` traduce al recibir la petición, así que `WaterStepInput` no cambia.
- El aporte es `WaterReturn` / `WaterRequests.Return` (celda, sistema, peticionario, unidades); solo a la lámina hasta la 032a.
- Cuando varios aportes de un sistema pasan juntos de su saldo se conceden en orden canónico (celda, peticionario) hasta agotarlo, sin reparto proporcional. `[PREGUNTA: aplicada la recomendada: corte en orden canónico; la regla 12 no dice cómo repartir]`
- El recorte se hace en la 2a, antes de que la 2b liquide el resumen de k − R: lo servido por ese resumen se puede devolver desde el paso siguiente.
- Una petición de un sistema sin ID de texto se rechaza al pedirla (sin ID no se podría hashear ni guardar).

## Revisión de código
Fecha: 2026-12-17 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: los 4 de producción y sus tests · Filtro previo: `comprobar-premisas.ps1` sin hallazgos y rápidas en verde.
1. `SessionWater` construye `WaterSimulation` sin tabla de IDs; desde esta historia el rechazo llega antes, en `WaterRequests.Withdraw`/`Transfer`/`Return` — Consecuencia: la primera extracción, traslado o aporte en la partida montada lanzará «has no text id» — Propuesta: deuda (disparador: la historia de montaje del primer sistema que pida agua; `Session/` está fuera de alcance).
2. El número de sistema tiene dos sentidos: el de registro en `WaterRequests`, `Grant` y `BalanceOf`, y el canónico (orden ordinal del ID) en `WaterStepInput` y `WaterSnapshot`; los dos son `int` — Consecuencia: quien llame a `WaterSimulation.BeginStep` sin pasar por `WaterRequests`, con IDs registrados fuera de orden, cargaría el saldo a otro sistema sin error; hoy nadie lo hace — Propuesta: deuda (disparador: la primera historia que construya un `WaterStepInput` con extracciones fuera de `WaterProcesses`; dar un tipo propio al número canónico).

## Dependencias
- Depende de: [024a](historia-024a-saldo-de-agua-retirada.md)
- Desbloquea: 032a, 034b, 036, 039c

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-17 (cierre en lote) · **Evidencias**: 2026-12-17-bateria-b.md (commit 847f69fc), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote 2026-12-17 (bateria-b PASS). Decision propia confirmada: en 024, si varios aportes de un sistema superan su saldo se conceden por orden de celda y peticionario sin reparto proporcional.
