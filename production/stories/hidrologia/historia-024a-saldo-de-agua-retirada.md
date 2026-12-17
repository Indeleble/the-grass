# Historia 024a: Saldo de agua retirada y peticiones en vuelo

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: En curso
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
- [ ] CA-15d, CA-15f y CA-15i, solo la lógica pura de `WaterLedger`: lo que concede a un aporte nunca pasa del saldo del propio sistema, y el saldo de otro sistema no cuenta. El camino de la petición hasta el paso es de la 024.
- [ ] CA-15e, solo la lógica pura: dados W, W_max y un aporte al suelo, el cálculo devuelve cuánto entra en el suelo (hasta llenar el hueco) y cuánto pasa a la lámina, y la suma es el aporte. No se aplica dentro de un paso: hasta la 032a no hay entrada hacia el suelo, y es ella la que lo comprueba dentro del paso. `[PREGUNTA: aplicada la recomendada: acotar CA-15e a lógica pura aquí en vez de moverlo entero a la 032a]`
- [ ] CA-15k: el saldo sube lo servido, no lo pedido, cuando el paso k usa el resumen de k − R y no cuando ese resumen llega del solver; el traslado no lo mueve.
- [ ] El resumen devuelve lo servido **por posición** (`ServedWithdrawals`), sin decir de quién es cada entrada: la simulación conserva, por cada paso sin responder, el sistema de cada posición de su lista de extracciones, y lo exporta en `WaterSnapshot` junto a los R resúmenes pendientes.
- [ ] El saldo y las peticiones en vuelo entran en el hash y en el guardado (`StateVersion` 2 → 3); guardar y cargar con peticiones sin respuesta da el mismo hash y el mismo saldo R pasos después.
- [ ] En el hash y en el guardado el sistema va como **ID de texto** (lista de IDs en orden ordinal delante y posición en ella, ADR-0012 D1), nunca como el `int` de memoria: la misma partida con los sistemas registrados en otro orden da el mismo hash. Un ID que el juego no conoce hace fallar la carga con su nombre.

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
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/hidrologia/historia-006-entradas-y-extracciones.md; historia-015-procesos-del-paso-y-hash.md; historia-016-guardado-del-agua.md; historia-018-infiltracion-en-dos-clases.md
- Desbloquea: [024](historia-024-aportes-y-saldo-de-agua.md)

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
