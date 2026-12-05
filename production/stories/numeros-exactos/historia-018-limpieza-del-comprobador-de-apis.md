# Historia 018: Limpieza del comprobador de APIs prohibidas

> **Épica**: numeros-exactos (`production/epics/numeros-exactos.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-numeros-018
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-05

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), determinismo
**Pruebas**: criterios de arquitectura de ADR-0004 y ADR-0005
**Requisitos**: TR-determinismo-001, TR-determinismo-003
**ADR**: ADR-0004 — Cantidades y reales (estado: aprobado); ADR-0005 — Azar por clave (estado: aprobado)
**Resumen del ADR**: la simulación no usa matemáticas, azar, reloj ni hashes no deterministas, y un test lo comprueba.
**Versión del ADR**: ADR-0004 2026-11-30; ADR-0005 2026-11-30
**Ensamblado**: tests
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: el test de arquitectura detecta las APIs prohibidas.
- Prohibido: mezclar el refactor con los casos nuevos en un commit.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [x] TD-004, TD-022, TD-003: el seguimiento de IL sale de `ForbiddenApiScanner.cs`, `AsksTheTextEqualityComparerForAHash` deja `ReceiverTracker` y los tests `*_HasNoForbidden...` duplicados quedan en uno (refactor, con los tests en verde). — `ProductionAssembly_HasNoForbiddenUse` y la batería en verde.
- [x] TD-001: se detecta un `string` guardado en `object` o en un genérico `T` que recibe `GetHashCode`; `ModApi` sin paquetes externos se comprueba con lista de permitidos. — `TextHashedAfterLosingItsStaticType_IsReported`, `HashThatReachesNoText_IsNotReported`, `ModApi_SoloReferenciaEnsambladosPermitidos`, `ReferenciaFueraDeLaLista_SeMarca`.
- [x] TD-021: se detecta el hash de un texto vía `IEqualityComparer<string>` o `IEqualityComparer`, y `GetHashCode()` sobre tuplas o records con textos. — `TextHashThroughComparerInterface_IsReported`, `HashOfATupleOrRecordWithText_IsReported`, `HashThatReachesNoText_IsNotReported`.
- [x] TD-002: el seguimiento de IL tiene test para `switch`, `catch ... when` y más de 255 variables. — `StringHashCode_IsReportedThroughAnyControlFlow`, `WideVariableFixture_HasMoreLocalsThanAByteCanIndex`.

## Notas de implementación
- Origen: triaje de deuda del 2026-12-04. Si exige más de 6 archivos, parar y consultar.

## Fuera de alcance
- Detecciones nuevas fuera de estas entradas.

## Archivos
- tests/Simulation.Tests/Arquitectura/ForbiddenApiScanner.cs
- tests/Simulation.Tests/Arquitectura/ForbiddenIlTracking.cs (nuevo)
- tests/Simulation.Tests/Arquitectura/ForbiddenHashFixtures.cs (nuevo)
- tests/Simulation.Tests/Arquitectura/ForbiddenClockAndRandomTests.cs
- tests/Simulation.Tests/Arquitectura/ForbiddenNumericApiTests.cs
- tests/Simulation.Tests/Arquitectura/ReferenciasProhibidasTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
- TD-001 y TD-021, `dotnet test tests/Simulation.Tests --logger "console;verbosity=minimal"`: 37 con error, 1652 superados.
  - `TextHashedAfterLosingItsStaticType_IsReported` (11 casos), `TextHashThroughComparerInterface_IsReported` (6) y `HashOfATupleOrRecordWithText_IsReported` (15): `Assert.Contains() Failure: Item not found in collection`.
  - `ModApi_SoloReferenciaEnsambladosPermitidos` y `ReferenciaFueraDeLaLista_SeMarca` (4): `System.NotImplementedException`.
- Sin fallo inicial (cubren código que ya funcionaba o son refactor); se comprobó que fallan al romper el comportamiento y se restauró:
  - TD-002, índice de variable ancha leído como un byte: `StringHashCode_IsReportedThroughAnyControlFlow("BeyondByteVariables")` → `Item not found in collection`; `WideVariableFixture_HasMoreLocalsThanAByteCanIndex` → `Filter not matched`.
  - TD-002, sin sembrar la pila de los filtros: el escaneo cae con `ArgumentOutOfRangeException`. Operandos de `switch` mal medidos: cae con `KeyNotFoundException`. En ambos casos fallan los cuatro casos, porque el escaneo recorre el ensamblado entero.
  - TD-003, con `System.Int64` añadido a los tipos prohibidos: fallan los dos casos de `ProductionAssembly_HasNoForbiddenUse` (`Collection was not empty`).
  - TD-004 y TD-022 (refactor): 1644 tests en verde (1646 antes; cuatro tests duplicados pasan a dos casos).
- Falso positivo hallado en la revisión (test `920b907` antes del arreglo `9f5ebfe`): `HashThatReachesNoText_IsNotReported(AllowedHolderHashFixture)` → `Collection was not empty` (`RecordOverItsOwnHash`).

**Verde final** (lo rellena /dev-story):
- `dotnet test tests/Simulation.Tests`: 1689 pasan, 0 fallan. `dotnet build` sin warnings; `dotnet format --verify-no-changes` sin cambios.
- Tests de `Arquitectura` también en Release antes del arreglo de la revisión: 280 pasan.
- Ningún código de `src/` quedó señalado por las detecciones nuevas.

**Decisiones propias** (sesión sin ventana; implementada sin subagente):
- Fixtures nuevos en `ForbiddenHashFixtures.cs` en lugar de `ForbiddenNumericFixtures.cs`, que no se toca; siguen siendo 6 archivos (decisión del usuario, 2026-12-05: se queda).
- Una variable o argumento que alguna vez recibe un texto se trata como texto en todo el método (conservador).
- «Genérico `T`» cubre la variable local `T` y el método o tipo genérico del propio ensamblado que llama a `T.GetHashCode()` y se usa con un texto; se informa en quien pone el texto.
- Por `IEqualityComparer` no genérico solo se informa la llamada con un argumento que lleva texto.
- «Record» es el tipo cuyo `GetHashCode` escribe el compilador; uno escrito a mano no se informa (su cuerpo se escanea aparte).
- Referencias permitidas a `ModApi`: `System.Runtime`, `System.Collections`, `System.Memory` (las que usa hoy).

## Dependencias
- Depende de: production/stories/numeros-exactos/historia-016-test-arquitectura-complex-half-nfloat.md
- Desbloquea: nada

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. — N/A, solo tests.
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. — N/A, nada visible.
- [x] /revisar-codigo aprobado. — APPROVED WITH SUGGESTIONS, sin cambios obligatorios.

## Notas de cierre
**Cerrada**: 2026-12-05 · **Criterios**: 4 de 4 (aplazados: ninguno) · **Veredicto**: COMPLETE WITH NOTES · **Desviaciones**: sin bloqueos; ADVISORY: el commit `feat` `0c18261` incluye una deduplicación mínima (aceptado por el usuario); cerrada sin `/story-readiness` (aceptado) · **Evidencias**: `dotnet build` sin warnings, `dotnet test tests/Simulation.Tests` 1689/1689, `dotnet format --verify-no-changes` sin cambios; soak N/A (solo tests)
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS (en la sesión de desarrollo), sin cambios obligatorios · **Captura revisada por**: N/A
**Sugerencias de la revisión**: quedan como deuda, a anotar por la sesión principal, los huecos de detección: genéricos en dos niveles o de otro ensamblado, comparadores de tuplas o records, delegado del comparador no genérico y texto en un campo `object`. El resto se descarta (usuario, 2026-12-05).

## Decisiones fuera del diseño
- Fixtures nuevos en `ForbiddenHashFixtures.cs` (tests/Simulation.Tests/Arquitectura) · se queda, 2026-12-05
- Una variable o argumento que alguna vez recibe un texto se trata como texto en todo el método (`ForbiddenIlTracking.cs`) · se queda, 2026-12-05
- Alcance de «genérico `T`»: variable local `T` y método o tipo genérico del propio ensamblado; se informa en quien pone el texto (`ForbiddenIlTracking.cs`) · se queda, 2026-12-05
- Por `IEqualityComparer` no genérico solo se informa la llamada con un argumento que lleva texto (comprobador de APIs prohibidas) · se queda, 2026-12-05
- «Record» es el tipo cuyo `GetHashCode` escribe el compilador; uno escrito a mano no se informa (comprobador de APIs prohibidas) · se queda, 2026-12-05
- Referencias permitidas a `ModApi`: `System.Runtime`, `System.Collections`, `System.Memory` (`ReferenciasProhibidasTests.cs`) · se queda, 2026-12-05
