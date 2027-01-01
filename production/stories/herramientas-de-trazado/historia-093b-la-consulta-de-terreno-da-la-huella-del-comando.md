# Historia 093b: La consulta de terreno calcula la huella y el comando la lleva

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: Hecha (2026-12-26)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r738-terreno-093b
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-23 (r728: partida de la 093 tras la previa r729; puesta después de la 088b)

## Contexto
**Origen**: TD-462; segunda mitad de la 093.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 4.
**Requisitos**: TR-trazado-002, TR-trazado-010.
**ADR**: ADR-0003 (aprobado), D7; ADR-0016 (aprobado), D7, D8 y D9 (la evaluación, en el hilo de trabajo, nunca en el principal).
**Ensamblado**: Simulation y Presentation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `3a6dfe3d`)
- `TerraformingPlanEvaluator.Evaluate` ya llama a `world.Terraforming.Evaluate` en el hilo de la consulta (`TerraformingPlanEvaluator.cs:59`).
- `CommandOf` solo resuelve celdas (`:76-80`) y se llama al confirmar, en el hilo de la vista: **no debe evaluar**.
- `PreviewResult` entrega la `PlanEvaluation` entera: lo que la consulta deje en ella llega a la herramienta.
- La 088b (leída en `sesion/r720-terreno-088b`, pendiente de integrar) ya llama a `CommandOf(plan, readers)` en `TerrainConfirmation.Send` (`TerrainPlanController.cs:361`) y en el arnés (`TerrainPlanControllerHarness.cs:133`). `Settle` tiene la respuesta revalidada, pero no se la pasa a `Send`.

## Reglas que fija esta historia
- `Evaluate` calcula `WorkOrderFingerprint.Of` con la evaluación que ya tiene y la deja en `PlanEvaluation.OrderFingerprint` (`default` si no hay celdas que cavar). No entra en `PlanEvaluation.Fingerprint()`.
- `CommandOf(plan, world, seen)` recibe esa huella y la pone en el comando sin volver a evaluar. El parámetro es obligatorio, para que ninguna herramienta lo olvide sin que el compilador avise.
- La herramienta de terreno pasa a `CommandOf` la `OrderFingerprint` de la evaluación revalidada (la de la respuesta con la que confirma).

## Criterios de aceptación
- [x] Test antes que la implementación (aserción que falla: la huella de la evaluación es `default`): tras `Evaluate` sobre una captura, `OrderFingerprint` es igual a `WorkOrderFingerprint.Of` sobre el estado del que sale la captura (con los lectores de captura de `CaptureTerraformingReaderTests`).
- [x] El comando de `CommandOf` con esa huella, aplicado sin cambios, se acepta; tras cambiar el terreno de la zanja, se rechaza con `ResultChanged`.
- [x] `CommandOf` no llama a `world.Terraforming`: con lectores que lanzan al pedirlo, devuelve el comando con la huella recibida.
- [x] Un plano que no cava nada (`Area` vacía) deja `OrderFingerprint` en `default` y lo sigue rechazando la forma del comando, sin excepción.
- [x] `PlanEvaluation.Fingerprint()` da el mismo valor con y sin `OrderFingerprint`.
- [x] Al confirmar en la herramienta de terreno, el comando enviado lleva la `OrderFingerprint` de la evaluación revalidada, que no es `default` (aserción que falla: el comando enviado no la lleva).

## Archivos
Producción: 3 (≤ 5).
- src/Simulation/Preview/PlanEvaluation.cs (`OrderFingerprint`)
- src/Simulation/World/Terraforming/TerraformingPlanEvaluator.cs
- src/Presentation/Tools/TerrainPlanController.cs (`Settle` pasa a `Send` la respuesta revalidada)

Tests:
- `tests/Simulation.Tests/World/Terraforming/TerraformingPlanEvaluatorTests.cs` y `TrenchFromTheRiverTests.cs` (su llamada a `CommandOf`, línea 155, gana el parámetro). La segunda es `Slow`: se pasan las lentas de `Terraforming`.
- `tests/Presentation.Tests/Tools/TerrainPlanControllerHarness.cs` (su `CommandOf` pone la huella de evaluar el mismo plano con los mismos lectores) y `TerrainPlanControllerTests.cs`.

## Fuera de alcance
- Cambiar lo que la herramienta compara al revalidar (088b) y el texto del rechazo.

## Deuda
- Cierra **TD-462** con la 093. `comprobar-deuda.ps1` se pasa al empezar con estos 3 archivos.

## Qué cambia en el hash, la huella y el soak
Nada en el estado ni en el códec. Sin soak propio.

## Dependencias
- Depende de: 093 y **088b integrada** (esta historia cambia su envío).
- **En serie, antes de la 089a y la 088d**, que tocan `TerraformingPlanEvaluator.cs`: sus comandos llevan huella porque `Evaluate` la calcula para toda evaluación del encargo.
## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (commit `c3bf1e60`, solo firmas y tests):
- `Evaluate_ATrenchOverACapture_FingerprintsItsOrderAsTheStateDoes`: `Assert.Equal` esperaba la huella del estado y dio `PlanFingerprint { Value = 0, IsValid = False }`.
- `CommandOf_DoesNotPriceTheOrderAgain_AndCarriesTheFingerprintGiven`: esperaba la huella dada y dio `default`.
- `CommandOf_WithTheFingerprintOfItsEvaluation_IsAcceptedOnlyWhileTheGroundStaysAsSeen`: `Assert.True(command.Fingerprint.IsValid)` dio `False`.
- `Confirm_SendsTheFingerprintOfTheRevalidatedOrder`: `Assert.True(sent.Fingerprint.IsValid)` dio `False`.
- Los criterios 4 y 5 son guardas de lo que no debe cambiar: pasaban ya con las firmas.

**Verde final** (`5b9623b7`): `TerraformingPlanEvaluatorTests` y `CaptureTerraformingReaderTests` 42/42; `TerrainPlanController*` 15/15; lentas de `Terraforming` 13/13; batería rápida: Simulation 9312 (1 omitida), Presentation 2373, sin fallos. `dotnet format --verify-no-changes` y `comprobar-premisas.ps1` sin hallazgos.

**Archivo de test añadido a la lista**: `tests/Simulation.Tests/Preview/CaptureTerraformingReaderTests.cs` (reclamado), porque los lectores de captura del criterio 1 son privados suyos.

## Revisión de código
Autorrevisión (2026-12-24) del diff `5b6741c3..5b9623b7`; no sustituye a la previa independiente.
- Producción: 3 archivos, los de la ficha. Simulation sin Godot; sin números de diseño; la huella se calcula en `Evaluate` (hilo de la consulta, ADR-0016 D9) y `CommandOf` solo resuelve celdas.
- `OrderFingerprint` queda fuera de `PlanEvaluation.Fingerprint()`: su forma canónica no cambia (TD-206 no se dispara). TD-205 y TD-229 tampoco: no cambian `AddCost` ni `Fingerprint()`. De las deudas de carpeta, ninguna cumple su disparador salvo TD-462, que se cierra.
- La huella usa el catálogo de sustratos del evaluador y el dueño el de su validación: deben ser la misma lista, como ya exigen los costes. Lo cumple quien monta la herramienta (088c).
- **Hallazgo (medio), fuera del alcance de esta ficha:** `TerrainConfirmation.Settle` (088b) compara solo `PlanEvaluation.Fingerprint()`. Si entre la vista y la revalidación cambian las celdas o los muros sin cambiar partes ni costes, envía con la huella revalidada, que el jugador no ha visto (regla 4 de las herramientas). `Confirm_SendsTheFingerprintOfTheRevalidatedOrder` reproduce ese caso: si se decide comparar también `OrderFingerprint`, ese test cambia a «no envía y lo dice». No se arregla aquí: «Fuera de alcance» excluye cambiar lo que se compara. Queda para la principal.
- Rendimiento: `Evaluate` calcula ahora los volúmenes dos veces (costes y huella), en el hilo de la consulta; sin medir.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Sin parte visible; decisiones propias aceptadas por el usuario el 2026-12-26; bateria 2026-12-26-bateria-b (PASS).
