# Historia 013: Contrato del evaluador de planos, evaluación y huella

> **Épica**: geometria-compartida (`production/epics/geometria-compartida.md`)
> **Estado**: En curso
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
- [ ] CA-GEO013-1: GIVEN un evaluador de prueba WHEN lo llaman el manejador y un «lector de captura» falso con el mismo estado THEN misma evaluación y misma huella; la ejecución del comando con otra huella se rechaza entera.
- [ ] CA-GEO013-2: cambiar clase, código de motivo, orden de partes o coste necesario cambia la huella; cambiar un número de un motivo o una nota, no.
- [ ] CA-GEO013-3: `default(Fingerprint)` no es una huella válida y nunca coincide (confirmado por el usuario, 2026-12-05); un código de motivo vacío lanza `ArgumentException`.
- [ ] CA-GEO013-4: el test de arquitectura falla si un evaluador recibe algo que no sea interfaz de lectura; el hash del estado no cambia al evaluar.
- [ ] Determinismo: mismo plano y lecturas, misma huella.
- [ ] Rendimiento: sin presupuesto aquí (consulta < 100 ms se mide en la herramienta).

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
- tests/Simulation.Tests/Geometria/PlanEvaluationTests.cs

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

## Dependencias
- Depende de: épicas comandos (huella de confirmación) y bucle-y-hash (función y escritor del hash); production/stories/geometria-compartida/historia-003-trazos-rectas-y-arcos.md
- Condición previa (permiso del usuario): crear `src/Simulation/Preview/`.
- Desbloquea: historia 015; evaluadores de cada dueño

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
