# Historia 002: `KeyedRandom`: clave de forma fija e índice con SplitMix64

> **Épica**: azar-determinista (`production/epics/azar-determinista.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-azar-002
> **Versión del manifiesto**: 2026-12-04b
> **Última actualización**: 2026-12-04

## Contexto
**Especificación**: `docs/10-sistemas/partida/inicio-y-fin/especificacion.md` (estado: aprobado), regla 1 y «Pendiente de arquitectura» (clave de los fundadores); criterios de ADR-0005 («Criterios de validación» 1, 2, 3 y 10)
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-01
**Requisitos**: TR-determinismo-001, TR-determinismo-002
**ADR**: ADR-0005 — Azar determinista por clave (estado: aprobado)
**Resumen del ADR**: H = xxHash64 con la semilla de la partida sobre (propósito, a, b, c); la tirada j es la salida de SplitMix64 sobre `base + (j + 1) × γ`; sin estado.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: azar por clave sin estado (xxHash64 propio, solo `ulong`, e índice con SplitMix64); `KeyedRandom` inyectado, nunca estático; `StableHash`, `KeyedRandom`, `WorldSeed` y `RollKey` en `Simulation`; clave = propósito + tres palabras: IDs de contenido como hash de su texto, entidades por su id, tiempo como entero.
- Prohibido: generador con estado, `System.Random`, `Random.Shared`, `DateTime`, `Guid.NewGuid`, `Environment.TickCount`, `string.GetHashCode`; meter en la clave el entero de carga, una posición en lista o el tiempo real; la misma clave e índice para dos decisiones; que `Simulation` normalice o recorte el texto de la semilla.
- Límite: estimación de 10–20 ns por H y 2–3 ns por índice (sin presupuesto aprobado).

## Criterios de aceptación
- [x] CA-AZ002-1: GIVEN los vectores oficiales de SplitMix64 THEN la mezcla de índice coincide bit a bit. — `SplitMix64Tests.Output_RosettaCodeVectors_…`, `Output_RandXoshiroReferenceVectors_…`, `Output_LargestIndex_…`
- [x] CA-AZ002-2: GIVEN una tabla dorada de (texto de semilla, propósito, sujeto, índice) → 64 bits, con `partida.fundador` primero THEN coincide bit a bit; cambiarla exige un ADR. — `KeyedRandomTests.Bits_GoldenTable_MatchesBitForBit`, `Bits_WithoutIndex_IsTheFirstRoll`, `FromText_…`
- [x] CA-AZ002-3: GIVEN las mismas claves pedidas en orden directo, inverso y desde varios hilos THEN dan los mismos valores. — `Bits_RequestedInReverseOrder_…`, `Bits_RequestedFromSeveralThreads_…`
- [x] CA-AZ002-4: GIVEN dos claves que solo difieren en una palabra, el propósito, la semilla o el índice THEN los valores difieren (en la muestra del test). — `Bits_KeysDifferingInOnlyOneComponent_…` (×6, 1000 variantes), `Bits_SameValueInAnotherWord_…`
- [x] Determinismo: `KeyedRandom` es inmutable; no hay estado que guardar. — `KeyedRandom_HasNoWritableField`, `Bits_RepeatedAfterOtherRolls_…`
- [x] Rendimiento: se mide y anota el coste de H y del índice (ADR-0005, criterio 10); sin presupuesto aprobado. — ver Evidencias → Coste

## Notas de implementación
- La semilla de 64 bits sale de `StableHash.OfText` sobre el texto tal como llega.
- La clave se serializa como cuatro palabras de 64 bits en little-endian; lo que no se usa vale 0.
- El significado de cada palabra lo fija el propósito y se documenta junto a su constante.

## Fuera de alcance
- Historia 003: `Below` y `Chance`. Historia 005: registro de propósitos.

## Archivos
- src/Simulation/Randomness/SplitMix64.cs
- src/Simulation/Randomness/RollKey.cs
- src/Simulation/Randomness/WorldSeed.cs
- src/Simulation/Randomness/KeyedRandom.cs
- tests/Simulation.Tests/Randomness/SplitMix64Tests.cs
- tests/Simulation.Tests/Randomness/KeyedRandomTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Randomness/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~SplitMix64Tests|FullyQualifiedName~KeyedRandomTests"` con solo las firmas:
```
SplitMix64Tests.Output_RosettaCodeVectors_MatchBitForBit [FAIL]
  System.NotImplementedException : The method or operation is not implemented.
    at TheGrass.Simulation.Randomness.SplitMix64.Output(UInt64 state, UInt32 index)
KeyedRandomTests.Bits_GoldenTable_MatchesBitForBit(seed: "the-grass", purpose: "partida.fundador", ...) [FAIL]
  System.NotImplementedException : The method or operation is not implemented.
    at TheGrass.Simulation.Randomness.WorldSeed.FromText(ReadOnlySpan`1 text)
Con error! - Con error: 26, Superado: 1, Omitido: 0, Total: 27
```
El único que pasa es `KeyedRandom_HasNoWritableField`: es una guarda estructural (una clase sin campos ya la cumple), no una prueba de comportamiento.
**Verde final** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --logger "console;verbosity=quiet"` — 485 pasan, 0 fallan (27 de esta historia; incluidos los tests de arquitectura, sin cambios). `dotnet build`: 0 advertencias, 0 errores. `dotnet format --verify-no-changes`: sin cambios.

**Procedencia de los vectores** (descargados el 2026-12-04, copiados literalmente):
- SplitMix64, semilla 1234567, 5 salidas: Rosetta Code, «Pseudo-random numbers/Splitmix64», enunciado de la tarea.
- SplitMix64, semilla 1477776061723855037, 50 salidas: `rust-random/rngs`, `rand_xoshiro/src/splitmix64.rs`, test `reference` (según su comentario, generadas con la implementación de referencia de Vigna).
- Constantes y desplazamientos: `https://prng.di.unimi.it/splitmix64.c` (Vigna). Ese fichero no publica vectores.
- Sin vector ajeno: el índice `uint.MaxValue` (`Output_LargestIndex_DoesNotWrapIn32Bits`) y las filas de la tabla dorada. Salen de una implementación independiente en Python, desechable, que antes reproduce los vectores oficiales de xxHash64 (longitudes 0, 14 y 222) y los de SplitMix64 de arriba (5 y las 10 primeras). Para la clave de 32 bytes no hay vector oficial de xxHash64.

**Coste** (2026-12-04, i7-13700HX, Release, 20 millones de llamadas por ronda, rondas 2 a 6 de 6; test temporal que no queda en el repositorio): `KeyedRandom.Bits` (H + índice) ≈ 13,1–13,6 ns; `SplitMix64.Output` solo ≈ 3,1–3,2 ns; por diferencia, H con la serialización de la clave ≈ 10 ns. Dentro de la estimación del ADR para H y en el borde alto para el índice. La medida del índice encadena cada llamada con la anterior (latencia, no rendimiento).

## Desviaciones
- Soak aplazado hasta que exista SimCli (decisión del usuario, 2026-12-04). Tampoco hay ejecución corta con semilla fija.
- Sin subagente programador: implementó la propia sesión (`.claude/rules/sesiones.md`, «Sin subagentes por defecto»).
- `/story-readiness` no se había ejecutado antes de `/dev-story`.
- Reglas del manifiesto actualizadas de 2026-12-03c a 2026-12-04b (decisión del usuario); ningún cambio afecta a los criterios ni al alcance.

## Decisiones propias
- `RollPurpose` vive en `RollKey.cs` y es solo el hash, sin fábrica desde texto: los tests lo construyen con `StableHash.OfText`; la forma `<sistema>.<propósito>` y su registro son de la historia 005.
- `WorldSeed.FromText` es la única forma con nombre de derivar la semilla desde el texto (`WorldSeed.cs`).
- El método de la mezcla se llama `SplitMix64.Output(state, index)` y es público, como `XxHash64` (`SplitMix64.cs`).
- Las filas de la tabla dorada posteriores a `partida.fundador` usan `lifecycle.death` (ejemplo del ADR) y propósitos ficticios `prueba.*`; no publican ningún propósito (`KeyedRandomTests.cs`).

## Dependencias
- Depende de: production/stories/azar-determinista/historia-001-hash-estable.md
- Desbloquea: historias 003, 006 y 007 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-04 · **Criterios**: 6 de 6 (aplazados: ninguno) · **Desviaciones**: cerrada **sin soak**, desviación aceptada por el usuario hasta que exista SimCli (bucle-y-hash 012); las demás, en «Desviaciones» · **Evidencias**: `tests/Simulation.Tests/Randomness/SplitMix64Tests.cs` y `KeyedRandomTests.cs`; al cierre, `dotnet build` con 0 advertencias, 485/485 tests y `dotnet format --verify-no-changes` sin cambios; test (59064cc) antes que implementación (9b78291)
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A

**Sugerencias de la revisión**:
1. `Bits(key, index)` recalcula H en cada llamada; el ADR-0005 quiere que muchas tiradas de un sujeto cuesten una sola H (10^7 tiradas: unos 130 ms frente a 30-60 ms estimados). La primera historia de vegetación debería poder obtener la base una vez, sin cambiar valores. (Deuda TD-005.)
2. Test de hilos: una excepción dentro de un `Thread` tumbaría el proceso de tests en vez de hacerlo fallar. (Deuda TD-006.)
3. `KeyedRandom_HasNoWritableField` no detectaría una caché mutable en un campo `readonly`. (Deuda TD-007.)
4. La historia 005, al declarar `partida.fundador`, debe documentar que la palabra `A` es el índice del fundador; la tabla dorada ya lo supone. (La edición de la historia 005 queda para la sesión principal.)

## Decisiones fuera del diseño
- `RollPurpose` es solo el hash, sin fábrica desde texto; la forma `<sistema>.<propósito>` y su registro son de la historia 005 (`RollKey.cs`) · se queda, 2026-12-04
- `WorldSeed.FromText` es la única forma con nombre de derivar la semilla desde el texto (`WorldSeed.cs`) · se queda, 2026-12-04
- `SplitMix64.Output(state, index)` es público, como `XxHash64` (`SplitMix64.cs`) · se queda, 2026-12-04
- Las filas de la tabla dorada posteriores a `partida.fundador` usan `lifecycle.death` y propósitos ficticios `prueba.*`; no publican ningún propósito (`KeyedRandomTests.cs`) · se queda, 2026-12-04
