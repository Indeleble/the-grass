# Historia 003: Tiradas enteras exactas: `Below` y `Chance`

> **Épica**: azar-determinista (`production/epics/azar-determinista.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/dev-azar-003
> **Versión del manifiesto**: 2026-12-04b
> **Última actualización**: 2026-12-04

## Contexto
**Especificación**: `docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md` (estado: aprobado), sección «Pendiente de arquitectura» (comparaciones exactas con 1/365,25); criterios de ADR-0005 («Criterios de validación» 6)
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-35b (comparación exacta)
**Requisitos**: TR-determinismo-002
**ADR**: ADR-0005 — Azar determinista por clave (estado: aprobado); ADR-0004 D4 y D8 (estado: aprobado)
**Resumen del ADR**: `Below(n)` por multiplicación alta y `Chance(num, den)` comparando en enteros de 128 bits, sin pasar por reales.
**Versión del ADR**: ADR-0005 2026-11-30; ADR-0004 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: probabilidades de datos con `Chance` en enteros; azar por clave sin estado con `KeyedRandom` inyectado, nunca estático; `KeyedRandom` vive en `Simulation`.
- Prohibido: convertir a real para comparar; la misma clave e índice para dos decisiones; un generador con estado, `System.Random`, `Random.Shared`, `DateTime`, `Guid.NewGuid`, `Environment.TickCount` o `string.GetHashCode`; `float` o `MathF`.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [x] CA-AZ003-1: GIVEN `bound` 1, 2 y `ulong.MaxValue` THEN `Below` da siempre un valor menor que `bound` y es la parte alta del producto bits × bound (comprobada con vectores); GIVEN `bound` 0 THEN excepción. — `Reduce_IsTheHighHalfOfTheProduct`, `Below_IsTheReducedBitsOfTheSameKeyAndIndex`, `Below_ZeroBound_Throws`
- [x] CA-AZ003-2: GIVEN `Chance(0, d)` THEN siempre falso; `Chance(d, d)` THEN siempre verdadero; denominador 0 o numerador mayor que el denominador THEN excepción. — `Chance_ZeroNumerator_IsNeverTrue`, `Chance_NumeratorEqualToDenominator_IsAlwaysTrue`, `Chance_InvalidFraction_Throws`
- [x] CA-AZ003-3: GIVEN la probabilidad 4/1461 (1/365,25) y bits a un lado y otro de la frontera exacta THEN el resultado es el de la comparación en 128 bits. — `Succeeds_AroundOneIn365Point25_ComparesExactly`, `DeathBoundary_IsTheExactFrontierIn128Bits`, `Chance_IsTheExactComparisonOfTheSameKeyAndIndex`
- [x] Determinismo: mismos clave e índice, mismo resultado. — `BelowAndChance_SameKeyAndIndex_GiveTheSameResult`
- [x] Rendimiento: sin impacto esperado — una multiplicación de 128 bits. — por inspección de `KeyedRandom.Reduce`

## Notas de implementación
- `UInt128` o `Math.BigMul`; reducción sin rechazo.
- Los bordes de `Below` y `Chance` se prueban con una función interna que toma los bits, para no depender de buscar claves.

## Fuera de alcance
- Historia 004: elección ponderada y rechazo.

## Archivos
- src/Simulation/Randomness/KeyedRandom.cs
- tests/Simulation.Tests/Randomness/BelowAndChanceTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Randomness/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --filter FullyQualifiedName~BelowAndChanceTests`, con `Below`, `Chance`, `Reduce` y `Succeeds` solo como firmas:
```
Below_IsTheReducedBitsOfTheSameKeyAndIndex(bound: 2) [FAIL]
   System.NotImplementedException : The method or operation is not implemented.
     at TheGrass.Simulation.Randomness.KeyedRandom.Below(RollKey& key, UInt64 bound, UInt32 index)
Chance_InvalidFraction_Throws(numerator: 1462, denominator: 1461) [FAIL]
Con error!  - Con error: 36, Superado: 1, Omitido: 0, Total: 37
```
El único que pasa es `DeathBoundary_IsTheExactFrontierIn128Bits`, que no prueba comportamiento: comprueba con `BigInteger` la constante de la frontera de 4/1461 (cazó un valor mal calculado a mano antes del commit).
**Verde final** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests`: 522 superados, 0 con error. `dotnet build` sin warnings; `dotnet format --verify-no-changes` limpio.

## Desviaciones
- `/soak-test` aplazado hasta que exista SimCli (respuesta dada a la sesión sin ventana).
- Versión del manifiesto actualizada de 2026-12-03c a 2026-12-04b (opción a); ningún cambio afecta a criterios ni alcance.
- Sin subagente implementador: lo escribió la propia sesión (ahorro de tokens, `.claude/rules/sesiones.md`), con los mismos pasos.
- No consta ejecución previa de `/story-readiness`.

## Decisiones propias
- `InternalsVisibleTo("TheGrass.Simulation.Tests")` va como atributo en `KeyedRandom.cs`, no en el `.csproj` (no estaba reclamado).
- Las funciones internas que toman los bits se llaman `Reduce(bits, bound)` y `Succeeds(bits, num, den)`.
- `bound` 0, denominador 0 y numerador mayor que el denominador lanzan `ArgumentOutOfRangeException`.
- Sesgo de `Below` sin rechazo (menor que `bound` / 2⁶⁴) aceptado, como fija ADR-0005; con `bound` enorme deja de ser despreciable (anotado en el comentario).

## Dependencias
- Depende de: production/stories/azar-determinista/historia-002-azar-por-clave.md
- Desbloquea: production/stories/azar-determinista/historia-004-eleccion-ponderada-y-rechazo.md

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
