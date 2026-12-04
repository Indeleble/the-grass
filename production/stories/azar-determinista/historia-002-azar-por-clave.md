# Historia 002: `KeyedRandom`: clave de forma fija e índice con SplitMix64

> **Épica**: azar-determinista (`production/epics/azar-determinista.md`)
> **Estado**: En curso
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
- [ ] CA-AZ002-1: GIVEN los vectores oficiales de SplitMix64 THEN la mezcla de índice coincide bit a bit.
- [ ] CA-AZ002-2: GIVEN una tabla dorada de (texto de semilla, propósito, sujeto, índice) → 64 bits, con `partida.fundador` primero THEN coincide bit a bit; cambiarla exige un ADR.
- [ ] CA-AZ002-3: GIVEN las mismas claves pedidas en orden directo, inverso y desde varios hilos THEN dan los mismos valores.
- [ ] CA-AZ002-4: GIVEN dos claves que solo difieren en una palabra, el propósito, la semilla o el índice THEN los valores difieren (en la muestra del test).
- [ ] Determinismo: `KeyedRandom` es inmutable; no hay estado que guardar.
- [ ] Rendimiento: se mide y anota el coste de H y del índice (ADR-0005, criterio 10); sin presupuesto aprobado.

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

## Dependencias
- Depende de: production/stories/azar-determinista/historia-001-hash-estable.md
- Desbloquea: historias 003, 006 y 007 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
