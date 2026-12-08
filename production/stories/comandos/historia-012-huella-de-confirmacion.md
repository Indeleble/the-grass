# Historia 012: Huella de confirmación

> **Épica**: comandos (`production/epics/comandos.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/dev-comandos-012
> **Versión del manifiesto**: 2026-12-08a
> **Última actualización**: 2026-12-08

> **Reescrita el 2026-12-08 (admin, decisión del usuario, opción A).** Hay **un solo tipo de huella**, `Preview/PlanFingerprint`, ya implementado en geometria-compartida 013. No se crea un tipo de huella en `Commands/`. Cambia CA-C012-3: la huella por defecto **no es válida y nunca coincide** (sustituye a la confirmación del 2026-12-05, «sin valor reservado»). Se ajustan archivos y dependencias.

## Contexto
**Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (estado: aprobado), «Pendiente de arquitectura» (confirmación atómica)
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-15f (rechazo al aplicar); las de trazado se cierran en su épica
**Requisitos**: TR-trazado-002
**ADR**: ADR-0003 — Comandos (estado: aprobado), D7; ADR-0002 D11 (escritor canónico)
**Resumen del ADR**: la vista previa devuelve la evaluación y su huella de 64 bits; el comando la lleva; al aplicar, el dueño evalúa con la misma función y, si no coincide, rechaza entero con «el resultado ha cambiado».
**Versión del ADR**: ADR-0003 2026-11-30; ADR-0002 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: todo comando del jugador nacido de una vista previa lleva huella; si no coincide se rechaza entero.
- Prohibido: aplicar a medias.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [ ] CA-C012-1: GIVEN un evaluador falso (clase y motivo por parte, coste) WHEN se evalúa dos veces el mismo estado THEN la huella es la misma; si cambia una clase, un motivo, el coste o el orden de las partes, cambia.
- [ ] CA-C012-2: GIVEN un comando confirmado con huella y un estado que cambia antes de aplicarse THEN se rechaza entero con el motivo «el resultado ha cambiado» y nada cambia; sin cambio, se aplica.
- [ ] CA-C012-3 (tipo de valor): GIVEN un comando nacido de vista previa con `default(PlanFingerprint)` WHEN se aplica, sea cual sea la evaluación, THEN se rechaza entero y nada cambia: la huella por defecto no es válida y nunca coincide, así un comando sin huella no se aplica por accidente. La confirmación compara con `PlanFingerprint.Matches`, nunca con `==`. Vector dorado de una evaluación fija.
- [ ] Rendimiento: sin asignaciones por huella en régimen estable; se anota el coste.

## Notas de implementación
- Se reutilizan `PlanFingerprint` y `PlanEvaluation.Fingerprint()` de `src/Simulation/Preview/` (geometria-compartida 013); la función y el escritor son los del estado (xxHash64 sobre `ICanonicalWriter`).
- Parte de CA-C012-1 y CA-C012-3 ya la cubre `tests/Simulation.Tests/Geometry/PlanEvaluationTests.cs`, incluido un manejador falso que rechaza. Al empezar se comprueba qué falta de verdad (motivo de rechazo en `Commands/`, vector dorado, asignaciones); no se duplican tests ni código.
- [PREGUNTA: aplicada la recomendada — el motivo de rechazo «el resultado ha cambiado» vive en `src/Simulation/Commands/` como un `ReasonCode` común a todos los dueños; si ya existe, se usa y no se crea archivo.]
- Los evaluadores reales y qué parte entra en la huella (solo la estructural) son de ADR-0016, épica geometria-compartida.

## Fuera de alcance
- Vista previa de herramientas.
- Cambiar `PlanFingerprint` o `PlanEvaluation`.

## Archivos
- src/Simulation/Commands/ (solo lo que falte del motivo de rechazo común)
- tests/Simulation.Tests/Commands/ConfirmationFingerprintTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Commands/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~ConfirmationFingerprintTests"` — 5 fallan y 3 pasan.
- Fallan con `System.NotImplementedException` en `RejectionReasons.get_ResultChanged()`: `ResultChanged_IsAStableIdOutsideTheRangeOfTheOwners`, `PlayerCommand_WhenTheStateChangedSinceThePreview_IsRejectedWholeAsResultChanged` y los tres casos de `PlayerCommand_WithTheDefaultFingerprint_IsRejectedWholeAsResultChanged`.
- Pasan desde el principio porque fijan comportamiento que ya existía (geometria-compartida 013 y comandos 004): `PlayerCommand_WhenTheStateDidNotChange_IsApplied`, `Fingerprint_OfAFixedEvaluation_IsTheGoldenValue` (valor capturado de la implementación) y `Confirming_AComputedFingerprint_DoesNotAllocate`.
**Verde final** (lo rellena /dev-story):

## Preguntas abiertas
- [PREGUNTA: aplicada la recomendada — motivo de rechazo común en `Commands/` (ver «Notas de implementación»).]

## Dependencias
- Depende de: production/stories/comandos/historia-004-resultados-y-rechazos.md; production/stories/bucle-y-hash/historia-001-escritor-canonico-y-hash.md; production/stories/geometria-compartida/historia-013-evaluador-evaluacion-y-huella.md (Hecha)
- Desbloquea: evaluadores de cada dueño

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
