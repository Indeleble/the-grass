# Historia 007: Tiradas reales por clave

> **Épica**: azar-determinista (`production/epics/azar-determinista.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/dev-azar-007
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-04

## Contexto
**Especificación**: `docs/10-sistemas/colonos/ocio/especificacion.md` (estado: aprobado), F3; `docs/10-sistemas/colonos/atributos-y-habilidades/especificacion.md` (estado: aprobado), F3 y F8 (normales)
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-09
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
- [ ] CA-AZ007-1: GIVEN una tabla dorada de (semilla, clave, índice) → `Unit`, normal estándar y Weibull THEN coincide bit a bit.
- [ ] CA-AZ007-2: GIVEN una clave e índice THEN cada tirada real es la distribución aplicada a `Bits(key, index)` y consume un solo índice.
- [ ] CA-AZ007-3: GIVEN p = 0 y p = 1 THEN `Unit(key) < p` es siempre falso y siempre verdadero; p fuera de [0, 1] o `NaN` THEN excepción.
- [ ] Determinismo: mismos bits desde varios hilos.
- [ ] Rendimiento: sin impacto esperado — se anota el coste medido.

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
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/azar-determinista/historia-002-azar-por-clave.md; production/stories/numeros-exactos/historia-009-distribuciones.md
- Desbloquea: Ninguna en estas tres épicas

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
