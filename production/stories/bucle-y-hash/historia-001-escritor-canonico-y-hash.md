# Historia 001: Escritor canónico y hash por sistema

> **Épica**: bucle-y-hash (`production/epics/bucle-y-hash.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-bucle-001
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-04 (/story-done, sesión sin ventana dev-bucle-001)

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), regla 10 (mismo resultado)
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-13, CA-20 (el hash que comparan)
**Requisitos**: TR-determinismo-006
**ADR**: ADR-0002 — Bucle, fases, orden y hash (estado: aprobado), D11; ADR-0004 D10; ADR-0005 (xxHash64)
**Resumen del ADR**: enteros little-endian de ancho fijo, `double` por sus bits (NaN e infinito son error), textos como longitud y UTF-8, colecciones con su número delante; xxHash64 por sistema y total en orden ordinal del identificador.
**Versión del ADR**: ADR-0002 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: todo sistema con estado implementa `IHashableState` con test de doble ejecución; sistemas por ID ordinal; escritor canónico; xxHash64 por sistema y total.
- Prohibido: recorrer `Dictionary`/`HashSet` sin ordenar; meter presentación en el hash; `float`, relojes, azar con estado, `System.HashCode` y `string.GetHashCode` (tampoco vía `StringComparer` o `EqualityComparer<string>`), según el test de arquitectura (nota 2026-12-04 de ADR-0004).
- Límite: sin presupuesto propio; se anota el coste por MB.

## Criterios de aceptación
- [x] CA-B001-1: GIVEN una secuencia fija con `long`, `int`, `byte`, `bool`, `Int128`, `double` (incluido −0), texto y recuento THEN los bytes y el xxHash64 coinciden con vectores dorados; −0 y 0 dan hashes distintos. — `FixedSequence_MatchesGoldenBytesAndHash`
- [x] CA-B001-2: GIVEN sistemas falsos registrados en distinto orden THEN el hash total combina (identificador, hash) en orden ordinal y es el mismo; cambiar un valor de un sistema cambia su hash y el total, y no el de los demás. — `Compute_TwoSystems_MatchesGoldenHashes`, `Compute_AnyRegistrationOrder_CombinesInOrdinalOrder`, `Compute_OneValueChanged_ChangesOnlyThatSystemAndTheTotal`
- [x] CA-B001-3 (tipos y parseo): NaN o infinito → `ArgumentException`; texto `null` → `ArgumentNullException`; recuento negativo → `ArgumentOutOfRangeException`; identificador de sistema repetido o vacío → `InvalidOperationException` / `ArgumentException`; texto vacío válido (longitud 0). `Int128` se escribe como dos `long`, primero el bajo; la longitud del texto es un `int32` de bytes. (confirmado por el usuario, 2026-12-05: excepciones, orden de las mitades y ancho de la longitud) — `Write_NonFiniteDouble_ThrowsAndWritesNothing`, `Write_NullText_ThrowsAndWritesNothing`, `WriteCount_Negative_ThrowsAndWritesNothing`, `Constructor_RepeatedId_Throws`, `Constructor_EmptyId_Throws`, `Write_EmptyText_WritesLengthZero`, `Write_NegativeInt128_WritesTwosComplementHalves`
- [x] Determinismo: independiente de la cultura y del orden de bytes de la máquina. — `FixedSequence_UnderAnotherCulture_MatchesGoldenHash`; bytes dorados escritos con `BinaryPrimitives` little-endian (no se ha ejecutado en una máquina big-endian)

## Notas de implementación
- Namespace `TheGrass.Simulation.Hashing` para el escritor; `IHashableState` según las firmas de ADR-0002. Reutiliza el xxHash64 de la épica azar-determinista (si hace falta, por bloques).

## Fuera de alcance
- Historia 011: cuándo se calcula. El lector canónico: comandos, historia 013.

## Archivos
- src/Simulation/Hashing/ICanonicalWriter.cs
- src/Simulation/Hashing/CanonicalWriter.cs
- src/Simulation/Hashing/IHashableState.cs
- src/Simulation/Hashing/StateHasher.cs
- tests/Simulation.Tests/Hashing/CanonicalWriterTests.cs
- tests/Simulation.Tests/Hashing/StateHasherTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Hashing/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~Simulation.Tests.Hashing"`, con solo las firmas (`CanonicalWriterTests`, `StateHasherTests`):
```
System.NotImplementedException : The method or operation is not implemented.
Con error! - Con error: 32, Superado: 0, Omitido: 0, Total: 32
```
En los tests que esperan otra excepción: `Actual: typeof(System.NotImplementedException)`.
**Verde final** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests` — 781 pasan, 0 fallan · `dotnet build` sin warnings · `dotnet format --verify-no-changes` OK.
**Coste por MB** (manifiesto): ~0,24 ms/MB (≈ 4 GB/s) en Release, escribiendo 64 MB de `long` uno a uno y calculando el hash por sistema y total; medido con un test temporal que no se guarda, en la máquina de desarrollo, con el búfer ya crecido.

## Decisiones propias
- `Write(ReadOnlySpan<byte>)` escribe los bytes tal cual, sin longitud (quien la necesite usa `WriteCount`). (confirmado por el usuario, 2026-12-05)
- Un texto con un sustituto UTF-16 suelto es error (`ArgumentException`), para que dos textos distintos no den los mismos bytes. (confirmado por el usuario, 2026-12-05)
- Total = xxHash64 de: número de sistemas y, por sistema en orden ordinal, identificador y hash (como `long`). Semilla 0 en todos los hashes. (confirmado por el usuario, 2026-12-05)
- `StateHasher` recibe los sistemas en el constructor y valida allí los identificadores; el identificador se lee una sola vez. Reutiliza un búfer en memoria por sistema.
- Nombres añadidos a los de ADR-0002: `CanonicalWriter` (`WrittenBytes`, `ComputeHash`, `Reset`), `StateHasher.Compute`, `StateHash`, `SystemHash`; namespace `TheGrass.Simulation.Hashing` (según la historia).

## Desviaciones
- `/soak-test` aplazado hasta que exista SimCli (decisión del usuario, 2026-12-04).
- Manifiesto actualizado de 2026-12-03c a 2026-12-04c (opción (a)): las reglas de hash no cambian; solo se precisa «Prohibido». Criterios y alcance, sin cambios.
- Implementada por la propia sesión, sin subagente (regla de ahorro de tokens de las sesiones en paralelo).

## Dependencias
- Depende de: production/stories/azar-determinista/historia-001-hash-estable.md
- Condición previa (permiso del usuario, concedido el 2026-12-04): crear las carpetas nuevas `src/Simulation/Hashing/` y `tests/Simulation.Tests/Hashing/`.
- Desbloquea: production/stories/comandos/historia-012-huella-de-confirmacion.md y historia-013-codecs-y-hash-de-la-cola.md; historia 011 de esta épica; épica entidades

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. — **Desviación aceptada**: aplazado hasta que exista SimCli.
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. — N/A, no cambia lo visible.
- [x] /revisar-codigo aprobado. — APPROVED WITH SUGGESTIONS.

## Notas de cierre
**Cerrada**: 2026-12-04 · **Criterios**: 4 de 4 (aplazados: ninguno) · **Desviaciones**: soak aplazado hasta que exista SimCli (aceptado por el usuario) · **Evidencias**: tras `git merge main`, `dotnet build` sin warnings, `dotnet test tests/Simulation.Tests` 926 pasan y 0 fallan, `dotnet format --verify-no-changes` OK; test (d3efe51) antes que implementación (a138d06); soak N/A hasta SimCli; sin capturas
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS, sin cambios obligatorios · **Captura revisada por**: N/A
**Veredicto**: COMPLETE WITH NOTES

### Sugerencias de la revisión (notas, sin implementar)
1. `CanonicalWriter` guarda en memoria todo el estado de cada sistema y conserva el búfer del mayor. Con la rejilla del terreno conviene el hash por bloques, lo que exige ampliar `XxHash64`.
2. El coste medido (~0,24 ms/MB) es escribiendo `long` uno a uno. El objetivo de la rejilla (ADR-0008) se mide en su historia, escribiendo bloques de bytes.
3. El comentario de `Write(ReadOnlySpan<byte>)` debería decir que los bytes han de venir ya en little-endian.
4. Un identificador de sistema con UTF-16 inválido falla en `Compute`, no en el constructor.

## Decisiones fuera del diseño
Se quedan con la recomendada (usuario, 2026-12-04); se enseñarán juntas al cerrar la épica.
- Excepciones por entrada no válida, `Int128` como dos `long` (primero el bajo) y longitud del texto como `int32` de bytes (CA-B001-3; `CanonicalWriter.cs`, `StateHasher.cs`) · se queda, 2026-12-04
- `Write(ReadOnlySpan<byte>)` escribe los bytes tal cual, sin longitud (`CanonicalWriter.cs`) · se queda, 2026-12-04
- Un texto con un sustituto UTF-16 suelto es error (`CanonicalWriter.cs`) · se queda, 2026-12-04
- Composición del hash total y semilla 0 en todos los hashes (`StateHasher.cs`, `CanonicalWriter.cs`) · se queda, 2026-12-04
- `StateHasher` recibe y valida los sistemas en el constructor, lee el identificador una sola vez y reutiliza un búfer (`StateHasher.cs`) · se queda, 2026-12-04
