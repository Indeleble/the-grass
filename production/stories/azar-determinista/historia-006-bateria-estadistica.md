# Historia 006: Batería estadística con claves secuenciales

> **Épica**: azar-determinista (`production/epics/azar-determinista.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/dev-azar-006
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-04

## Contexto
**Especificación**: `docs/10-sistemas/mundo/clima/especificacion.md` (estado: aprobado), regla 3 (el año n depende solo de la semilla y de n); criterios de ADR-0005 («Criterios de validación» 7)
**Pruebas**: criterio de validación 7 de ADR-0005
**Requisitos**: TR-determinismo-002
**ADR**: ADR-0005 — Azar determinista por clave (estado: aprobado)
**Resumen del ADR**: la calidad con claves regulares (entidades, días e índices consecutivos) se comprueba con una batería propia, con tolerancias en el test.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Simulation (solo tests)
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: azar por clave sin estado.
- Prohibido: `System.Random` en los tests como fuente de las claves.
- Prohibido (manifiesto 2026-12-04c): en `Simulation`, azar, relojes y hash por proceso del sistema. No afecta a esta historia, que no toca `src/`.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [x] CA-AZ006-1: GIVEN 10⁶ tiradas con entidades consecutivas, y lo mismo con días e índices THEN la uniformidad (ji cuadrado por intervalos) está dentro de la tolerancia del test. — `Uniformity_ConsecutiveKeys_IsWithinTolerance` (3 ejes), `Uniformity_EveryRollInOneInterval_GivesTheLargestChiSquare`
- [x] CA-AZ006-2: GIVEN pares de claves vecinas (entidad, día, índice) THEN la correlación está dentro de la tolerancia del test. — `NeighborCorrelation_ConsecutiveKeys_IsWithinTolerance` (3 ejes), `NeighborCorrelation_OppositeNeighbors_IsRejected`
- [x] CA-AZ006-3: GIVEN una fuente defectuosa de prueba (devuelve la propia clave) THEN la batería la rechaza. — `Run_SourceThatReturnsTheKey_FailsEveryCheck`
- [x] Determinismo: semilla fija; el resultado de la batería es el mismo en cada ejecución. — `Run_SameSeedTwice_GivesTheSameResult`
- [x] Rendimiento: la batería tarda menos de 30 s (valor técnico del test). — `Run_WholeBattery_FitsTheTimeBudget`

## Notas de implementación
- Tolerancias como constantes técnicas del test, con comentario.
- El rojo inicial del TDD es CA-AZ006-3 sin la batería.

## Fuera de alcance
- Coste de la dispersión de vegetación (su épica).

## Archivos
- tests/Simulation.Tests/Randomness/StatisticalBattery.cs
- tests/Simulation.Tests/Randomness/KeyedRandomStatisticsTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Randomness/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~KeyedRandomStatisticsTests" --logger "console;verbosity=minimal"` (batería solo con firmas):
```
Con error ...KeyedRandomStatisticsTests.Run_SourceThatReturnsTheKey_FailsEveryCheck [FAIL]   (CA-AZ006-3)
   System.NotImplementedException : The method or operation is not implemented.
     at ...StatisticalBattery.Run(RollSource source)
Con error! - Con error:    11, Superado:     0, Omitido:     0, Total:    11
```
Los 11 tests fallan por la misma razón (`Uniformity`, `NeighborCorrelation` o `Run` sin implementar).
**Verde final** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --logger "console;verbosity=minimal"` → 1154 pasan, 0 fallan. `dotnet build`: 0 advertencias. `dotnet format --verify-no-changes`: sin cambios. La batería entera (`Run`) tarda menos de 1 s. `KeyedRandom` la supera con las tolerancias fijadas antes de la primera ejecución.

## Desviaciones
- Sin `/soak-test`: no cambia la simulación (solo tests) y SimCli aún no existe.
- Implementada por la propia sesión, sin subagente (regla de ahorro de tokens de `.claude/rules/sesiones.md`).
- `/story-readiness` no consta ejecutada.
- La línea «Pruebas» citaba `tiempo/pruebas.md`, CA-01, que no trata de esta batería (CA-01 es la duración del día de juego); al cerrar se sustituye por el criterio de validación 7 de ADR-0005. No se toca la especificación.
- Versión del manifiesto actualizada de 2026-12-03c a 2026-12-04c.

## Dependencias
- Depende de: production/stories/azar-determinista/historia-002-azar-por-clave.md
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. — N/A: no cambia la simulación.
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. — N/A: nada visible.
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-04 · **Criterios**: 5 de 5 (aplazados: ninguno) · **Veredicto**: COMPLETE WITH NOTES
**Verificación al cierre** (tras `git merge main`): `dotnet build` 0 advertencias; `dotnet test tests/Simulation.Tests` 1208 pasan, 0 fallan; `dotnet format --verify-no-changes` sin cambios; test (09b503f) antes que implementación (db66dc3).
**Desviaciones**:
- Sin `/soak-test`: no cambia la simulación y SimCli aún no existe (aceptada por el usuario).
- `Run_WholeBattery_FitsTheTimeBudget` mide tiempo real: excepción anotada a `.claude/rules/tests.md` («sin dependencias de tiempo real»), porque lo exige el criterio de rendimiento y el margen es de más de 30 veces. Decisión del usuario, 2026-12-04; no va a deuda.
- Línea «Pruebas» corregida: criterio de validación 7 de ADR-0005 en lugar de `tiempo/pruebas.md`, CA-01. La especificación no se toca.
- Implementada sin subagente y `/story-readiness` no consta ejecutada.
**Evidencias**: `tests/Simulation.Tests/Randomness/KeyedRandomStatisticsTests.cs` y `StatisticalBattery.cs`; fallo inicial y verde final en «Evidencias». Soak y captura: N/A.
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS, sin cambios obligatorios; sugerencias 2-6 anotadas como TD-056 a TD-060 · **Captura revisada por**: N/A

## Decisiones fuera del diseño
- Tolerancias: ji cuadrado máximo 347,7 (255 grados de libertad, cola superior 1e-4) y correlación absoluta máxima 0,004 (`StatisticalBattery.cs`) · se queda, 2026-12-04
- Uniformidad en 256 intervalos por los 8 bits altos, con 10⁶ tiradas por eje (`StatisticalBattery.cs`) · se queda, 2026-12-04
- Correlación de Pearson de desfase 1 por eje (entidad, día, índice), desde la clave base entidad 1, día 1, índice 0 (`StatisticalBattery.cs`) · se queda, 2026-12-04
- Semilla fija «the-grass» y propósito «prueba.bateria» (`KeyedRandomStatisticsTests.cs`) · se queda, 2026-12-04
