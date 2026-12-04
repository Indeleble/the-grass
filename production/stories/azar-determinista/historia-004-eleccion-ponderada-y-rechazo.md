# Historia 004: Elección ponderada en orden fijo y muestreo por rechazo

> **Épica**: azar-determinista (`production/epics/azar-determinista.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/dev-azar-004
> **Versión del manifiesto**: 2026-12-04b
> **Última actualización**: 2026-12-04

## Contexto
**Especificación**: `docs/10-sistemas/colonos/ocio/especificacion.md` (estado: aprobado), F3 «Sorteo»; `docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md` (estado: aprobado), F7
**Pruebas**: `docs/10-sistemas/colonos/ocio/pruebas.md`, CA-17 (los pesos 2,15; 0,63 y 1)
**Requisitos**: TR-determinismo-002
**ADR**: ADR-0005 — Azar determinista por clave (estado: aprobado); ADR-0004 D9 (estado: aprobado)
**Resumen del ADR**: la elección ponderada acumula en orden fijo; el rechazo consume índices consecutivos de la misma clave con un máximo de intentos de `data/` y un resultado definido al agotarlo.
**Versión del ADR**: ADR-0005 2026-11-30; ADR-0004 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: elección ponderada en orden fijo; rechazo con máximo de intentos de `data/`.
- Obligatorio: azar por clave sin estado, con `KeyedRandom` inyectado, nunca estático; `KeyedRandom`, `WorldSeed` y `RollKey` viven en `Simulation`.
- Obligatorio: reducciones de `double` en orden fijo; ningún `NaN` ni infinito en el estado.
- Prohibido: acumular en el orden de un `Dictionary` o `HashSet`.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [x] CA-AZ004-1: GIVEN pesos (2,15; 0,63; 1) y u THEN se elige el primer k con Σ_{i≤k} W_i > u × Σ W: u = 0 da el primero; u × Σ = 2,15 da el segundo; el mayor u < 1 da el tercero. — `Choose_WithZeroRoll_TakesTheFirst`, `Choose_WhenTheThresholdEqualsTheFirstWeight_TakesTheSecond`, `Choose_WithTheLargestRollBelowOne_TakesTheLast`
- [x] CA-AZ004-2: GIVEN pesos chopo 0,9 y taray 0,6, en ese orden THEN u < 0,6 da chopo y u ≥ 0,6 (en la aritmética de `double`, con los valores de frontera fijados en el test) da taray. — `Choose_SplitsPoplarAndTamariskAtSixTenths` (el `double` 0,6 da chopo; ver Decisiones propias)
- [x] CA-AZ004-3: GIVEN una lista vacía, un peso negativo, `NaN`, infinito o suma 0 THEN excepción; un peso 0 no sale nunca. — `Choose_WithoutWeights_Throws`, `Choose_WithAnInvalidWeight_Throws`, `Choose_WhenTheWeightsAddUpToZero_Throws`, `Choose_NeverTakesAZeroWeight`, `Choose_WhenTheThresholdRoundsUpToTheSum_TakesTheLastPositiveWeight`
- [x] CA-AZ004-4: GIVEN un muestreo por rechazo con máximo N WHEN ningún intento se acepta THEN consume los índices 0 a N − 1 y devuelve «agotado»; si se acepta el intento j, no consume más. — `FirstAccepted_WhenNothingIsAccepted_ConsumesEveryIndexAndIsExhausted`, `FirstAccepted_StopsAtTheAcceptedAttempt`
- [x] Determinismo: mismos pesos en el mismo orden y misma u, mismo elegido. — `Choose_WithTheSameWeightsAndRoll_TakesTheSame`, `FirstAccepted_OverTheRollsOfOneKey_IsTheSameInTwoRuns`
- [x] Rendimiento: sin impacto esperado — lineal en el número de candidatos. — por inspección (dos pasadas sobre los pesos, sin reservas en `Choose`)

## Notas de implementación
- La elección recibe u como `double` (la produce la historia 007) o los bits de la tirada; no depende de ella para probarse.
- El máximo de intentos es un parámetro: cada sistema lo lee de su archivo de `data/` y es su dueño. Aquí no se crea ningún valor.
- Muestra sin repetición de oficios previos (TR-atrib-002): épica de atributos.

## Fuera de alcance
- Pesos de F1 y F2 de ocio y viabilidad de ciclo de vida.

## Archivos
- src/Simulation/Randomness/WeightedChoice.cs
- src/Simulation/Randomness/RejectionSampler.cs
- tests/Simulation.Tests/Randomness/WeightedChoiceTests.cs
- tests/Simulation.Tests/Randomness/RejectionSamplerTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Randomness/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~WeightedChoiceTests|FullyQualifiedName~RejectionSamplerTests"`, con solo las firmas:
```
RejectionSamplerTests.FirstAccepted_StopsAtTheAcceptedAttempt(winner: 3)
   System.NotImplementedException : The method or operation is not implemented.
WeightedChoiceTests.Choose_WhenTheThresholdEqualsTheFirstWeight_TakesTheSecond
   System.NotImplementedException : The method or operation is not implemented.
WeightedChoiceTests.Choose_WithAnInvalidWeight_Throws(invalid: -1)
   Expected: typeof(System.ArgumentException)  Actual: typeof(System.NotImplementedException)
Con error! - Con error: 39, Superado: 0, Omitido: 0, Total: 39
```
**Verde final** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests`: 713 superados, 0 fallos. `dotnet build` sin advertencias; `dotnet format --verify-no-changes` limpio.

## Desviaciones
- `/soak-test` aplazado hasta que exista SimCli (respuesta dada a la sesión sin ventana).
- Versión del manifiesto actualizada de 2026-12-03c a 2026-12-04b (opción a); ningún cambio afecta a criterios ni alcance.
- Sin subagente implementador: lo escribió la propia sesión (ahorro de tokens, `.claude/rules/sesiones.md`), con los mismos pasos.
- No consta ejecución previa de `/story-readiness`.

## Decisiones propias
- [decisión del usuario, 2026-12-04: confirmada la recomendada] CA-AZ004-2: se aplica a la letra la regla «Σ > u × Σ W» (ocio F3, CA-AZ004-1). En `double`, 0,6 × 1,5 queda justo por debajo de 0,9, así que el `double` 0,6 da chopo y el siguiente (0,60000000000000009) da taray.
- API: `WeightedChoice.Choose(ReadOnlySpan<double> weights, double u)` devuelve el índice; recibe `u` como `double`, sin sobrecarga para los bits.
- API: `RejectionSampler.FirstAccepted(uint maxAttempts, Func<uint, bool> accepts)` devuelve el número del intento aceptado o `null` («agotado»); la clave la conserva quien llama.
- `u` fuera de [0, 1) o `NaN` lanza `ArgumentOutOfRangeException`; peso negativo o no finito, también; lista vacía, suma 0 o suma que desborda a infinito, `ArgumentException`.
- Un máximo de 0 intentos lanza `ArgumentOutOfRangeException`.
- Si `u × Σ` redondea hasta Σ (solo con sumas subnormales), sale el último peso positivo.

## Dependencias
- Depende de: production/stories/azar-determinista/historia-003-below-y-chance.md
- Desbloquea: Ninguna en estas tres épicas

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-04 · **Criterios**: 6 de 6 (aplazados: ninguno; el de rendimiento, por inspección) · **Desviaciones**: cerrada sin `/soak-test`, aceptado por el usuario hasta que exista SimCli; versión del manifiesto 2026-12-04b frente a la vigente 2026-12-04c (solo añade prohibiciones que el test de arquitectura ya hacía cumplir; no afecta) · **Evidencias**: tras `git merge main`, `dotnet build` sin advertencias, `dotnet format --verify-no-changes` limpio y `dotnet test tests/Simulation.Tests` 749 de 749; commit de test (77e9523) anterior al de implementación (366b028); sin soak ni capturas
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS, sin cambios obligatorios · **Captura revisada por**: N/A

Sugerencias de la revisión (anotadas, sin implementar y sin deuda técnica):
- El comentario del último `return` de `WeightedChoice.Choose` es impreciso.
- `FirstAccepted_OverTheRollsOfOneKey_IsTheSameInTwoRuns` pasaría también si las dos ejecuciones devolvieran `null`.
- El lambda que recibe `RejectionSampler.FirstAccepted` puede reservar memoria en quien llama.

## Decisiones fuera del diseño
- Frontera de CA-AZ004-2: el `double` 0,6 da chopo y el siguiente (0,60000000000000009) da taray (`WeightedChoice.cs`, `WeightedChoiceTests.cs`) · recomendada aplicada y **confirmada por el usuario**, 2026-12-04
- `WeightedChoice.Choose(ReadOnlySpan<double> weights, double u)` devuelve el índice y recibe `u` como `double`, sin sobrecarga para los bits (`WeightedChoice.cs`) · se queda con la recomendada, 2026-12-04
- `RejectionSampler.FirstAccepted(uint maxAttempts, Func<uint, bool> accepts)` devuelve el intento aceptado o `null` («agotado»); la clave la conserva quien llama (`RejectionSampler.cs`) · se queda con la recomendada, 2026-12-04
- `u` fuera de [0, 1) o `NaN`, y peso negativo o no finito: `ArgumentOutOfRangeException`; lista vacía, suma 0 o suma que desborda: `ArgumentException` (`WeightedChoice.cs`) · se queda con la recomendada, 2026-12-04
- Máximo de 0 intentos: `ArgumentOutOfRangeException` (`RejectionSampler.cs`) · se queda con la recomendada, 2026-12-04
- Si `u × Σ` redondea hasta Σ (solo con sumas subnormales), sale el último peso positivo (`WeightedChoice.cs`) · se queda con la recomendada, 2026-12-04
- Las decisiones menores se enseñarán juntas al usuario al cerrar la épica.
