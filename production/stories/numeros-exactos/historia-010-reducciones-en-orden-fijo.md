# Historia 010: Sumas de `double` en particiones y orden fijos

> **Épica**: numeros-exactos (`production/epics/numeros-exactos.md`)
> **Estado**: En curso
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
- [ ] CA-N010-1: GIVEN una lista fija de `double` de magnitudes muy distintas y un tamaño de partición WHEN los parciales se calculan en 1 hilo y, en otra ejecución, en varios hilos y en orden inverso THEN la suma combinada tiene los mismos bits.
- [ ] CA-N010-2: GIVEN una lista vacía THEN la suma es 0; GIVEN un tamaño de partición no positivo, `NaN` o infinito THEN excepción.
- [ ] Determinismo: el resultado depende solo de los datos y del tamaño de partición, nunca del número de hilos.
- [ ] Rendimiento: sin impacto esperado — suma lineal.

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

## Dependencias
- Depende de: production/stories/numeros-exactos/historia-001-ratio-exacto.md
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
