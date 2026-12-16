# Historia 036: Coronación del muro libre y cota objetivo

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-14

## Contexto
**Origen**: decisiones D93 y D99 a D101 (pipeta de cota objetivo).
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), regla 9a
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-117, CA-118, CA-126
**Requisitos**: TR-terra-002
**ADR**: ADR-0003, ADR-0004, ADR-0006, ADR-0008 (aprobados)
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna

## Criterios de aceptación
- [x] CA-117: con coronación plana todas las coronaciones quedan a la base más alta más la altura pedida; siguiendo el terreno, cada segmento mide la altura pedida.
- [x] CA-118: un muro plano cuyo segmento más bajo pasa del máximo del material da `wall_too_high`.
- [x] CA-126: con una cota C dada, las celdas con la base a C o por encima no llevan segmento (sigue siendo un muro) y, si alguna pasaría del máximo, `wall_too_high` con esas celdas en la evaluación para que el plano las marque.
- [x] El muro terminado guarda si es plano y su cota C, y entran en el hash.

## Notas de implementación
- La simulación solo conoce la cota C: «plana por arriba» con una altura la convierte en C la herramienta (C = base más alta + altura, M7) o el propio comando con un campo de altura; el comando lleva C (decidido por el usuario, 2026-12-14), y la consulta de la vista previa calcula la base más alta para la herramienta.
- La pipeta y el cuentagotas que toma la coronación de un muro (D102) son de la interfaz (épica de herramientas de trazado); aquí no hay consulta nueva: la cota de una coronación ya se lee de `StandingWalls.TryGetCrown`.
- Campo nuevo en el códec de `terraforming.confirm`; la versión sube respecto a la última integrada (027, 034; I8).
- Las celdas que pasan del máximo van en la evaluación como las de un talud que no aterriza (`Footprint`), para que el plano las marque sobre la forma dibujada (D100, D44).

## Fuera de alcance
- Subir y ampliar un muro plano (030-2 y 033; CA-119 se comprueba en la 033). La interfaz de la pipeta.

## Archivos
- src/Simulation/World/Terraforming/Walls.cs
- src/Simulation/World/Terraforming/ConfirmWorkOrder.cs
- src/Simulation/World/Terraforming/ConfirmWorkOrderCodec.cs
- src/Simulation/World/Terraforming/WorkOrderValidation.cs
- tests/Simulation.Tests/World/Terraforming/WallTests.cs

## Evidencias
**Exigido**: test xUnit escrito antes y en verde.
**Fallo inicial** (lo rellena /dev-story): commit `2987a7c2`, el proyecto de tests no compila: CS0117/CS1061/CS1739 (faltan `WallLine.FlatCrown`, `Wall.FlatCrown`, `WorkOrderEvaluation.TooHigh` y `WorkOrderValidation.HighestBase`).
**Verde final** (lo rellena /dev-story): build sin warnings y `dotnet format --verify-no-changes` limpio. Rápidas de la solución: 1303 de Presentation y 7766 de Simulation, con un fallo (`Register_DeclaresTerraformingConfirm` esperaba la versión 3) corregido en `fb76b1ad`. Tras el refactor: 963 en verde (Terraforming, con sus lentas, y Architecture).

## Dependencias
- Depende de: production/stories/terraformacion/historia-027-muro-libre.md. No va a la vez que la 034 ni la 037 (`Walls.cs`, `WorkOrderValidation.cs`, códec).
- Desbloquea: 033

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. Desviación: no se pasa soak en esta sesión.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [x] /revisar-codigo aprobado.

## Revisión de código
Fecha: 2026-12-14 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `Walls.cs`, `ConfirmWorkOrder.cs`, `ConfirmWorkOrderCodec.cs`, `WorkOrderValidation.cs`, sus tests (revisión propia, sin subagente)
1. `WorkOrderValidation.Evaluate` pasaba de unas 30 líneas — Consecuencia: cada rechazo nuevo la alarga — Propuesta: arreglado en el commit de refactor.
2. Subir o bajar un muro plano tiene que mover también su `FlatCrown` (D96) y ampliarlo, usarla (CA-119) — Consecuencia: el muro diría una cota que ya no tiene — Propuesta: deuda (disparador: historias 030-2, 032-2 y 033).
3. La historia cita el manifiesto 2026-12-08b y el vigente es 2026-12-12b; los cambios posteriores no afectan a terraformación — Consecuencia: `/story-readiness` la marcaría antigua — Propuesta: ninguna.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
