# Historia 057: Continuar un plano todavía en cola no deja escalón

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), arreglo de la revisión de módulo
> **Arreglo de**: modulo-obras-hidraulicas-2027-01-01.md, M2 (medio) y M5 (menor)
> **Estado**: En curso
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r1315-057
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
En pausa, una acequia trazada desde la punta de otra confirmada y sin aplicar no la ve y deja un escalón. Además, al confirmar no se compara el fondo que vio el jugador. Detalle: [revisión](../../informes/revisiones/modulo-obras-hidraulicas-2027-01-01.md), M2 y M5.
**Especificación**: `agua/obras-hidraulicas` (aprobada), regla 3 («Continuar una acequia construida»).
**ADR**: ADR-0020 (aprobado).
**Ensamblados**: Presentation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] Con un plano en cola, otro que lo continúa toma su fondo y sus caras como los de un trazo anterior, sin meterlo en el comando. El resultado es el mismo que confirmando las dos a la vez. Test antes.
- [ ] Si comparten cara, la vista previa lo dice antes de confirmar.
- [ ] Si al confirmar el fondo o las bocas han cambiado respecto a lo mostrado, se avisa como cuando cambian las caras.

## Archivos
Producción: 4 (≤ 5).
- src/Presentation/Tools/DitchPlanController.cs
- src/Presentation/Tools/DitchConfirmation.cs
- src/Presentation/Tools/DitchPreview.cs
- src/Simulation/Preview/DitchPlanEvaluator.cs

## Fuera de alcance
- Caminos (caso J2).

## Qué cambia en el hash, la huella y el soak
La vista previa no entra en el hash; se comprueba con el punto del día 1.

## Dependencias
- Depende de: —.

## Evidencias
**Fallo inicial** (antes de implementar; solo estaba la propiedad `DitchPlan.Queued`, sin efecto):
`dotnet test tests/Simulation.Tests -m:1 --filter "FullyQualifiedName~DitchPlanEvaluatorTests"` (2 fallan, 190 pasan)
- `Evaluate_ContinuingAQueuedDitch_IsAsIfBothWereOnePlan`: `Assert.Equal() Failure: Collections differ` (esperado Bed 95000, actual 97000: el escalón).
- `Evaluate_OverAFaceOfAQueuedDitch_SaysItHasOne`: `Assert.Single() Failure: The collection was empty` (sin motivo de cara ocupada).

`dotnet test tests/Presentation.Tests -m:1 --filter "FullyQualifiedName~DitchPlanControllerQueuedTests"` (5 fallan de 5)
- `ContinuingAQueuedDitch_SendsTheSameAsBothAtOnce` y `OverAFaceOfAQueuedDitch_ThePreviewSaysSoAndNothingIsSent`: `Assert.Single() Failure: The collection was empty`.
- `TheGhost_FromAQueuedDitch_TakesItsBed`: `Assert.Equal() Failure` (esperado 995000, actual 997000).
- `Confirm_IfTheBedChanged_SendsNothing` y `Confirm_IfTheMouthsChanged_SendsNothing`: `Assert.Empty() Failure: Collection was not empty` (se manda sin avisar).

**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
