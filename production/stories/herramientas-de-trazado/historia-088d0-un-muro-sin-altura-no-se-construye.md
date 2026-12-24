# Historia 088d0: Un muro de altura cero o negativa no se construye (TD-512)

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: Hecha (2026-12-24)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r721-terreno-088d0
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-23 (r683: sin cambios; puede ir en paralelo con la zanja tras la 087)

## Contexto
**Origen**: TD-512 (EXACTA y abierta; su disparador se cumple con la herramienta que pide la altura) y presupuesto de la 088d (hallazgo 6 de la revisión previa). `WorkOrderValidation.Evaluate` no rechaza un muro de altura 0 o negativa que la forma del comando sí rechaza.
**Especificación**: `mundo/terraformacion` (aprobada), regla 9.
**Pruebas**: CA-100 (la parte de la altura mínima).
**Requisitos**: TR-terra-011 (resto).
**ADR**: ADR-0016 (aprobado), D8; ADR-0026 (aprobado), nombres.
**Ensamblado**: Simulation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [x] `WorkOrderValidation.Evaluate` da no construible un muro de altura 0 o negativa con `WorkOrderRejections.WallTooLow` (código 11, `wall_too_low`, el del glosario), igual que lo rechaza la forma del comando. Test antes que la implementación (aserción que falla: el código del rechazo de un muro de altura 0). Commit `fix(...)`, aparte.
- [x] `WorkOrderRejections.IdOf(ReasonCode)` (de la 087) da `wall_too_low` para el 11; test por código (el de la clave de texto es de la 088b3).
- [x] Ningún test de los códigos 1-10 cambia; el hash del día 1 12:00 no cambia.

## Archivos
Producción: 2 (≤ 5).
- src/Simulation/World/Terraforming/WorkOrderValidation.cs
- src/Simulation/World/Terraforming/ConfirmWorkOrder.cs (`WorkOrderRejections.WallTooLow` y su fila en `IdOf`)
Tests: casos nuevos en los de `WorkOrderValidation`.

## Fuera de alcance
- La herramienta y el muro libre (088d).

## Deuda
- `comprobar-deuda.ps1`: **TD-512** EXACTA (se paga aquí). CARPETA en `World/Terraforming/`: TD-482, TD-483, TD-504 (la 088d lo dice).

## Qué cambia en el hash, la huella y el soak
Añade un código de motivo sin cambiar el formato ni la versión del comando; cambia la validación de un caso que no sale en ninguna partida de hoy. Hash del día 1 12:00 sin cambio; sin soak.

## Dependencias
- Depende de: 087 (`IdOf`).
- Desbloquea: 088d.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial**: con solo la firma `WorkOrderRejections.WallTooLow` (sin validación ni fila en `IdOf`), `dotnet test tests/Simulation.Tests -m:1 --filter "FullyQualifiedName~WorkOrderValidationTests|FullyQualifiedName~TerraformingPlanEvaluatorTests"`: 5 fallos, 29 pasan.
- `WorkOrderValidationTests.Evaluate_AWallWithoutHeight_IsTooLow(0, -1, int.MinValue)` y `Evaluate_AWallWithoutHeightBesideATallOne_IsTooLow`: `Expected: ReasonCode { Id = 11 } / Actual: ReasonCode { Id = 0 }`.
- `TerraformingPlanEvaluatorTests.IdOf_EachReasonOfAWorkOrder_IsItsIdInTheGlossary(11, "wall_too_low")`: `Expected: "wall_too_low" / Actual: null`.
**Verde final** (2026-12-23, `10645408`):
- `dotnet test tests/Simulation.Tests -m:1 --filter "FullyQualifiedName~World.Terraforming"`: 784 pasan, 0 fallan.
- `dotnet test TheGrass.sln -m:1 --filter "Category!=Slow"`: Presentation 2332 pasan; Simulation 9286 pasan, 1 omitido, 0 fallan.
- Lentas de `Terraforming`: 13 pasan.
- Build del hook sin fallos, `dotnet format --verify-no-changes` limpio, `comprobar-premisas.ps1` sin hallazgos.
- SimCli `--seed 1 --days 1`: día 1 12:00 = `85950f9b58720786`, el vigente en `main` tras r710 (`production/informes/diagnosticos/caudal-r710-2026-12-23.md`). La ejecución se paró tras ese punto.

**Decisiones propias**
- La altura se comprueba después de «no existe» (mapa y material) y antes que «demasiado alto» (`WorkOrderValidation.WhyNotPlanned`).
- `IdOf_ACodeThatIsNoReasonOfAWorkOrder_IsNull` pasa de 11 a 12, porque el 11 ya es un motivo.
- Los tests nuevos van en `WorkOrderValidationTests.cs` (no existía). Reclamé además `TerraformingPlanEvaluatorTests.cs`, que no tenía dueño, para los casos de `IdOf`.

## Revisión de código
Autorrevisión de la sesión que implementó (no sustituye a la revisión independiente previa a integrar). Diff `main...HEAD` de `src/`.
**Veredicto: APROBADA** · defectos serios 0, medios 0, menores 0.
- Arquitectura y determinismo: C# puro, sin estado nuevo, sin cambio de formato ni de versión del comando. Sin números de diseño (el 0 es el límite que ya usa `ConfirmWorkOrder.CheckWalls`).
- TDD: `test(...)` antes que `fix(...)`, con fallo por aserción.
- La clave de texto `tools.terrain_reason.wall_too_low` ya existe en `en` y `es`.
- Observaciones, fuera del alcance:
  - `TerrainRejectionTextsTests` sigue enumerando los códigos 1-10 y añade `wall_too_low` a mano; pasa, pero su nombre «AreTen» ya no cuenta todos los motivos (para la 088b3).
  - [PREGUNTA] Un muro de coronación plana por debajo de todas sus bases no tiene ninguna sección y la consulta lo sigue dando por construible. No es «altura ≤ 0» del comando. La 088d excluye la coronación plana: decidirlo en las historias 002 y 003.
  - `WorkOrderValidation.cs` ya pasaba de 300 líneas antes de esta historia.

## Deuda al cerrar
- **TD-512:** pagada aquí; la principal la cierra.
- **TD-504** (EXACTA): ya resuelta antes de esta historia por `cell_already_walled` (`IsAnyWalled`, y el solape para los muros sin terminar); proponer cerrarla.
- **TD-462** (EXACTA): no se paga; cambia el formato y la versión del comando, fuera del alcance. Proponer historia propia.
- Carpeta (TD-459, 482, 483, 503, 505, 508-511): ningún disparador cumplido; esta historia no toca sus archivos.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A: ver «hash»)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-24 (cierre en lote) · **Evidencias**: 2026-12-24-bateria.md (commit 61e283c5), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: usuario, 2026-12-24: cierra las de logica y datos con las decisiones de las sesiones tal como estan; acepta cerrar con hallazgos abiertos de la epica que no afectan a estas historias
