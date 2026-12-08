# Historia 013: Contrato del evaluador de planos, evaluación y huella

> **Épica**: geometria-compartida (`production/epics/geometria-compartida.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/dev-geometria-013
> **Versión del manifiesto**: 2026-12-07f
> **Última actualización**: 2026-12-08

## Contexto
**Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (estado: aprobado), regla 4 (vista previa y confirmación)
**Pruebas**: criterios de ADR-0016 (validación 1 con lectores de prueba, y 6)
**Requisitos**: TR-trazado-010, TR-trazado-001
**ADR**: ADR-0016 — Geometría compartida (estado: aprobado), D7, D8; ADR-0003 (D7, aprobado); ADR-0002 (D11)
**Resumen del ADR**: un evaluador puro por dueño que solo recibe interfaces de lectura, usado por el manejador y la vista previa; la huella es el hash de 64 bits de la parte estructural en forma canónica.
**Versión del ADR**: 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: evaluador puro solo con lectores; huella solo estructural; comando de vista previa con huella.
- Prohibido: números internos de un motivo o notas de agua y existencias en la huella.
- Límite: —

## Criterios de aceptación
- [x] CA-GEO013-1: GIVEN un evaluador de prueba WHEN lo llaman el manejador y un «lector de captura» falso con el mismo estado THEN misma evaluación y misma huella; la ejecución del comando con otra huella se rechaza entera. — `Evaluate_OnTheStateAndOnACaptureOfIt_…`, `Handler_…`
- [x] CA-GEO013-2: cambiar clase, código de motivo, orden de partes o coste necesario cambia la huella; cambiar un número de un motivo o una nota, no. — `Fingerprint_ChangesWithTheStructuralPart`, `Fingerprint_IgnoresWhatIsNotStructural`, `Fingerprint_IsTheHashOfTheCanonicalForm`
- [x] CA-GEO013-3: `default(Fingerprint)` no es una huella válida y nunca coincide (confirmado por el usuario, 2026-12-05); un código de motivo vacío lanza `ArgumentException`. — `DefaultFingerprint_IsNotValidAndNeverMatches`, `FingerprintOfValueZero_…`, `EmptyReasonCode_Throws`
- [x] CA-GEO013-4: el test de arquitectura falla si un evaluador recibe algo que no sea interfaz de lectura; el hash del estado no cambia al evaluar. — `SimulationEvaluators_ReceiveOnlyReadingInterfaces`, `EvaluatorThatReceivesOrKeepsAnythingElse_IsReported`, `Evaluate_DoesNotChangeTheHashOfTheState`
- [x] Determinismo: mismo plano y lecturas, misma huella. — `Fingerprint_OfTheSamePlanAndReadings_IsTheSame`
- [x] Rendimiento: sin presupuesto aquí (consulta < 100 ms se mide en la herramienta). — no aplica

## Notas de implementación
- `IPlanEvaluator<TPlan>`, `PlanEvaluation` de ADR-0016 «Interfaces»; `IWorldReaders` queda como interfaz que cada dueño amplía; `WorldCapture` es la historia 015.
- Los planos propios no aplicados llegan en la petición (D8).

## Decidido (2026-12-08)
Decisión del usuario (opción A):
- Hay **un solo tipo de huella**, `Preview/PlanFingerprint`, en `src/Simulation/Preview/`. No se crea `Commands/PreviewFootprint`.
- La huella por defecto (`default(PlanFingerprint)`) **no es válida y nunca coincide**: un comando sin huella no se aplica por accidente (CA-GEO013-3 vale tal cual).
- El rechazo del comando por huella no coincidente se prueba aquí con un manejador falso en los tests, con lo que ya existe en `Commands/`. Comandos 012 se reescribe después (cambia CA-C012-3).

## Desviaciones
- Se hizo **sin la historia comandos 012 hecha**, por decisión del usuario (2026-12-08).
- `/soak-test` aplazado: no existe SimCli.
- Tests en `tests/Simulation.Tests/Geometry/`, no en `Geometria/` (código en inglés).

## Fuera de alcance
- Evaluadores concretos y `IPreviewExecutor`.

## Archivos
- src/Simulation/Preview/IPlanEvaluator.cs
- src/Simulation/Preview/PlanEvaluation.cs
- src/Simulation/Preview/PlanFingerprint.cs
- src/Simulation/Preview/IWorldReaders.cs
- tests/Simulation.Tests/Geometry/PlanEvaluationTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde; `/soak-test` si cambia la simulación.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test TheGrass.sln --filter "FullyQualifiedName~PlanEvaluationTests"` con solo las firmas:
```
Con error! - Con error: 28, Superado: 8, Omitido: 0, Total: 36 - TheGrass.Simulation.Tests.dll
System.NotImplementedException : The method or operation is not implemented.
  at TheGrass.Simulation.Preview.PlanReason..ctor(String code, Int32[] parameters)
  at TheGrass.Simulation.Preview.PlanEvaluation.AddPart(PlanPartClass partClass, PlanReason[] reasons)
```
Los 8 que pasan son los de arquitectura (CA-GEO013-4 y operaciones exactas): la regla está en el propio test, se prueba contra sus fixtures y en `Simulation` todavía no hay ningún evaluador.
**Verde final** (lo rellena /dev-story):
`dotnet build` 0 avisos · `dotnet format --verify-no-changes` correcto · `dotnet test TheGrass.sln`: 3461 pasan, 0 fallan.

## Decisiones fuera del diseño
Las siete se quedan. Decidido (2026-12-08).
1. La comparación que confirma un plano es `PlanFingerprint.Matches`; la igualdad de .NET (`==`) sigue siendo reflexiva, así que `default == default` es cierto aunque `Matches` sea falso.
2. Una parte admite varios motivos; en la huella van ordenados por código, para que no cuente el orden en que el evaluador comprueba sus reglas.
3. El código de motivo es un ID de texto (vacío o en blanco lanza), distinto de `Commands.ReasonCode` (entero), que es el motivo de rechazo de un comando.
4. El coste son pares (ID de texto, `long` en la unidad base), con el trabajo como un ítem más; se suman por ítem, se ordenan por ID, un 0 no deja rastro y un negativo lanza.
5. Las notas de hoy son de la evaluación entera, no de una parte.
6. `IWorldReaders` nace vacía y cada dueño le añade miembros. El evaluador falso de los tests no puede hacerlo y usa una interfaz derivada con una conversión.
7. Test de arquitectura estricto: un evaluador solo recibe y guarda `IWorldReaders` o interfaces `I…Reader(s)` sin `set` ni eventos (los parámetros de `data/` también llegan por una); sus campos estáticos son constantes o de solo lectura.

## Dependencias
- Depende de: épicas comandos (huella de confirmación) y bucle-y-hash (función y escritor del hash); production/stories/geometria-compartida/historia-003-trazos-rectas-y-arcos.md
- Condición previa (permiso del usuario): crear `src/Simulation/Preview/`.
- Desbloquea: historia 015; evaluadores de cada dueño

## Revisión de código
Fecha: 2026-12-08 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `src/Simulation/Preview/*` (4), `PlanEvaluationTests.cs` · Hecha por la misma sesión que implementó (sin subagentes).
1. El test de arquitectura reconoce una interfaz de lectura por el nombre, los `set` y los eventos: no ve métodos que mutan, lo que devuelven sus miembros ni un evaluador que convierta `world` a una clase concreta — Consecuencia: un evaluador podría escribir en el estado desde la vista previa sin que falle ningún test — Propuesta: deuda (disparador: primer evaluador concreto o primer miembro de `IWorldReaders`)
2. `AddCost` busca por texto en un `SortedDictionary` en cada llamada — Consecuencia: coste de más en planos de miles de partes, sin medir — Propuesta: deuda (disparador: medición de la consulta < 100 ms)
3. La forma canónica de la huella no tiene versión y el registro de órdenes la guardará — Consecuencia: si cambia la codificación, una repetición antigua rechaza sus planos — Propuesta: deuda (disparador: historia del registro y repetición de órdenes)

Decidido (2026-12-08): las tres quedan como deuda, TD-204, TD-205 y TD-206.

## Primer intento de cierre (2026-12-08): BLOCKED, superado en el segundo
Tras `git merge main`: build 0 avisos y formato correcto; `Presentation.Tests` 571 pasan y 2 omitidos; `Simulation.Tests` 3514 pasan y **1 falla**: `CommandQueueAllocationTests.EmitAndApply_InTheSteadyState_AllocatesNothing` (esperado 0 bytes, medidos 8160).

| Ejecución de `Simulation.Tests` | Resultado |
|---|---|
| Suite completa (3 veces) | falla las 3 |
| Sin `PlanEvaluationTests` (2 veces) | 3479 de 3479 las 2 |
| Solo ese test | pasa |
| Tests de comandos y `PlanEvaluationTests` | 178 de 178 |
| Suite completa con `DOTNET_TieredCompilation=0` (1 vez) | 3515 de 3515 |

Inferencia, sin confirmar: la medida de asignaciones del test es sensible a la compilación por niveles del runtime, y los tests de esta historia cambian cuándo ocurre. El código de la 013 no toca `Commands/`.

Con el test resuelto, el resto del cierre está comprobado: criterios cubiertos, test antes que implementación, alcance (4 archivos sin contar tests), revisión APPROVED WITH SUGGESTIONS y soak aplazado (no existe SimCli).

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. — Aplazado: no existe SimCli.
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. — No aplica: nada visible.
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-08 · **Veredicto**: COMPLETE WITH NOTES · **Criterios**: todos (el de rendimiento no aplica) · **Desviaciones**: hecha sin comandos 012 y soak aplazado, aceptadas por el usuario.
**Evidencias**: tras `git merge main` (geometría 010 y `AllocationProbe`), `dotnet build` 0 avisos, `dotnet format --verify-no-changes` correcto y `dotnet test TheGrass.sln` 3 veces seguidas en verde: 3673 de `Simulation.Tests` y 571 de `Presentation.Tests` (2 omitidos: TD-135 y TD-200) en cada una.
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS (TD-204, TD-205, TD-206) · **Captura**: N/A
**Decisiones fuera del diseño**: las siete de su sección, se quedan (2026-12-08).
**Propuesta pendiente**: reescribir comandos 012 (CA-C012-3) para que use `Preview/PlanFingerprint` y no cree `Commands/PreviewFootprint`. — Hecha el 2026-12-08 (admin).
