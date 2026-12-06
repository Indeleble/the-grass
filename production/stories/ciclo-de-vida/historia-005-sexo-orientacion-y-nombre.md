# Historia 005: Sexo, orientación y nombre por clave

> **Épica**: ciclo-de-vida (`production/epics/ciclo-de-vida.md`)
> **Estado**: Hecha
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
- [x] CA-84 (`Roll_TenThousandSettlers_FollowTheConfiguredFrequencies`, `Roll_TwoRunsWithTheSameSeed_GiveTheSameTraits`, `Roll_AnotherSeed_GivesOtherTraits`): GIVEN 10.000 fichas creadas con semilla 1 y los valores propuestos WHEN se cuentan THEN las mujeres son entre el 48,5 % y el 51,5 %, y las orientaciones, 90 ± 1 %, 5 ± 0,7 % y 5 ± 0,7 %; con la misma semilla, dos ejecuciones dan lo mismo.
- [x] CA-88 (`Roll_AllSixCombinations_TakeTheNameFromTheListThatCorresponds`; el roller no recibe idioma, así que no puede depender de él): GIVEN colonos de las seis combinaciones WHEN se les pone nombre THEN el heterosexual lo tiene de la lista de su sexo y los homosexuales y bisexuales, de la neutra; el nombre no depende del idioma del juego.
- [x] (`Roll_TheSexAndTheNameUseTheirOwnKeys`, `Roll_FemaleProbabilityAtAnEdge_GivesOnlyThatSex`, `Roll_AWeightOfZero_IsNeverDrawn`, `Roll_OnlyOneWeightAbove0_GivesThatOrientation`, `Purposes_AreDeclaredOnceWithTheirExactTexts`) El sorteo del nombre usa la clave (semilla, colono, `lifecycle.name`) sobre la lista que toca, después de fijar sexo y orientación; con `female_probability` 0 o 1 o un peso 0 todo sigue siendo válido y determinista.
- [x] Determinismo (`Roll_InAnotherOrder_GivesTheSameTraitsToEachId`): invertir el orden en que se crean dos colonos no cambia el sexo, orientación ni nombre de cada id.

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
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` — Simulation.Tests 2773 pasan, 0 fallan; Presentation.Tests 55 pasan · `dotnet build` 0 warnings · `dotnet format --verify-no-changes` OK.
**Soak**: NOT ASSESSED — no existe SimCli (desviación permitida hasta que exista).

## Dependencias
- Depende de: 002, 003, 004; `production/stories/azar-determinista/` (001 a 005 y 007)
- Desbloquea: 007, 012, 017

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Aplazado: sin SimCli.)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [x] /revisar-codigo aprobado (con sugerencias).

## Revisión de código
Fecha: 2026-12-06 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: SettlerTraitsRoller.cs, LifecycleRollPurposes.cs, SettlerTraitsRollerTests.cs
1. Los tres propósitos no están declarados en ningún arranque: `GameRollPurposes` solo declara `game.founder` y `LifecycleRollPurposes.TextIds` aún no entra en `RollPurposeRegistry.Validate` — Consecuencia: al montar el juego, `new LifecycleRollPurposes(registry)` lanza `KeyNotFoundException` hasta que el arranque (historia de composición) sume `TextIds` — Propuesta: deuda (disparador: historia que componga el arranque de la simulación o 007)
2. El roller da por buena la definición: una probabilidad fuera de [0, 1] o un nombre de lista vacío lanzan al sortear, no al construir — Consecuencia: ninguna con datos cargados por el cargador (lo valida 003); un `LifecycleDefinition` hecho a mano falla tarde — Propuesta: descartar
3. Las cotas estadísticas de CA-84 dependen de la semilla 1 y del algoritmo de `KeyedRandom` — Consecuencia: si cambia el algoritmo (`@2`) el test puede salir de rango sin que haya un fallo real — Propuesta: descartar (es el criterio de la historia)
4. `ListFor` repite la regla de listas que 007 y 017 podrían necesitar — Consecuencia: duplicación si otra historia necesita la lista de un colono ya creado — Propuesta: deuda (disparador: historia 007 o 017)

## Notas de cierre
**Cerrada**: 2026-12-06 · **Criterios**: 4 de 4 · **Desviaciones**: soak NOT ASSESSED (sin SimCli); no fusionada (sesión en paralelo) · **Evidencias**: 13 tests de `SettlerTraitsRollerTests`, suite completa en verde
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A
## Decisiones fuera del diseño
- La elección ponderada es exacta en enteros: los tres pesos se llevan a un denominador común y se usa `Below(total)`, no `WeightedChoice` (que usa `double`) (`SettlerTraitsRoller.cs`) · se queda, 2026-12-06
- Clave de los tres propósitos: palabra A = id del colono; B y C sin usar (`LifecycleRollPurposes.cs`) · se queda, 2026-12-06
- Hombre heterosexual: lista masculina; mujer heterosexual: lista femenina; resto, neutra (`SettlerTraitsRoller.cs`) · se queda, 2026-12-06
