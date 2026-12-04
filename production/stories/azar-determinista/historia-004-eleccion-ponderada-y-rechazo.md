# Historia 004: Elección ponderada en orden fijo y muestreo por rechazo

> **Épica**: azar-determinista (`production/epics/azar-determinista.md`)
> **Estado**: En curso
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
- [ ] CA-AZ004-1: GIVEN pesos (2,15; 0,63; 1) y u THEN se elige el primer k con Σ_{i≤k} W_i > u × Σ W: u = 0 da el primero; u × Σ = 2,15 da el segundo; el mayor u < 1 da el tercero.
- [ ] CA-AZ004-2: GIVEN pesos chopo 0,9 y taray 0,6, en ese orden THEN u < 0,6 da chopo y u ≥ 0,6 (en la aritmética de `double`, con los valores de frontera fijados en el test) da taray.
- [ ] CA-AZ004-3: GIVEN una lista vacía, un peso negativo, `NaN`, infinito o suma 0 THEN excepción; un peso 0 no sale nunca.
- [ ] CA-AZ004-4: GIVEN un muestreo por rechazo con máximo N WHEN ningún intento se acepta THEN consume los índices 0 a N − 1 y devuelve «agotado»; si se acepta el intento j, no consume más.
- [ ] Determinismo: mismos pesos en el mismo orden y misma u, mismo elegido.
- [ ] Rendimiento: sin impacto esperado — lineal en el número de candidatos.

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

## Dependencias
- Depende de: production/stories/azar-determinista/historia-003-below-y-chance.md
- Desbloquea: Ninguna en estas tres épicas

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
