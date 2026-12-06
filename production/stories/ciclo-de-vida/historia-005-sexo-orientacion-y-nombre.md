# Historia 005: Sexo, orientación y nombre por clave

> **Épica**: ciclo-de-vida (`production/epics/ciclo-de-vida.md`)
> **Estado**: En curso
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-ciclo-004
> **Versión del manifiesto**: 2026-12-06b
> **Última actualización**: 2026-12-06

## Contexto
**Especificación**: `docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md` (estado: aprobado), reglas 12 y 12b, F-parámetros `female_probability` y `orientation_weights`
**Pruebas**: `docs/10-sistemas/colonos/ciclo-de-vida/pruebas.md`, CA-84, CA-88, CA-64 (azar solo por clave)
**Requisitos**: TR-ciclo-001, TR-idioma-002
**ADR**: ADR-0005 — Azar determinista (estado: aprobado); ADR-0027 D1 (estado: aprobado)
**Resumen del ADR**: azar por clave sin estado (xxHash64 y SplitMix64), elección ponderada exacta en orden fijo; los nombres propios son contenido de ciclo de vida y la simulación solo los copia.
**Versión del ADR**: ADR-0005 2026-11-30 · ADR-0027 2026-12-05
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: propósitos `lifecycle.sex`, `lifecycle.orientation` (elección ponderada exacta) y `lifecycle.name`, declarados una vez y registrados en `RollPurposeRegistry`; se sortean **en ese orden** y se guardan en la ficha; `KeyedRandom` inyectado.
- Prohibido: `Random` o generador estático; el propósito `gestante` y `prob_gestante`; que el sexo o la orientación se hereden o dependan de los de los padres; recalcular al leer.
- Límite: sin impacto de rendimiento (una ficha por nacimiento).

## Criterios de aceptación
- [ ] CA-84: GIVEN 10.000 fichas creadas con semilla 1 y los valores propuestos WHEN se cuentan THEN las mujeres son entre el 48,5 % y el 51,5 %, y las orientaciones, 90 ± 1 %, 5 ± 0,7 % y 5 ± 0,7 %; con la misma semilla, dos ejecuciones dan lo mismo.
- [ ] CA-88: GIVEN colonos de las seis combinaciones WHEN se les pone nombre THEN el heterosexual lo tiene de la lista de su sexo y los homosexuales y bisexuales, de la neutra; el nombre no depende del idioma del juego.
- [ ] El sorteo del nombre usa la clave (semilla, colono, `lifecycle.name`) sobre la lista que toca, después de fijar sexo y orientación; con `female_probability` 0 o 1 o un peso 0 todo sigue siendo válido y determinista.
- [ ] Determinismo: invertir el orden en que se crean dos colonos no cambia el sexo, orientación ni nombre de cada id.

## Notas de implementación
- La tirada de sexo: `Chance` en enteros sobre `female_probability` (ADR-0004 D8); el sorteo de orientación, `WeightedChoice` con los tres pesos en el orden `heterosexual`, `homosexual`, `bisexual`.
- Si falta el propósito en el glosario (`lifecycle.sex`, etc.), ya figura en el manifiesto; se registra con su nombre exacto, sin `@n`.
Todo valor nuevo va a `data/` (`lifecycle.jsonc` → `female_probability`, `orientation_weights`; `names.jsonc`).

## Fuera de alcance
- Historia 007: los fundadores. Historia 017: la creación del hijo. Historia 011: que ningún comando externo cambie los tres campos.

## Archivos
- src/Simulation/Settlers/Lifecycle/SettlerTraitsRoller.cs
- src/Simulation/Settlers/Lifecycle/LifecycleRollPurposes.cs
- tests/Simulation.Tests/Settlers/Lifecycle/SettlerTraitsRollerTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Settlers/Lifecycle/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~SettlerTraitsRollerTests"` — los 13 casos de `SettlerTraitsRollerTests` fallan con `System.NotImplementedException : The method or operation is not implemented.` (`LifecycleRollPurposes.TextIds`, firmas sin comportamiento). `Con error! - Con error: 13, Superado: 0, Total: 13`.
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 002, 003, 004; `production/stories/azar-determinista/` (001 a 005 y 007)
- Desbloquea: 007, 012, 017

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
