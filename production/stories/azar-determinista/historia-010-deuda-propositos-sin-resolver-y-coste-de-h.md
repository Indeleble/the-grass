# Historia 010: Propósitos sin resolver y coste de H

> **Épica**: azar-determinista (`production/epics/azar-determinista.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/dev-azar-010
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-05

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), determinismo
**Pruebas**: criterios de ADR-0005 (vectores dorados)
**Requisitos**: TR-determinismo-001, TR-determinismo-002
**ADR**: ADR-0005 — Azar por clave (estado: aprobado)
**Resumen del ADR**: azar por clave sin estado, con propósitos declarados una vez; muchas tiradas de un sujeto cuestan una sola H.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: ningún valor tirado cambia.
- Prohibido: cambiar los vectores dorados.
- Límite: medir y anotar el coste de 10⁷ tiradas antes y después.

## Criterios de aceptación
- [x] TD-110: tirar con `default(RollPurpose)` (hash 0) lanza excepción en vez de dar valores. — `KeyedRandomTests.*_OfAnUnresolvedPurpose_Throws`, `KeyedRandomBaseTests.BaseOf_OfAnUnresolvedPurpose_Throws`
- [x] TD-005: un llamante puede obtener la base de una clave una vez y sacar de ella varias tiradas, con los mismos valores que hoy. — `KeyedRandomBaseTests.OneBase_*`, `BaseOf_*`
- [x] Los vectores dorados no cambian. — `KeyedRandomTests.Bits_GoldenTable_MatchesBitForBit` sin tocar, en verde
- [x] Rendimiento: coste anotado de 10⁷ tiradas, con y sin base reutilizada, y del control del hash 0. — Evidencias → Coste

## Notas de implementación
- Origen: revisiones de azar-determinista 002 y 009; adelantada el 2026-12-05 (decisión del usuario: centrarse en la deuda).

## Fuera de alcance
- El esquema de ADR-0005 (documento aprobado).

## Archivos
- src/Simulation/Randomness/KeyedRandom.cs
- src/Simulation/Randomness/RollKey.cs
- tests/Simulation.Tests/Randomness/KeyedRandomTests.cs
- tests/Simulation.Tests/Randomness/KeyedRandomBaseTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Randomness/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~KeyedRandomBaseTests|FullyQualifiedName~UnresolvedPurpose" --logger "console;verbosity=minimal"` (solo firmas: `RollBase` y `BaseOf`):
- `KeyedRandomTests.{Bits,Below,Chance,Unit}_OfAnUnresolvedPurpose_Throws`: `Assert.Throws() Failure: No exception was thrown · Expected: typeof(System.ArgumentException)`.
- `KeyedRandomBaseTests.BaseOf_*` y `OneBase_*`: `System.NotImplementedException` en `KeyedRandom.BaseOf`.
- `KeyedRandomBaseTests.DefaultBase_*_Throws`: `Expected: typeof(System.InvalidOperationException) · Actual: typeof(System.NotImplementedException)`.
- `Con error: 23, Superado: 0, Total: 23`.
**Verde final** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --logger "console;verbosity=minimal"`: `Con error: 0, Superado: 1766, Total: 1766`. `dotnet build` con 0 advertencias; `dotnet format --verify-no-changes` sin cambios.

**Coste de 10⁷ tiradas** (Release, .NET 8, un hilo, mejor de 15 repeticiones; test temporal de medida, no versionado):

| Medida | Antes | Después (dos ejecuciones) |
|---|---|---|
| `Bits(key, i)`, una clave | 133,7 ms | 128,9 / 138,1 ms |
| Una base y `Bits(i)` | — | 10,6 / 10,5 ms |
| 10⁶ sujetos × 10 tiradas, con una base por sujeto | — | 23,2 / 23,9 ms |
| 10⁶ sujetos × 10 tiradas, con `Bits(key, i)` | — | 134,7 / 161,1 ms |

El control del hash 0 no se distingue del ruido de la medida (la diferencia antes/después cae dentro de la que hay entre dos ejecuciones iguales).

## Desviaciones
- Soak aplazado hasta que exista SimCli (decisión del usuario): desviación aceptada.
- `/dev-story` sin subagentes (ahorro de tokens): implementó la propia sesión.

## Decisiones propias
- La base es un tipo público `RollBase` en `RollKey.cs`, obtenido con `KeyedRandom.BaseOf(key)`, con `Bits`, `Below` y `Chance`. Las distribuciones reales se sacan con `Distributions` sobre `Bits`; no se duplican en `KeyedDistributions`.
- `default(RollBase)` lanza `InvalidOperationException`: sin eso tiraría desde la base 0, el mismo fallo silencioso que TD-110. Se marca con un campo `bool`, no con un valor centinela, porque cualquier H de 64 bits es posible.
- Un propósito de hash 0 lanza `ArgumentException` (parámetro `key`) al calcular H, así que lo heredan `Bits`, `Below`, `Chance`, `BaseOf` y las distribuciones.
- `ModApi` no cambia: la base no se ofrece a los mods.

## Dependencias
- Depende de: production/stories/azar-determinista/historia-009-limpieza-del-azar.md
- Desbloquea: la primera historia que tire azar desde un sistema

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. — NOT ASSESSED: no existe SimCli; desviación aceptada
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. — N/A: no cambia lo visible
- [x] /revisar-codigo aprobado. — APPROVED WITH SUGGESTIONS

## Notas de cierre
**Cerrada**: 2026-12-05 · **Criterios**: 4 de 4 (aplazados: ninguno) · **Desviaciones**: soak NOT ASSESSED (no existe SimCli), aceptada por el usuario; coste medido con un test temporal no versionado, aceptado; `/dev-story` sin subagentes · **Evidencias**: build con 0 advertencias, 1766/1766 tests y `dotnet format --verify-no-changes` sin cambios (repetidos al cerrar); test `772df8a` antes que la implementación `870b185`; soak y capturas, ninguno
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS, ejecutado en la sesión de desarrollo, sin cambios obligatorios; sugerencia 1 (los mods no pueden reutilizar la base) queda para que la principal la anote como deuda; sugerencia 2 descartada · **Captura revisada por**: N/A

## Decisiones fuera del diseño
- Tipo público `RollBase` en `RollKey.cs`, obtenido con `KeyedRandom.BaseOf(key)`, con `Bits`, `Below` y `Chance`; las distribuciones reales se sacan con `Distributions` sobre `Bits` (`src/Simulation/Randomness/`) · se queda, 2026-12-05
- `default(RollBase)` lanza `InvalidOperationException`; se marca con un campo `bool` (`RollKey.cs`) · se queda, 2026-12-05
- Un propósito de hash 0 lanza `ArgumentException` (parámetro `key`) al calcular H (`KeyedRandom.cs`) · se queda, 2026-12-05
- `ModApi` no cambia: la base no se ofrece a los mods · se queda, 2026-12-05
