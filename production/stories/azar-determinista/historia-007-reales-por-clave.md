# Historia 007: Tiradas reales por clave

> **Épica**: azar-determinista (`production/epics/azar-determinista.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/dev-azar-007
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-04

## Contexto
**Especificación**: `docs/10-sistemas/colonos/ocio/especificacion.md` (estado: aprobado), F3; `docs/10-sistemas/colonos/atributos-y-habilidades/especificacion.md` (estado: aprobado), F3 y F8 (normales)
**Pruebas**: criterios de ADR-0005 y ADR-0004 D8
**Requisitos**: TR-determinismo-002
**ADR**: ADR-0005 — Azar determinista por clave (estado: aprobado); ADR-0004 D8 (estado: aprobado)
**Resumen del ADR**: `Unit`, normal y Weibull por clave aplican las distribuciones de ADR-0004 a los 64 bits de `KeyedRandom`; una probabilidad calculada en ejecución se compara con `Unit(key) < p`.
**Versión del ADR**: ADR-0005 2026-11-30; ADR-0004 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: reales sobre `DetMath`; cambiar un bit de una distribución sube `DetMath.Version`.
- Prohibido: convertir a real una probabilidad de datos para compararla.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [x] CA-AZ007-1: GIVEN una tabla dorada de (semilla, clave, índice) → `Unit`, normal estándar y Weibull THEN coincide bit a bit. — `KeyedDraws_GoldenTable_MatchBitForBit`
- [x] CA-AZ007-2: GIVEN una clave e índice THEN cada tirada real es la distribución aplicada a `Bits(key, index)` y consume un solo índice. — `Unit_…`, `StandardNormal_…` y `Weibull_IsTheDistributionOfTheBitsOfTheSameKeyAndIndex`, `RealDraws_WithoutIndex_AreTheFirstRoll`
- [x] CA-AZ007-3: GIVEN p = 0 y p = 1 THEN `Unit(key) < p` es siempre falso y siempre verdadero; p fuera de [0, 1] o `NaN` THEN excepción. — `UnitBelow_ProbabilityZero_IsNeverTrue`, `UnitBelow_ProbabilityOne_IsAlwaysTrue`, `UnitBelow_AroundTheRollOfTheSameKeyAndIndex_IsStrictlyBelow`, `UnitBelow_ProbabilityOutsideZeroToOne_Throws`
- [x] Determinismo: mismos bits desde varios hilos. — `RealDraws_FromSeveralThreads_GiveTheSameBits`
- [x] Rendimiento: sin impacto esperado — se anota el coste medido. — «Evidencias → Coste medido»

## Notas de implementación
- Métodos de extensión o fachada sobre `KeyedRandom`; ninguna distribución se reimplementa.

## Fuera de alcance
- F3 de ocio y F3/F8 de atributos como reglas.

## Archivos
- src/Simulation/Randomness/KeyedDistributions.cs
- tests/Simulation.Tests/Randomness/KeyedDistributionsTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Randomness/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): con las cuatro firmas vacías en `KeyedDistributions`,
`dotnet test tests/Simulation.Tests --filter KeyedDistributionsTests --logger "console;verbosity=minimal"`
```
Con error! - Con error:    25, Superado:     0, Omitido:     0, Total:    25
KeyedDistributionsTests.Unit_IsTheDistributionOfTheBitsOfTheSameKeyAndIndex [FAIL]
  Assert.All() Failure: 1000 out of 1000 items in the collection did not pass.
       Error: The method or operation is not implemented.
```
Los 25 casos (tabla dorada, composición con `Bits`, índice por defecto, dominio de Weibull, p = 0, p = 1, frontera estricta, p fuera de [0, 1] y varios hilos) caen por la firma sin implementar.

Valores dorados: se obtuvieron antes de escribir el código de la historia aplicando `Distributions` (historia 009) a los bits de la tabla dorada de `KeyedRandom`. Una comprobación aparte en Python (`statistics.NormalDist.inv_cdf` y `math`) da el mismo `Unit` en las 8 filas y la misma normal y Weibull salvo 1 ulp en una fila.
**Verde final** (lo rellena /dev-story): `dotnet build` (0 advertencias, 0 errores), `dotnet format --verify-no-changes` sin cambios y `dotnet test tests/Simulation.Tests --logger "console;verbosity=minimal"` → 1079 pasan, 0 fallan.

**Coste medido** (Release, un hilo, 2.000.000 de llamadas por caso, rondas 2.ª y 3.ª; con test temporal no versionado, medida orientativa): `Bits` 18 ns; `Unit` 13–23 ns; `UnitBelow` 13–14 ns; normal 26–65 ns; Weibull 63 ns. 4.000.000 de tiradas (Weibull y normal) asignan 64 B en total: nada por llamada.

## Desviaciones
- **Soak aplazado** hasta que exista SimCli (decisión del usuario): desviación aceptada.
- **CA-09 de `tiempo/pruebas.md`**, citado en «Contexto», trata del contador de días naturales y no de las tiradas reales: ningún test de esta historia lo cubre. La especificación no se toca.
- **Manifiesto:** la historia estaba en 2026-12-03c y se actualiza a 2026-12-04c; sus reglas de capa no cambian.
- **`/story-readiness`** no consta como ejecutada.
- **Sin subagentes:** implementada en la propia sesión `dev-azar-007` con los pasos de `/dev-story` (`.claude/rules/sesiones.md`, ahorro de tokens). Sin refactor: no hizo falta.

## Decisiones propias
- Fachada: métodos de extensión sobre `KeyedRandom` en `KeyedDistributions` (`Unit`, `StandardNormal`, `Weibull`, `UnitBelow`).
- La comparación `Unit(key) < p` se llama `UnitBelow` y no es una sobrecarga de `Chance`: así una fracción entera incompleta no se convierte sola a `double`.
- `UnitBelow` valida p ∈ [0, 1] con `ArgumentOutOfRangeException`; −0,0 cuenta como 0.
- El dominio de escala y forma de Weibull lo valida solo `Distributions`.
- Orden de parámetros de `Weibull`: clave, escala, forma e índice (opcional, 0).
- El punto en un anillo por clave no se expone: los criterios no lo piden.

## Dependencias
- Depende de: production/stories/azar-determinista/historia-002-azar-por-clave.md; production/stories/numeros-exactos/historia-009-distribuciones.md
- Desbloquea: Ninguna en estas tres épicas

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. — no ejecutado (no existe SimCli); desviación aceptada por el usuario
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. — N/A, no cambia lo visible
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-04 · **Veredicto**: COMPLETE WITH NOTES · **Criterios**: 5 de 5 (aplazados: ninguno) · **Desviaciones**: soak no ejecutado porque no existe SimCli (aceptada por el usuario); ADVISORY: `/story-readiness` no consta como ejecutada · **Evidencias**: `tests/Simulation.Tests/Randomness/KeyedDistributionsTests.cs`; al cerrar, tras `git merge main`: build con 0 advertencias, 1120 tests en verde, `dotnet format --verify-no-changes` sin cambios; test (`6812b43`) antes que implementación (`b1cd04a`); sin soak
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS, sin cambios obligatorios (ejecutada en la sesión de desarrollo); las 4 sugerencias quedan como TD-043 a TD-046 · **Captura revisada por**: N/A
- **Línea «Pruebas»**: citaba CA-09 de `tiempo/pruebas.md`, que no trata de tiradas reales; sustituida al cerrar por «criterios de ADR-0005 y ADR-0004 D8» (decisión del usuario). La especificación no se ha tocado.
- **Pendiente para ocio**: el punto en un anillo por clave (ocio F3) necesitará historia cuando se implemente ocio.

## Decisiones fuera del diseño
- Fachada de métodos de extensión sobre `KeyedRandom`: `Unit`, `StandardNormal`, `Weibull`, `UnitBelow` (`KeyedDistributions.cs`) · se queda, 2026-12-04
- La comparación `Unit(key) < p` se llama `UnitBelow` y no es una sobrecarga de `Chance` (`KeyedDistributions.cs`) · se queda, 2026-12-04
- `UnitBelow` lanza `ArgumentOutOfRangeException` con p fuera de [0, 1] o `NaN`; −0,0 cuenta como 0 (`KeyedDistributions.cs`) · se queda, 2026-12-04
- El dominio de escala y forma de Weibull lo valida solo `Distributions` (`KeyedDistributions.cs`) · se queda, 2026-12-04
- Orden de parámetros de `Weibull`: clave, escala, forma e índice opcional, 0 (`KeyedDistributions.cs`) · se queda, 2026-12-04
- El punto en un anillo por clave no se expone (`KeyedDistributions.cs`) · se queda, 2026-12-04
