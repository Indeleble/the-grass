# Historia 001: xxHash64 propio y hash estable de textos

> **Épica**: azar-determinista (`production/epics/azar-determinista.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/dev-azar-001
> **Versión del manifiesto**: 2026-12-04b
> **Última actualización**: 2026-12-04

## Contexto
**Especificación**: `docs/10-sistemas/partida/inicio-y-fin/especificacion.md` (estado: aprobado), regla 1 (la semilla es un texto); criterios de ADR-0005 («Criterios de validación» 1)
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-01 (mismo resultado en cada ejecución)
**Requisitos**: TR-determinismo-001, TR-determinismo-002
**ADR**: ADR-0005 — Azar determinista por clave (estado: aprobado); ADR-0009 D7 — Generación del mapa (estado: aprobado), normalización de la semilla
**Resumen del ADR**: xxHash64 implementado en `Simulation` solo con `ulong`; el mismo hash, con semilla 0, es el hash estable de los textos sobre sus bytes UTF-8, sin normalizar.
**Versión del ADR**: ADR-0005 2026-11-30; ADR-0009 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: xxHash64 propio, solo `ulong`, con vectores oficiales (A-0005); `StableHash` vive en `Simulation` (A-0021 D1, A-0004 nota 2026-12-03); vectores dorados de xxHash64 en los tests (A-0004, A-0005).
- Prohibido: `string.GetHashCode`, `System.Random`, `Random.Shared`, `DateTime`, `Guid.NewGuid`, `Environment.TickCount` (A-0005); `System.Runtime.Intrinsics` y `Vector<T>` (A-0004); `Simulation` no normaliza ni recorta el texto de la semilla (A-0009 D7).
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [x] CA-AZ001-1: GIVEN los vectores oficiales de xxHash64 (entrada vacía, entradas cortas, de más de 32 bytes, con semilla 0 y distinta de 0) THEN coinciden bit a bit. — `XxHash64Tests.Hash_OfficialSanityVector_MatchesBitForBit`
- [x] CA-AZ001-2: GIVEN el mismo texto WHEN se llama a `StableHash.OfText` THEN es el xxHash64 con semilla 0 de sus bytes UTF-8, igual en cualquier cultura. — `StableHashTests.OfText_EmptyText_…`, `OfText_AnyText_…`, `OfText_LongText_…`, `OfText_UnderAnyCulture_IsTheSame`
- [x] CA-AZ001-3: GIVEN un mismo carácter en forma NFC y en NFD THEN los hashes son distintos; GIVEN un texto con espacios al borde THEN no se recortan. — `StableHashTests.OfText_NfcAndNfdForms_HashDifferently`, `OfText_BorderWhitespace_IsNotTrimmed`
- [x] Determinismo: el resultado no depende del orden de bytes de la máquina ni usa intrínsecos. — `XxHash64Tests` (vectores y `Hash_SliceAtUnalignedOffset_…`) y lectura del código: toda palabra se lee con `BinaryPrimitives.Read…LittleEndian`; sin `System.Runtime.Intrinsics`, `Vector<T>` ni `BitConverter`. Sin prueba en una máquina big-endian.
- [x] Rendimiento: sin impacto esperado — se anota el coste medido por hash. — ver Evidencias → Coste

## Notas de implementación
- Namespace `TheGrass.Simulation.Randomness`. Sin el paquete `System.IO.Hashing`: implementación propia (unas 60 líneas).
- Lectura little-endian explícita (`BinaryPrimitives`).

## Fuera de alcance
- Historia 002: claves e índice. La normalización NFC es de la capa de entrada (`Presentation`).

## Archivos
- src/Simulation/Randomness/XxHash64.cs
- src/Simulation/Randomness/StableHash.cs
- tests/Simulation.Tests/Randomness/XxHash64Tests.cs
- tests/Simulation.Tests/Randomness/StableHashTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Randomness/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):

`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~TheGrass.Simulation.Tests.Randomness" --logger "console;verbosity=minimal"`

Tests: `XxHash64Tests` (`Hash_OfficialSanityVector_MatchesBitForBit` ×9, `Hash_SliceAtUnalignedOffset_MatchesOfficialVector` ×3) y `StableHashTests` (`OfText_EmptyText_IsOfficialEmptyVector`, `OfText_AnyText_…` ×3, `OfText_LongText_…` ×3, `OfText_UnderAnyCulture_IsTheSame` ×4, `OfText_NfcAndNfdForms_HashDifferently`, `OfText_BorderWhitespace_IsNotTrimmed` ×3).

```
System.NotImplementedException : The method or operation is not implemented.
   at TheGrass.Simulation.Randomness.XxHash64.Hash(ReadOnlySpan`1 data, UInt64 seed)
System.NotImplementedException : The method or operation is not implemented.
   at TheGrass.Simulation.Randomness.StableHash.OfText(ReadOnlySpan`1 text)
Con error! - Con error: 27, Superado: 0, Omitido: 0, Total: 27
```

**Vectores oficiales**: repositorio `Cyan4973/xxHash`, etiqueta `v0.8.2`, `cli/xsum_sanity_check.c` (`XSUM_XXH64_testdata`, `XSUM_fillTestBuffer`, `PRIME32` y `PRIME64`), descargado el 2026-12-04. La tabla XXH64 cubre longitudes 0, 1, 4, 14 y 222 con semillas 0 y `PRIME32`. No hay vector oficial de la longitud 32 exacta ni de sus vecinas (31, 33): ese borde queda sin verificar contra una fuente ajena.

**Verde final** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --logger "console;verbosity=minimal"` — 283 pasan, 0 fallan (27 de esta historia). `dotnet build --no-incremental`: 0 advertencias, 0 errores. `dotnet format --verify-no-changes`: sin cambios.

**Coste** (2026-12-04, equipo de desarrollo x64, Release, 5 millones de llamadas, dos últimas de tres rondas; medida desechable, no queda en el repositorio): `XxHash64.Hash` de 32 bytes ≈ 8,5 ns; `StableHash.OfText` de un texto de 16 caracteres ≈ 24–39 ns y 40 B de asignación.

## Desviaciones
- Soak aplazado hasta que exista SimCli (decisión del usuario, 2026-12-04). Tampoco hay ejecución corta con semilla fija.
- Sin subagente programador: implementó la propia sesión (`.claude/rules/sesiones.md`, «Sin subagentes por defecto»).
- `/story-readiness` no se había ejecutado antes de `/dev-story`.
- Reglas del manifiesto actualizadas de 2026-12-03c a 2026-12-04b (decisión del usuario); ningún cambio afecta a los criterios ni al alcance.

## Decisiones propias
- `XxHash64` es público y la semilla es un parámetro obligatorio (`XxHash64.cs`).
- `OfText` asigna un arreglo de bytes por llamada; no usa `stackalloc` ni búfer compartido porque los hashes de texto se calculan al cargar (`StableHash.cs`).
- Un texto con un sustituto UTF-16 suelto se codifica como U+FFFD, el comportamiento por defecto de `Encoding.UTF8`; no se rechaza (`StableHash.cs`). Se queda la recomendada (usuario, 2026-12-04).

## Dependencias
- Depende de: production/stories/numeros-exactos/historia-001-ratio-exacto.md (piloto del flujo)
- Condición previa (permiso del usuario, **concedido el 2026-12-04**): crear las carpetas nuevas `src/Simulation/Randomness/` y `tests/Simulation.Tests/Randomness/`.
- Desbloquea: historias 002 y 005 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. — NOT ASSESSED: SimCli no existe; ver Notas de cierre.
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. — N/A, no cambia nada visible.
- [x] /revisar-codigo aprobado. — APPROVED WITH SUGGESTIONS.

## Notas de cierre
**Cerrada**: 2026-12-04 · **Criterios**: 5 de 5 (aplazados: ninguno) · **Veredicto**: NOT ASSESSED (solo el soak); cerrada como `Hecha` por decisión del usuario · **Desviaciones**: sin soak, aceptado por el usuario hasta que exista SimCli (2026-12-04), y las demás de «Desviaciones» · **Evidencias**: tras `git merge main` (b1a7354, con numeros-exactos 004 y 005), `dotnet build --no-incremental` con 0 advertencias y 0 errores, `dotnet test tests/Simulation.Tests` 333 de 333 (incluido el test de arquitectura, sin cambios en su lista de exención) y `dotnet format --verify-no-changes` sin cambios; test (fa36feb) antes que implementación (b58d7b9); sin soak ni capturas
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS, sin cambios obligatorios · **Captura revisada por**: N/A

**Sugerencias de la revisión** (no obligatorias, sin deuda técnica anotada):
1. No hay vector oficial para las longitudes 8, 31, 32 y 33, y el borde `>= 32` solo está probado con 14 y 222 bytes.
2. Dos textos distintos con un sustituto UTF-16 suelto pueden dar el mismo hash; se podría rechazar en la frontera (entrada o validación de `data/`).
3. La historia 002 tendrá que serializar la clave en little-endian explícito y medir esa copia si pesa.

## Decisiones fuera del diseño
Las decisiones menores se enseñarán juntas al usuario al cerrar la épica.
- `XxHash64` es público y la semilla es un parámetro obligatorio (`XxHash64.cs`) · se queda, 2026-12-04
- `OfText` asigna un arreglo de bytes por llamada (`StableHash.cs`) · se queda, 2026-12-04
- Un sustituto UTF-16 suelto se codifica como U+FFFD y no se rechaza (`StableHash.cs`) · se queda, 2026-12-04
