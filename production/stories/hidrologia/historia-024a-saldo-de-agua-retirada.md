# Historia 024a: Saldo de agua retirada y peticiones en vuelo

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Hecha (2026-12-17)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r250-hidrologia-024a
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-17

## Contexto
Parte 1 de 2 de la [024](historia-024-aportes-y-saldo-de-agua.md), partida el 2026-12-17: contada contra el código de `main`, la ficha entera tocaba 6 archivos de producción. Aquí van el saldo y su estado; en la 024, los aportes por las peticiones.

**Condición previa: concedido** (`src/Simulation/Water/`; permiso del usuario, D128, 2026-12-17, «doy permisos»).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), regla 12 y casos límite
**Pruebas**: `pruebas.md` (en borrador), CA-15d, CA-15e, CA-15f, CA-15i (parte pura), CA-15k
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
- [x] CA-15d, CA-15f y CA-15i, solo la lógica pura de `WaterLedger`: lo que concede a un aporte nunca pasa del saldo del propio sistema, y el saldo de otro sistema no cuenta. El camino de la petición hasta el paso es de la 024.
- [x] CA-15e, solo la lógica pura: dados W, W_max y un aporte al suelo, el cálculo devuelve cuánto entra en el suelo (hasta llenar el hueco) y cuánto pasa a la lámina, y la suma es el aporte. No se aplica dentro de un paso: hasta la 032a no hay entrada hacia el suelo, y es ella la que lo comprueba dentro del paso. `[PREGUNTA: aplicada la recomendada: acotar CA-15e a lógica pura aquí en vez de moverlo entero a la 032a]`
- [x] CA-15k: el saldo sube lo servido, no lo pedido, cuando el paso k usa el resumen de k − R y no cuando ese resumen llega del solver; el traslado no lo mueve.
- [x] El resumen devuelve lo servido **por posición** (`ServedWithdrawals`), sin decir de quién es cada entrada: la simulación conserva, por cada paso sin responder, el sistema de cada posición de su lista de extracciones, y lo exporta en `WaterSnapshot` junto a los R resúmenes pendientes.
- [x] El saldo y las peticiones en vuelo entran en el hash y en el guardado (`StateVersion` 2 → 3); guardar y cargar con peticiones sin respuesta da el mismo hash y el mismo saldo R pasos después.
- [x] En el hash y en el guardado el sistema va como **ID de texto** (lista de IDs en orden ordinal delante y posición en ella, ADR-0012 D1), nunca como el `int` de memoria: la misma partida con los sistemas registrados en otro orden da el mismo hash. Un ID que el juego no conoce hace fallar la carga con su nombre. *(Con salvedad: dos sistemas extrayendo de la misma celda; punto 1 de la revisión.)*

## Notas de implementación
- `WaterWithdrawal.System` y `WaterTransfer.System` son hoy `int` (`WaterStepInput.cs:12` y `:14`). Se quedan `int` en memoria; `WaterLedger` tiene la tabla entre ese entero y el ID de texto en inglés. `[PREGUNTA: aplicada la recomendada: ID de texto en el guardado y en el hash, siguiendo ADR-0012 D1; D1 lo dice para referencias a contenido y aquí se aplica igual a los sistemas]`
- Coste de esa decisión: la tabla de correspondencia, unos bytes por hash y por guardado (la lista de IDs), una traducción al exportar e importar (nunca en el bucle del paso) y la subida de `StateVersion`. A cambio, ni el hash ni un guardado dependen del orden en que se registren los sistemas o se carguen los mods.
- Las peticiones aún **sin cerrar** (`WaterRequests.WriteState`, en `WaterProcesses.cs`) siguen escribiendo el `int` hasta la 024, que toca ese archivo. En la partida montada esa lista está vacía.
- `SessionWater` construye `WaterSnapshot` con tres argumentos: lo nuevo entra como propiedad `init` con valor vacío por defecto, para no tocar `Session/`.

## Hash montado
El agua está montada en `GameSession`, así que esta historia **cambia el hash del sistema `water` de la partida montada** aunque nadie pida agua todavía (hay campos nuevos en la sección, vacíos). Por eso:
- se comprueba que dos ejecuciones con la misma semilla dan el mismo hash nuevo, y que los demás sistemas no cambian de hash;
- la línea base del soak se renueva **solo con el OK del usuario** (D18); hasta tenerlo, la divergencia se anota como esperada y no se renueva nada;
- la 024 vuelve a cambiarlo. Se recomienda hacerlas en cadena (024a → 024) e integrarlas en la misma tanda: un soak y una sola renovación.

## Fuera de alcance
- Aportes como petición, su recorte al cerrar el paso y CA-15h (024). Los comandos de riego y de los colonos.

## Archivos
- src/Simulation/Water/WaterLedger.cs (nuevo)
- src/Simulation/Water/WaterSimulation.cs
- src/Simulation/Water/WaterSnapshot.cs
- src/Simulation/Water/WaterStateHashing.cs
- src/Simulation/Water/WaterSaving.cs

5 archivos de producción. Tests, que no cuentan: `tests/Simulation.Tests/Water/WaterLedgerTests.cs` y los que haya que ampliar en esa carpeta.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): con firmas que compilan y sin comportamiento, `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~WaterLedgerTests|FullyQualifiedName~WaterSavingTests"` → 23 en rojo, 13 en verde. Aserciones que fallan, entre ellas:
- `WaterLedgerTests.Return_WithinTheBalance_IsGrantedWhole` — `Assert.Equal() Failure: Values differ · Expected: 60000 · Actual: 0`
- `WaterLedgerTests.ReturnToTheSoil_FillsTheGapAndSendsTheRestToTheSheet(10, 10, 5, 0, 5)` — `Expected: SoilReturn { ToSoilUnits = 0, ToSheetUnits = 50000 } · Actual: SoilReturn { ToSoilUnits = 0, ToSheetUnits = 0 }`
- `WaterLedgerTests.Balance_RisesByWhatWasServed_InTheStepThatUsesTheSummaryRStepsLater` — `Expected: 75000 · Actual: 0`
- `WaterLedgerTests.Balance_DoesNotRise_WhenTheSummaryOnlyArrivesFromTheSolver` — `Assert.Equal() Failure: Collections differ · Expected: [1, 0] · Actual: []`
- `WaterLedgerTests.Hash_IncludesWhoWaitsForEachPosition` — `Assert.NotEqual() Failure: Values are equal`
- `WaterSavingTests.Section_RoundTrips_UnderItsEnglishNameAndVersion` — `Expected: 3 · Actual: 2`
**Verde final** (lo rellena /dev-story), sobre `cd2d97bd`:
- `dotnet test TheGrass.sln --filter "Category!=Slow"`: 8384 en `Simulation.Tests` y 1481 en `Presentation.Tests`, 0 fallan. Build sin warnings; `dotnet format --verify-no-changes` limpio.
- `dotnet test tests/Simulation.Tests --filter "Category=Slow&FullyQualifiedName~Water"`: 28 pasan, 0 fallan.
- `dotnet test tests/Simulation.Tests --filter "Category=Slow&FullyQualifiedName~Session"`: 14 pasan, 0 fallan.

**Hash montado** (`dotnet run --project tools/SimCli -c Release -- --seed 1 --days 1 --per-system`, dos ejecuciones seguidas, idénticas en total y en los nueve sistemas; `conservation_violation: none`):

| Punto | total (línea base → nuevo) | `water` (línea base → nuevo) |
|---|---|---|
| día 1 12:00, paso 360 | `f0111ffd7b28c296` → `8bb943b6427d9e34` | `2a74483e78458924` → `ec6a476f3f37c8ee` |
| día 1 24:00, paso 1080 | `0d59f30b7b59b9c9` → `37ec49c5baaf8b36` | `f2700f868b24f80d` → `ffb66cdd2a029c3f` |

Los otros ocho sistemas (`commands`, `game.status`, `loop.clock`, `loop.deferred_day`, `resources`, `settlers.lifecycle`, `settlers.needs`, `world.terrain`) dan en ambos puntos el hash de `tests/Simulation.Tests/soak/baseline-s1-d30.json`. Divergencia esperada: **sin soak y sin renovar la línea base** en esta sesión; lo hace la principal al final de la cadena 024a → 024.

**Tests por criterio** (`WaterLedgerTests` salvo que se diga otro):
- CA-15d, CA-15f, CA-15i: `Return_WithinTheBalance_IsGrantedWhole`, `Return_BeyondTheBalance_IsCutToIt`, `Return_ByAnotherSystem_GetsNothingAndLeavesTheOwnersBalance`.
- CA-15e: `ReturnToTheSoil_FillsTheGapAndSendsTheRestToTheSheet`.
- CA-15k: `Balance_RisesByWhatWasServed_InTheStepThatUsesTheSummaryRStepsLater`, `Balance_DoesNotRise_WhenTheSummaryOnlyArrivesFromTheSolver`, `Transfer_DoesNotMoveTheBalance`.
- Posiciones en vuelo: `Balance_DoesNotRise_WhenTheSummaryOnlyArrivesFromTheSolver`, `Hash_IncludesWhoWaitsForEachPosition`.
- Hash y guardado: `SavedWithRequestsInFlight_HashesTheSameAndReachesTheSameBalance`, `Hash_IncludesTheBalance`, `WaterSavingTests.Section_RoundTrips_UnderItsEnglishNameAndVersion`.
- ID de texto: `Hash_DoesNotDependOnTheOrderTheSystemsAreRegisteredIn` (sistemas en celdas distintas; ver punto 1 de la revisión), `SaveLoadedWithTheSystemsInAnotherOrder_GivesEachItsBalance`, `SaveWithASystemTheGameDoesNotKnow_FailsNamingIt`.

**Decisiones propias**:
- La sección lista solo los sistemas con saldo o con peticiones en vuelo, no todos los registrados: registrar un sistema nuevo que no ha pedido agua no cambia el hash (`WaterStateHashing.WriteLedger`).
- La tabla de IDs entra por un constructor nuevo de `WaterSimulation`; el de tres argumentos tiene tabla vacía, y un paso con una extracción de un sistema sin ID se rechaza antes de llegar al solver.
- Los tests de guardado que importaban con versión 1 (y fallaban por la versión, no por lo que probaban) importan ahora con la versión actual.

## Revisión de código
Fecha: 2026-12-17 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: los 5 de producción y sus tests · Filtro previo: `comprobar-premisas.ps1` sin hallazgos y rápidas en verde.
1. `WaterStepInput` y `WaterRequests` ordenan por el `int` del sistema: si dos sistemas extraen **de la misma celda**, registrarlos en otro orden cambia el orden de sus posiciones en vuelo (y a quién va la unidad sobrante del reparto), así que el hash sí cambia. El criterio «registrados en otro orden, mismo hash» solo queda cubierto con extracciones en celdas distintas — Consecuencia: dos juegos con los mismos mods en otro orden divergirían; hoy a nadie, no hay sistemas que extraigan en la partida montada — Propuesta: deuda (disparador: historia 024, que toca `WaterProcesses.cs`; ordenar por ID de texto, p. ej. dando los `int` en orden ordinal de ID). No se arregla aquí porque pide tocar archivos de producción fuera de los 5 (sexto archivo: parar).
2. `SessionWater` construye `WaterSimulation` sin tabla de IDs — Consecuencia: la primera extracción en la partida montada lanzará «has no text id» hasta que se le pase la tabla — Propuesta: deuda (disparador: la historia que monte el primer sistema que extraiga agua; `Session/` está fuera de alcance aquí).

## Dependencias
- Depende de: production/stories/hidrologia/historia-006-entradas-y-extracciones.md; historia-015-procesos-del-paso-y-hash.md; historia-016-guardado-del-agua.md; historia-018-infiltracion-en-dos-clases.md
- Desbloquea: [024](historia-024-aportes-y-saldo-de-agua.md)

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-17 (cierre en lote) · **Evidencias**: 2026-12-17-bateria-b.md (commit 847f69fc), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote 2026-12-17 (bateria-b PASS). Decision propia confirmada: en 024, si varios aportes de un sistema superan su saldo se conceden por orden de celda y peticionario sin reparto proporcional.
