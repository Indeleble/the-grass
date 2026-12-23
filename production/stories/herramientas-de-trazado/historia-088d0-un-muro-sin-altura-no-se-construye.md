# Historia 088d0: Un muro de altura cero o negativa no se construye (TD-512)

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: En curso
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
- [ ] `WorkOrderValidation.Evaluate` da no construible un muro de altura 0 o negativa con `WorkOrderRejections.WallTooLow` (código 11, `wall_too_low`, el del glosario), igual que lo rechaza la forma del comando. Test antes que la implementación (aserción que falla: el código del rechazo de un muro de altura 0). Commit `fix(...)`, aparte.
- [ ] `WorkOrderRejections.IdOf(ReasonCode)` (de la 087) da `wall_too_low` para el 11; test por código (el de la clave de texto es de la 088b3).
- [ ] Ningún test de los códigos 1-10 cambia; el hash del día 1 12:00 no cambia.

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
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A: ver «hash»)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
