# Historia 057: Continuar un plano todavía en cola no deja escalón

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), arreglo de la revisión de módulo
> **Arreglo de**: modulo-obras-hidraulicas-2027-01-01.md, M2 (medio) y M5 (menor)
> **Estado**: Hecha (2027-01-01)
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
- [x] Con un plano en cola, otro que lo continúa toma su fondo y sus caras como los de un trazo anterior, sin meterlo en el comando. El resultado es el mismo que confirmando las dos a la vez. Test antes. (`Evaluate_ContinuingAQueuedDitch_IsAsIfBothWereOnePlan`, `ContinuingAQueuedDitch_SendsTheSameAsBothAtOnce`, `TheGhost_FromAQueuedDitch_TakesItsBed`)
- [x] Si comparten cara, la vista previa lo dice antes de confirmar. (`Evaluate_OverAFaceOfAQueuedDitch_SaysItHasOne`, `OverAFaceOfAQueuedDitch_ThePreviewSaysSoAndNothingIsSent`)
- [x] Si al confirmar el fondo o las bocas han cambiado respecto a lo mostrado, se avisa como cuando cambian las caras. (`Confirm_IfTheBedChanged_SendsNothing`, `Confirm_IfTheMouthsChanged_SendsNothing`)

## Archivos
Producción: 4 (≤ 5). `DitchPreview.cs`, previsto, no ha hecho falta: el motivo de cara ocupada sale solo.
- src/Presentation/Tools/DitchPlanController.cs
- src/Presentation/Tools/DitchConfirmation.cs
- src/Presentation/Tools/DitchGhost.cs (no previsto: el fantasma cuenta también la cola)
- src/Simulation/Preview/DitchPlanEvaluator.cs

Tests: `DitchPlanControllerQueuedTests.cs`, `DitchPlanEvaluatorTests.Queued.cs`, `DitchPlanEvaluatorTests.cs` y `ArchitectureTests.cs` (la vista nombra `DitchBedLevel`, un registro de valores).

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

**Verde final**:
- `dotnet build TheGrass.sln`: 0 avisos, 0 errores. `dotnet format --verify-no-changes`: limpio.
- Rápidas de la solución (`Category!=Slow`): presentación 4.163 pasan; simulación 12.413 pasan, 1 omitido y 1 fallo (`Presentation_ReadsNoWorkingStateOfTheSimulation`, por nombrar `DitchBedLevel`). Añadido a su lista, `ArchitectureTests` pasa entero (61). La revisión previa (r1316) repitió las rápidas en `61f4a7815`: verdes (presentación 4.163; simulación 12.414 y 1 omitido).
- Lentas: ninguna en `Preview`; `data/` no cambia.
- SimCli `--seed 1 --days 1` con río (Release, 8 hilos): día 1 12:00 `535b9d6f9013378b`, 24:00 `4196cf8193ad2ac0`, sin rechazos ni violaciones de conservación.
- `comprobar-deuda.ps1 -Rama`: la rama no toca archivos con deuda abierta.

## Decisiones propias
- La cola entra en la vista previa como las caras y fondos ya calculados al mandar cada orden (`DitchPlan.Queued`), no volviendo a evaluar sus trazos: es lo que dice el comando.
- `[PREGUNTA: aplicada la recomendada]` Un cambio solo de fondo o de bocas entre lo mostrado y la confirmación no se manda, como uno solo de caras. El suelo bajo el mismo fondo no cuenta.
- Sobre una cara de una acequia en cola se dice lo mismo que sobre una construida («Aquí ya hay una acequia…»).
- La cola es la de la herramienta: no incluye órdenes de otro emisor. Tras guardar y cargar (por lectura del código, revisión previa): la simulación guarda su cola y aplica las órdenes al reanudar, pero la herramienta no las conoce y la vista previa no las contaría. Hoy no ocurre, porque el juego no guarda ni carga. Destino: TD-513.

## Revisión de código
Pendiente de la revisión independiente.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2027-01-01 (cierre en lote) · **Evidencias**: 2027-01-01-bateria-d.md (commit c9ee8d331), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2027-01-01: el usuario da por buenas las capturas. Panel en ingles solo probado por tests.
