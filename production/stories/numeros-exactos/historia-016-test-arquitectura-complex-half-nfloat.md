# Historia 016: El test de arquitectura cierra `Complex`, `Half`, `NFloat`, los logaritmos de `BigInteger` y otras puertas al reloj, al azar y al hash

> **Épica**: numeros-exactos (`production/epics/numeros-exactos.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M (era S; ampliada por decisión del usuario, 2026-12-04)
> **Rama**: sesion/dev-numeros-016
> **Versión del manifiesto**: 2026-12-04b
> **Última actualización**: 2026-12-04

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), sección «Pendiente de arquitectura»; criterios de ADR-0004 (D5, D6, pauta «Test de arquitectura»)
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-35b (comparación exacta, no en coma flotante)
**Requisitos**: TR-determinismo-001, TR-determinismo-003
**ADR**: ADR-0004 — Cantidades exactas y números deterministas (estado: aprobado); ADR-0005 — Azar determinista por clave (estado: aprobado, versión 2026-11-30)
**Resumen del ADR**: las funciones trascendentes del sistema no son reproducibles entre equipos. Quedan tipos de .NET que llegan a ellas, o que no son deterministas, sin que el test los vea (sugerencia 1 de la revisión de la historia 015; decisión del usuario, 2026-12-04).
**Versión del ADR**: 2026-11-30
**Ensamblado**: Simulation y ModApi (solo el test)
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: test sin `float`, `MathF`, miembros prohibidos de `System.Math`, intrínsecos ni `Vector<T>` (metadatos e IL), con la única lista cerrada del caudal.
- Prohibido: ampliar la lista de exención sin decisión del usuario.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [x] CA-N016-1: GIVEN un campo, un parámetro o una variable local de tipo `System.Numerics.Complex`, `System.Half` o `System.Runtime.InteropServices.NFloat` THEN se detecta cada uno. — `WideNumericType_IsReportedAsFieldParameterAndLocal`
- [x] CA-N016-2: GIVEN llamadas a miembros de esos tres tipos (por ejemplo `Complex.Exp`, `Half.Sin`, `NFloat.Pow`) THEN se detectan. — `CallToWideNumericMember_IsReported`
- [x] CA-N016-3: GIVEN llamadas a `BigInteger.Log` y `BigInteger.Log10` THEN se detectan; GIVEN otros usos de `BigInteger` THEN no se marcan. — `BigIntegerLogarithm_IsReported`, `OtherBigIntegerMembers_AreNotReported`
- [x] CA-N016-4: GIVEN `TheGrass.Simulation` y `TheGrass.ModApi` THEN no hay ningún hallazgo, y la lista de exención sigue vacía. — `Simulation_HasNoForbidden*`, `ModApi_HasNoForbidden*`, `ProductionExemptionList_IsEmpty`
- [x] CA-N016-5: GIVEN usos de `DateTimeOffset`, `Stopwatch`, `TimeProvider` y `System.Security.Cryptography.RandomNumberGenerator` THEN se detecta cada uno. — `ForbiddenClockOrRandomCall_IsReported`, `OtherClockOrRandomField_IsReported`
- [x] CA-N016-6: GIVEN llamadas al hash de textos vía `StringComparer.GetHashCode` y `EqualityComparer<string>.GetHashCode`, y usos de `System.HashCode`, THEN se detectan; GIVEN un `StringComparer.Ordinal` usado en un diccionario o el código que genera el compilador en un `record` THEN no se marcan. — `StringHashThroughComparer_IsReported`, `StringHashInsideCompilerEmittedMethod_IsReported`, `RecordHashingItsStringItself_IsReported`, `HashCodeUse_IsReported`, `ComparerUseThatHashesNoTextItself_IsNotReported`, `RecordWithStringMember_IsNotReported`
- [x] Rendimiento: sin impacto esperado — solo tests.

## Notas de implementación
- Se amplía el comprobador de las historias 005 y 015; sin dependencias nuevas.
- Los tres tipos se prohíben enteros; de `BigInteger`, solo `Log` y `Log10`.
- Las puertas de CA-N016-5 y 016-6 vienen de la sugerencia 1 de la revisión de la 006 (decisión del usuario, 2026-12-04). `DateTimeOffset`, `Stopwatch`, `TimeProvider` y `RandomNumberGenerator` se prohíben enteros, como `DateTime` y `Random` en la 006. (confirmado por el usuario, 2026-12-05: System.HashCode se prohíbe entero, porque su semilla cambia en cada proceso con cualquier tipo)
- El almacén exento del caudal no admite nada de esto.
- De paso, los comentarios del comprobador y de los fixtures que citan solo ADR-0004 D5/D6 pasan a decir que la lista es más amplia (sugerencia 2 de la revisión de la 015).

## Fuera de alcance
- Separar por familias la clase de tests y los fixtures (sugerencia 3 de la revisión de la 015).
- Cambiar ADR-0004 o el manifiesto.

## Archivos
- tests/Simulation.Tests/Arquitectura/ForbiddenApiScanner.cs
- tests/Simulation.Tests/Arquitectura/ForbiddenNumericFixtures.cs
- tests/Simulation.Tests/Arquitectura/ForbiddenNumericApiTests.cs
- tests/Simulation.Tests/Arquitectura/ForbiddenClockAndRandomTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Arquitectura/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~Arquitectura.Forbidden" --logger "console;verbosity=minimal"` → `Con error: 35, Superado: 154, Total: 189`. Los 35 fallos son aserciones `Assert.Contains() Failure`:
- CA-N016-1: `WideNumericType_IsReportedAsFieldParameterAndLocal` (Complex, Half, NFloat)
- CA-N016-2: `CallToWideNumericMember_IsReported` (ComplexExp, HalfSin, NFloatPow)
- CA-N016-3: `BigIntegerLogarithm_IsReported` (Natural, WithBase, Decimal, DelegateToLog10)
- CA-N016-5: `ForbiddenClockOrRandomCall_IsReported` (OffsetNow, StopwatchTimestamp, ProviderTimestamp, CryptoInteger), `OtherClockOrRandomField_IsReported` (4)
- CA-N016-6: `StringHashThroughComparer_IsReported` (6), `StringHashInsideCompilerEmittedMethod_IsReported` (2), `RecordHashingItsStringItself_IsReported`, `HashCodeUse_IsReported` (2)
- Almacén exento: `ExemptType_MayNotUseBannedNumerics` (Level, Logarithm, Stamp, Mix, Key ×2)

```
Assert.Contains() Failure: Item not found in collection
Collection: []
Not found:  ForbiddenUse { TypeName = TheGrass.Simulation.Tests.Arquitectura.HashCodeFixture, MemberName = Combine, Kind = Instruction, Api = System.HashCode }
```
Los tests «no se marca» (`OtherBigIntegerMembers_AreNotReported`, `ComparerUseThatHashesNoTextItself_IsNotReported`, `Simulation`/`ModApi` sin hallazgos, lista de exención vacía) pasan ya antes de implementar: son guardas.
**Verde final** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --logger "console;verbosity=minimal"` → `Con error: 0, Superado: 559, Omitido: 0, Total: 559`. `dotnet build` sin warnings (0 advertencias, 0 errores) y `dotnet format --verify-no-changes` sin cambios. `Simulation` y `ModApi` no tienen hallazgos; `src/` no se ha tocado.
Soak: no aplica; la historia solo añade tests y no cambia la simulación.
Refactor: no hace falta (el de `ForbiddenApiScanner.cs`, deuda, queda fuera).

**Desviaciones**:
- Implementada en la sesión, sin subagentes (`.claude/rules/sesiones.md`, ahorro de tokens).
- La rama es la de sesión (`sesion/dev-numeros-016`).

**Decisiones propias**:
- (confirmado por el usuario, 2026-12-05: System.HashCode se prohíbe entero) (ya en las notas).
- Solo se deja pasar el `GetHashCode` marcado `[CompilerGenerated]` (el de los `record`); las lambdas y funciones locales, que también llevan el atributo, sí se miran.
- `StringComparer.GetHashCode` se prohíbe en sus dos sobrecargas con argumento (`string` y `object`); el hash del propio comparador (`object.GetHashCode()`) no se marca.
- `EqualityComparer<T>` solo se marca cuando `T` es exactamente `string`; nombre del hallazgo: `System.Collections.Generic.EqualityComparer<System.String>.GetHashCode`.
- De `BigInteger`, solo `Log` (sus dos sobrecargas) y `Log10`; `Log2` entero sigue permitido.

## Dependencias
- Depende de: production/stories/numeros-exactos/historia-015-test-arquitectura-huecos-double-y-vectores.md; historia-006-test-arquitectura-azar-y-referencias.md (comparten el comprobador)
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. — N/A: solo tests.
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. — N/A: nada visible.
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-04 · **Criterios**: 6 de 6 y rendimiento (aplazados: ninguno) · **Desviaciones**: ninguna bloqueante; sin soak (la historia solo añade tests); implementada sin subagentes y en la rama de sesión · **Evidencias**: tras `git merge main` (986a52a), `dotnet build` sin warnings, `dotnet test tests/Simulation.Tests` 674 de 674 (559 en la rama antes de traer `main`) y `dotnet format --verify-no-changes` sin cambios; sin hallazgos en el código nuevo de `src/Simulation`; test (12c9104) antes que implementación (a54eedd); sin soak ni capturas
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A

Sugerencias de la revisión (anotadas como deuda):
1. Sin detectar: el hash de un texto vía `IEqualityComparer<string>` o `IEqualityComparer` (aunque sea `StringComparer.Ordinal`), y `GetHashCode()` sobre una tupla o un record con textos. (TD-021)
2. `AsksTheTextEqualityComparerForAHash` vive en `ReceiverTracker`: separarlo al refactorizar el fichero. (TD-022)
3. En `StorageWithBannedNumericsFixture.Logarithm`, `Flow.X.CompareTo(0)` solo evita CA1822; `Level.GetHashCode()` sería más claro. (TD-023)

## Decisiones fuera del diseño
- `System.HashCode` se prohíbe entero, porque su semilla cambia en cada proceso (`ForbiddenApiScanner.cs`) · se queda, 2026-12-04 (confirmada la recomendada)
- Solo se deja pasar el `GetHashCode` marcado `[CompilerGenerated]` (el de los `record`); lambdas y funciones locales sí se miran (`ForbiddenApiScanner.cs`) · se queda, 2026-12-04
- `StringComparer.GetHashCode` se prohíbe en sus dos sobrecargas con argumento; el hash del propio comparador no se marca (`ForbiddenApiScanner.cs`) · se queda, 2026-12-04
- `EqualityComparer<T>` solo se marca cuando `T` es exactamente `string` (`ForbiddenApiScanner.cs`) · se queda, 2026-12-04
- De `BigInteger`, solo `Log` y `Log10`; `Log2` entero sigue permitido (`ForbiddenApiScanner.cs`) · se queda, 2026-12-04
