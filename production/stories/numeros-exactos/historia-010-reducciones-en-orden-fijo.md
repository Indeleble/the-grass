# Historia 010: Sumas de `double` en particiones y orden fijos

> **Épica**: numeros-exactos (`production/epics/numeros-exactos.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/dev-numeros-010
> **Versión del manifiesto**: 2026-12-04b
> **Última actualización**: 2026-12-04

## Contexto
**Especificación**: `docs/10-sistemas/colonos/ocio/especificacion.md` (estado: aprobado), F3 (sumas de pesos en orden fijo); criterios de ADR-0004 (D9, «Criterios de validación» 5)
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-09
**Requisitos**: TR-determinismo-005 (parte numérica)
**ADR**: ADR-0004 — Cantidades exactas y números deterministas (estado: aprobado)
**Resumen del ADR**: una reducción de `double` usa particiones definidas por los datos y combina los parciales en orden de partición.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: reducciones de `double` en orden fijo de particiones; ningún `NaN` ni infinito en el estado (A-0004 D9, D10); todo paralelismo usa `IPartitionRunner` con particiones definidas por los datos y combina en orden de partición (A-0002 D6).
- Prohibido: `Parallel.For` con estado por hilo, `AsParallel`, `Task` con continuaciones dentro de un paso; leer el número de hilos dentro de un paso (A-0002).
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [x] CA-N010-1: GIVEN una lista fija de `double` de magnitudes muy distintas y un tamaño de partición WHEN los parciales se calculan en 1 hilo y, en otra ejecución, en varios hilos y en orden inverso THEN la suma combinada tiene los mismos bits. — `Combine_PartialsFromSeveralThreadsInReverseOrder_HasTheSameBitsAsOneThread`
- [x] CA-N010-2: GIVEN una lista vacía THEN la suma es 0; GIVEN un tamaño de partición no positivo, `NaN` o infinito THEN excepción. — `Sum_EmptyList_IsPositiveZero`, `NonPositivePartitionSize_Throws`, `NonFiniteValue_Throws`
- [x] Determinismo: el resultado depende solo de los datos y del tamaño de partición, nunca del número de hilos. — `Combine_AnyNumberOfThreads_HasTheSameBitsAsSum`, `Sum_CutSensitiveList_DependsOnThePartitionSize`
- [x] Rendimiento: sin impacto esperado — suma lineal. — una pasada por los valores y otra por los parciales, sin reservas de memoria (revisión del código)

## Notas de implementación
- `PartitionedSum` se queda en `TheGrass.Simulation.Numerics`: ADR-0021 D1 no la mueve a `ModApi`. `[decisión del usuario, 2026-12-03: confirmada la recomendada: queda en Simulation, como el reparto]`
- Solo la pieza numérica: calcular el parcial de una partición y combinar en orden. El reparto entre hilos es `IPartitionRunner` (ADR-0002 D6, épica bucle-y-hash).
- El tamaño de partición lo pasa el llamador.

## Fuera de alcance
- Hash de referencia de SimCli con 1 y N hilos (épica bucle-y-hash).

## Archivos
- src/Simulation/Numerics/PartitionedSum.cs
- tests/Simulation.Tests/Numerics/PartitionedSumTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Numerics/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):

```
dotnet test tests/Simulation.Tests --filter PartitionedSumTests --logger "console;verbosity=minimal"
(solo las firmas, con NotImplementedException)

PartitionedSumTests.Combine_PartialsFromSeveralThreadsInReverseOrder_HasTheSameBitsAsOneThread [FAIL]
  System.NotImplementedException : The method or operation is not implemented.
    at TheGrass.Simulation.Numerics.PartitionedSum.PartitionCount(...)
PartitionedSumTests.NonPositivePartitionSize_Throws(partitionSize: 0) [FAIL]
  Assert.Throws() Failure: Exception type was not an exact match
  Expected: typeof(System.ArgumentOutOfRangeException)
  Actual:   typeof(System.NotImplementedException)
Con error! - Con error: 36, Superado: 0, Omitido: 0, Total: 36
```
**Verde final** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests` → `Con error: 0, Superado: 710, Omitido: 0, Total: 710`. `dotnet build` sin warnings (0 advertencias, 0 errores) y `dotnet format --verify-no-changes` sin cambios.
Soak: aplazado hasta que exista SimCli.
Refactor: no hace falta.

**Desviaciones**:
- Implementada en la sesión, sin subagentes (`.claude/rules/sesiones.md`, ahorro de tokens).
- La rama es la de sesión (`sesion/dev-numeros-010`).
- Manifiesto: reglas actualizadas de 2026-12-03c a 2026-12-04b (sin cambios en criterios ni alcance).
- Soak aplazado hasta que exista SimCli (decisión del usuario).

**Decisiones propias**:
- API: `PartitionCount(valueCount, partitionSize)`, `Partial(values, partitionSize, partitionIndex)`, `Combine(partials)` y `Sum(values, partitionSize)` (las cuatro en un hilo; el reparto es de `IPartitionRunner`).
- Particiones: tramos consecutivos del tamaño pedido; la última puede ser más corta. Cada una y la combinación se suman de la primera a la última, partiendo de `+0.0` (la suma vacía es `+0.0`; una de solo `-0.0` también).
- `NaN`, infinito, tamaño no positivo, índice fuera de rango o número de valores negativo: `ArgumentOutOfRangeException`.
- Valores finitos cuya suma desborda `double`: `OverflowException`, para que no salga ningún infinito (A-0004 D10).
- Sin suma compensada (Kahan o por pares): se pide reproducibilidad, no más precisión.

**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS, sin cambios obligatorios (2026-12-04).

Sugerencias de la revisión:
1. Ningún test fija que una suma de solo `-0.0` da `+0.0` (decisión propia anotada arriba).
2. En `PartialsInReverseOrderOnThreads`, una excepción dentro de un hilo tumbaría el proceso de tests en lugar de hacer fallar el test: capturarla y relanzarla tras `Join`.
3. La línea «Pruebas» cita CA-09 de tiempo (contador de días naturales), que no trata de reducciones: revisar la referencia.

## Dependencias
- Depende de: production/stories/numeros-exactos/historia-001-ratio-exacto.md
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-04 · **Criterios**: 4 de 4 (aplazados: ninguno) · **Desviaciones**: sin soak (SimCli no existe todavía; el usuario acepta cerrar sin él) · **Evidencias**: `tests/Simulation.Tests/Numerics/PartitionedSumTests.cs`; `dotnet test tests/Simulation.Tests` 710 de 710, `dotnet build` sin warnings y `dotnet format --verify-no-changes` sin cambios, repetidos al cerrar; `e8f74db` (test) anterior a `b9766f9` (feat). Soak: no ejecutado. Captura: N/A.
**Veredicto de /story-done**: NOT ASSESSED solo por el soak; cerrada como `Hecha` por decisión del usuario.
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A
**Sugerencias de la revisión**: las tres de «Revisión» quedan como notas, sin implementar y sin deuda técnica (decisión del usuario, 2026-12-04).

## Decisiones fuera del diseño
Se quedan con la recomendada aplicada (usuario, 2026-12-04); se enseñarán juntas al cerrar la épica.
- API `PartitionCount`, `Partial`, `Combine` y `Sum`, todas en un hilo (`src/Simulation/Numerics/PartitionedSum.cs`) · se queda
- Particiones consecutivas del tamaño pedido, la última puede ser más corta; sumas en orden desde `+0.0` (la vacía y la de solo `-0.0` dan `+0.0`) (mismo archivo) · se queda
- `NaN`, infinito, tamaño no positivo, índice fuera de rango o número de valores negativo: `ArgumentOutOfRangeException` (mismo archivo) · se queda
- Desbordamiento al sumar valores finitos: `OverflowException` (mismo archivo) · se queda
- Sin suma compensada (mismo archivo) · se queda
