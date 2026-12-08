# Historia 012: Huella de confirmación

> **Épica**: comandos (`production/epics/comandos.md`)
> **Estado**: Hecha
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
- [x] CA-C012-1: GIVEN un evaluador falso (clase y motivo por parte, coste) WHEN se evalúa dos veces el mismo estado THEN la huella es la misma; si cambia una clase, un motivo, el coste o el orden de las partes, cambia. — `PlanEvaluationTests` (013): `Fingerprint_OfTheSamePlanAndReadings_IsTheSame`, `Fingerprint_ChangesWithTheStructuralPart`
- [x] CA-C012-2: GIVEN un comando confirmado con huella y un estado que cambia antes de aplicarse THEN se rechaza entero con el motivo «el resultado ha cambiado» y nada cambia; sin cambio, se aplica. — `PlayerCommand_WhenTheStateChangedSinceThePreview_…`, `PlayerCommand_WhenTheStateDidNotChange_IsApplied`, `ResultChanged_IsAStableIdOutsideTheRangeOfTheOwners`
- [x] CA-C012-3 (tipo de valor): GIVEN un comando nacido de vista previa con `default(PlanFingerprint)` WHEN se aplica, sea cual sea la evaluación, THEN se rechaza entero y nada cambia: la huella por defecto no es válida y nunca coincide, así un comando sin huella no se aplica por accidente. La confirmación compara con `PlanFingerprint.Matches`, nunca con `==`. Vector dorado de una evaluación fija. — `PlayerCommand_WithTheDefaultFingerprint_…`, `Fingerprint_OfAFixedEvaluation_IsTheGoldenValue`
- [x] Rendimiento: cero asignaciones **al comparar** huellas; se anota el coste del cálculo. — `Confirming_AComputedFingerprint_DoesNotAllocate`; coste en «Desviaciones».
  - Nota 2026-12-08 (decisión del usuario, opción b): sustituye a «sin asignaciones por huella en régimen estable». El cálculo con `PlanEvaluation.Fingerprint()` asigna memoria; se hace en vistas previas y confirmaciones, no en cada paso. Queda como TD-229, junto a TD-205.

## Notas de implementación
- Se reutilizan `PlanFingerprint` y `PlanEvaluation.Fingerprint()` de `src/Simulation/Preview/` (geometria-compartida 013); la función y el escritor son los del estado (xxHash64 sobre `ICanonicalWriter`).
- Parte de CA-C012-1 y CA-C012-3 ya la cubre `tests/Simulation.Tests/Geometry/PlanEvaluationTests.cs`, incluido un manejador falso que rechaza. Al empezar se comprueba qué falta de verdad (motivo de rechazo en `Commands/`, vector dorado, asignaciones); no se duplican tests ni código.
- Decidido (2026-12-08): el motivo de rechazo «el resultado ha cambiado» vive en `src/Simulation/Commands/` como un `ReasonCode` común a todos los dueños (`RejectionReasons.ResultChanged`).
- Los evaluadores reales y qué parte entra en la huella (solo la estructural) son de ADR-0016, épica geometria-compartida.

## Fuera de alcance
- Vista previa de herramientas.
- Cambiar `PlanFingerprint` o `PlanEvaluation`.

## Archivos
- src/Simulation/Commands/RejectionReasons.cs (nuevo)
- tests/Simulation.Tests/Commands/ConfirmationFingerprintTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Commands/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~ConfirmationFingerprintTests"` — 5 fallan y 3 pasan.
- Fallan con `System.NotImplementedException` en `RejectionReasons.get_ResultChanged()`: `ResultChanged_IsAStableIdOutsideTheRangeOfTheOwners`, `PlayerCommand_WhenTheStateChangedSinceThePreview_IsRejectedWholeAsResultChanged` y los tres casos de `PlayerCommand_WithTheDefaultFingerprint_IsRejectedWholeAsResultChanged`.
- Pasan desde el principio porque fijan comportamiento que ya existía (geometria-compartida 013 y comandos 004): `PlayerCommand_WhenTheStateDidNotChange_IsApplied`, `Fingerprint_OfAFixedEvaluation_IsTheGoldenValue` (valor capturado de la implementación) y `Confirming_AComputedFingerprint_DoesNotAllocate`.
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` — 3687 (Simulation) y 598 (Presentation) pasan, 0 fallan; `dotnet build` sin warnings; `dotnet format --verify-no-changes` limpio.

## Desviaciones
- **El cálculo de la huella asigna memoria** (admitido por el criterio cambiado el 2026-12-08). `PlanEvaluation.Fingerprint()` crea un `CanonicalWriter` y ordena los motivos con LINQ. Medido en Release, un motivo por parte y un coste (medición temporal, no queda en los tests): 1 parte, 760 B y 1,2 µs; 100 partes, 39 264 B y 116 µs; 1000 partes, 417 600 B y 485 µs. Corregirlo exige cambiar `src/Simulation/Preview/PlanEvaluation.cs`, que está fuera de alcance y sin reclamar.
- Soak aplazado: no existe SimCli (respuesta del usuario).
- `/story-readiness` no consta ejecutado. La versión del manifiesto se actualizó de 2026-12-03c a 2026-12-08a; la regla que cita la historia no cambia.
- Sin subagente implementador (indicación del prompt): lo hizo la propia sesión.

## Preguntas abiertas
Ninguna. Decidido (2026-12-08): las de diseño están en «Decisiones fuera del diseño» y la de rendimiento se resolvió con la opción (b).

## Revisión de código
Fecha: 2026-12-08 · Veredicto: APPROVED WITH SUGGESTIONS (los dos archivos) · Archivos: RejectionReasons.cs, ConfirmationFingerprintTests.cs
1. `PlanEvaluation.Fingerprint()` asigna (cifras en «Desviaciones») — Consecuencia: basura en cada vista previa y en cada confirmación de un plano grande — Propuesta: deuda (disparador: la medición de la consulta < 100 ms, junto a TD-205)
2. `FakeRoadHandler` de `PlanEvaluationTests` declara su propio «el resultado ha cambiado» como `ReasonCode(1)` — Consecuencia: un dueño que lo copie dará un motivo que la presentación no reconoce — Propuesta: deuda (disparador: la próxima historia que toque ese archivo)
3. Nada obliga a un dueño a usar `RejectionReasons.ResultChanged`, a comparar con `Matches` ni a declarar motivos positivos — Consecuencia: un dueño real podría aplicar un comando sin huella o chocar con un motivo común — Propuesta: deuda (disparador: el primer manejador real con vista previa)
4. `Confirming_AComputedFingerprint_DoesNotAllocate` solo cubre `Matches` sobre un valor — Consecuencia: ninguna, pero no demuestra el criterio de rendimiento — Propuesta: descartar

## Dependencias
- Depende de: production/stories/comandos/historia-004-resultados-y-rechazos.md; production/stories/bucle-y-hash/historia-001-escritor-canonico-y-hash.md; production/stories/geometria-compartida/historia-013-evaluador-evaluacion-y-huella.md (Hecha)
- Desbloquea: evaluadores de cada dueño

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. — Aplazado: no existe SimCli.
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. — N/A, no cambia lo visible.
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-08 (COMPLETE WITH NOTES) · **Criterios**: 4 de 4 (aplazados: ninguno) · **Desviaciones**: soak aplazado porque no existe SimCli; criterio de rendimiento cambiado por el usuario; 3 tests pasaban desde el principio porque fijan comportamiento que ya existía; el valor del vector dorado se capturó de la implementación actual, así que detecta cambios pero no valida el valor por una fuente independiente · **Evidencias**: `ConfirmationFingerprintTests` y `PlanEvaluationTests`; tras `git merge main`, build sin warnings, formato limpio y `dotnet test TheGrass.sln` en tres pasadas con 3701 (Simulation) y 598 (Presentation) en verde
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS (1 a 3 → TD-229 a TD-231; 4 descartada: la comparación es ahora el criterio) · **Captura revisada por**: N/A

## Decisiones fuera del diseño
- El motivo común `RejectionReasons.ResultChanged` vive en `Commands/` (`src/Simulation/Commands/RejectionReasons.cs`) · se queda, 2026-12-08
- Es `ReasonCode(-1)`: los motivos comunes son negativos y los de cada dueño, positivos (mismo archivo) · se queda, 2026-12-08
- Solo se aporta el motivo, sin función común de comparación hasta que haya un manejador real · se queda, 2026-12-08
