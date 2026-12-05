# Historia 001: `Mm2`, alturas, `GeoRound` y test de arquitectura de la geometría

> **Épica**: geometria-compartida (`production/epics/geometria-compartida.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-geometria-001
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-05

## Contexto
**Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (estado: aprobado), «Precisión» y Parámetros
**Pruebas**: criterios de ADR-0016 (D2; validación 6)
**Requisitos**: TR-trazado-004
**ADR**: ADR-0016 — Geometría compartida (estado: aprobado), D2; ADR-0004 (D5, D6, D10, aprobado)
**Resumen del ADR**: posiciones públicas en `Mm2` (`int32`), alturas en 0,1 mm; los derivados se calculan en `double` con `+ − × ÷` y `Sqrt` y se redondean con una única función con comprobación de rango.
**Versión del ADR**: 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: `Mm2` y `int32` en 0,1 mm; derivados redondeados con `GeoRound`; límites y tolerancias de `data/` convertidos a enteros al cargar.
- Prohibido: `float` o trascendentes en `Simulation.Geometry` (tampoco con otro nombre: `Vector2/3/4`, `Half`, `NFloat`, FMA, intrínsecos, `Vector<T>`…; ni azar, relojes ni hash por proceso: lista completa en el manifiesto); `double` en una interfaz pública.
- Límite: —

## Criterios de aceptación
- [x] CA-GEO001-1: GIVEN un `double` en milímetros WHEN `GeoRound` THEN redondea al entero más cercano, con empates alejándose de cero (regla de empate que ADR-0016 no fija; confirmada por el usuario el 2026-12-05), igual para negativos. — `GeoRoundTests.Value_RoundsToNearestWithTiesAwayFromZero`, `ValueThatRoundsIntoInt32_IsAccepted`
- [x] CA-GEO001-2: `NaN`, infinito o fuera del rango de `int32` lanzan `ArgumentOutOfRangeException` (tipo de excepción confirmado por el usuario el 2026-12-05). — `GeoRoundTests.NotANumberInfiniteOrOutsideInt32_IsRejected`
- [x] CA-GEO001-3: `default(Mm2)` = (0, 0); la igualdad es por componentes. — `GeoRoundTests.DefaultPoint_IsTheOrigin`, `PointsWithTheSameComponents_AreEqual`, `PointsDifferingInAComponent_AreNotEqual`
- [x] CA-GEO001-4: GIVEN `tolerancia_geometrica_m` = 0,001 o menor WHEN se convierte a milímetros THEN es 1 mm como mínimo; un valor negativo o cero lanza `ArgumentOutOfRangeException`. — `GeoRoundTests.PositiveTolerance_ConvertsToWholeMillimetresNeverBelowOne`, `ZeroNegativeOrTooLargeTolerance_IsRejected`
- [x] CA-GEO001-5: el test de arquitectura falla si `Simulation.Geometry` usa `float`, `MathF` o trascendentes de `System.Math`, o expone `double` en una firma pública. — `GeometryArchitectureTests` (real y con violaciones de muestra)
- [x] Determinismo: solo operaciones exactas. — `GeometryArchitectureTests.SimulationGeometry_UsesOnlyExactOperations`
- [x] Rendimiento: sin asignaciones. — `GeoRoundTests.RoundingComparingAndConverting_DoNotAllocate`

## Notas de implementación
- `Mm2(int X, int Z)` de ADR-0016 «Interfaces». Los parámetros llegan tipados; los archivos de `data/` son de las épicas de herramientas y caminos.

## Fuera de alcance
- Historia 002: predicados.

## Archivos
- src/Simulation/Geometry/Mm2.cs
- src/Simulation/Geometry/GeoRound.cs
- src/Simulation/Geometry/GeometryTolerance.cs
- tests/Simulation.Tests/Geometria/GeoRoundTests.cs
- tests/Simulation.Tests/Geometria/GeometryArchitectureTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Geometria/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet build` sin warnings con solo firmas; `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~Simulation.Tests.Geometria" --logger "console;verbosity=minimal"`:
```
GeoRoundTests.DefaultPoint_IsTheOrigin [FAIL]
  System.NotImplementedException  at Mm2.get_X()
GeoRoundTests.Value_RoundsToNearestWithTiesAwayFromZero(value: 2,5, expected: 3) [FAIL]
  System.NotImplementedException  at GeoRound.ToInt32(Double value)
GeometryArchitectureTests.SimulationGeometry_ExposesNoDoubleInPublicSignatures [FAIL]
  System.NotImplementedException  at GeometryRules.PublicDoubles(IEnumerable`1 types)
Con error! - Con error: 68, Superado: 1, Omitido: 0, Total: 69
```
El único que pasa es `SimulationGeometry_HasTypesToCheck`, la guarda contra un filtro vacío (las firmas ya existen). En CA-GEO001-5 el comportamiento pedido es la propia comprobación: `GeometryRules` nace como firma en el propio test y se implementa en el commit verde.
**Verde final** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --logger "console;verbosity=minimal"` — Superado 1751, con error 0. `dotnet build` sin warnings · `dotnet format --verify-no-changes` OK.

**Segundo ciclo (de la revisión):** `DoubleInABaseTypeOrInterface_IsReported` (2 casos) y `DoubleInAProtectedNestedType_IsReported` fallaron con `Assert.Contains() Failure: Item not found in collection` (3 con error, 69 superados) antes de ampliar la comprobación.

## Decisiones propias
- `GeoRound.ToInt32(double)` es `internal`: ningún `double` cruza una interfaz pública. Sin unidad en el nombre porque sirve para milímetros y para alturas en 0,1 mm.
- La tolerancia entra como `Ratio` en metros (`GeometryTolerance.MillimetresFromMetres`), exacta y sin `double` público.
- Entre milímetros enteros, la tolerancia redondea al más cercano, empates alejándose de cero (0,0015 m → 2 mm), y nunca baja de 1 mm. Si no cabe en `int32`, `ArgumentOutOfRangeException`.
- Las alturas no tienen tipo propio: `int32` en 0,1 mm, como en «Interfaces» de ADR-0016.
- La comprobación de arquitectura de la geometría no aplica ninguna exención de `float`, y la de `double` mira miembros visibles (también `protected`), tipos base e interfaces.

## Desviaciones
- Soak aplazado hasta que exista SimCli (decisión del usuario): desviación aceptada.
- Sin subagentes: tests e implementación los escribió la misma sesión (instrucción del usuario).
- `/story-readiness` no consta ejecutado.
- Manifiesto actualizado de 2026-12-03c a 2026-12-04c (reglas de la historia ampliadas). La versión de ADR-0016 coincide.
- En CA-GEO001-5 el comportamiento es la propia comprobación: `GeometryRules` vive en el test y usa de `ForbiddenApiScanner` solo `Scan`, `TypeName`, `MemberName` y `Api`.

## Dependencias
- Depende de: production/stories/numeros-exactos/historia-005-test-arquitectura-numeros.md
- Condición previa (permiso del usuario, **concedido el 2026-12-05**): crear `src/Simulation/Geometry/` y `tests/Simulation.Tests/Geometria/`.
- Desbloquea: historias 002 a 013

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (No ejecutado: no existe SimCli; desviación aceptada.)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: no cambia lo visible.)
- [x] /revisar-codigo aprobado. (APPROVED WITH SUGGESTIONS, sin cambios obligatorios.)

## Notas de cierre
**Cerrada**: 2026-12-05 · **Criterios**: 7 de 7 (aplazados: ninguno) · **Desviaciones**: soak no ejecutado porque no existe SimCli (aceptada por el usuario); `/story-readiness` no ejecutado (aceptado por el usuario) · **Evidencias**: `GeoRoundTests` y `GeometryArchitectureTests`; al cierre, `dotnet build` sin warnings, 1751 de 1751 tests y `dotnet format --verify-no-changes` OK; soak y capturas, ninguno
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS (en la sesión de desarrollo), sin cambios obligatorios. Sugerencias 1 (`GeoRound` internal) y 2 (regla de sin `double` público solo en `Geometry`): las anota la sesión principal como deuda técnica. Sugerencias 3 y 4: descartadas · **Captura revisada por**: N/A
**Veredicto**: COMPLETE WITH NOTES

## Decisiones fuera del diseño
- `GeoRound` redondea los empates alejándose de cero, también en negativos (`GeoRound.cs`) · se queda, 2026-12-05
- `NaN`, infinito o fuera de `int32` lanzan `ArgumentOutOfRangeException` (`GeoRound.cs`) · se queda, 2026-12-05
- `GeoRound.ToInt32(double)` es `internal` y sin unidad en el nombre: sirve para milímetros y para alturas en 0,1 mm (`GeoRound.cs`) · se queda, 2026-12-05
- La tolerancia entra como `Ratio` en metros (`GeometryTolerance.cs`) · se queda, 2026-12-05
- La tolerancia redondea al milímetro más cercano, empates alejándose de cero, nunca baja de 1 mm; cero, negativa o fuera de `int32` lanzan `ArgumentOutOfRangeException` (`GeometryTolerance.cs`) · se queda, 2026-12-05
- Las alturas no tienen tipo propio: `int32` en 0,1 mm · se queda, 2026-12-05
- La comprobación de arquitectura de la geometría no exime ningún `float`, y la de `double` mira miembros visibles (también `protected`), tipos base e interfaces (`GeometryArchitectureTests.cs`) · se queda, 2026-12-05
