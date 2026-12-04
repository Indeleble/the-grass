# Historia 014: Cantidades y `Ratio` comparables

> **Épica**: numeros-exactos (`production/epics/numeros-exactos.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/dev-numeros-014
> **Versión del manifiesto**: 2026-12-03d
> **Última actualización**: 2026-12-04

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), sección «Pendiente de arquitectura»; la historia sale de `/revisar-codigo` de la historia 002 (2026-12-04) y de la decisión del usuario de ese día.
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-09 (aritmética exacta; aquí solo el orden de los tipos)
**Requisitos**: TR-determinismo-004
**ADR**: ADR-0004 — Cantidades exactas y números deterministas (estado: aprobado); ADR-0021 D1 (estado: aprobado)
**Resumen del ADR**: cantidades en `long` por magnitud y factores como `Ratio`, en `TheGrass.ModApi.Numerics`; aritmética `checked` con intermedios en 128 bits.
**Versión del ADR**: ADR-0004 2026-11-30; ADR-0021 2026-12-03
**Ensamblado**: ModApi
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: aritmética `checked`; intermedios en 128 bits.
- Prohibido: `float`, `MathF`, `double` para comparar; Godot; `DateTime`, `Random`.
- Límite: sin presupuesto propio.

## Criterios de aceptación
*Motivo (revisión de la historia 002): sin `IComparable<T>`, `list.Sort()`, `OrderBy(x => x)` o `Max()` sin selector compilan y lanzan `InvalidOperationException` al ejecutarse.*
- [x] CA-N014-1: GIVEN `Volume`, `Mass`, `WaterVolume` y `Duration` THEN cada una implementa `IComparable<T>` con el mismo orden que sus operadores `<` y `>`; `CompareTo` de dos valores iguales da 0.
- [x] CA-N014-2: GIVEN una lista de cada magnitud con negativos, cero y los extremos de `long` WHEN se llama a `Sort()` sin comparador, a `OrderBy(x => x)` y a `Max()` sin selector THEN no lanzan y el resultado es el orden del valor en la unidad mínima.
- [x] CA-N014-3: GIVEN `Ratio` THEN implementa `IComparable<Ratio>` comparando el valor exacto en `Int128` (sin `double`); GIVEN 1/3 y 333.333.333/1.000.000.000 THEN 1/3 es mayor; GIVEN 2/4 y 1/2 THEN `CompareTo` da 0; GIVEN `default(Ratio)` y 0/5 THEN `CompareTo` da 0; GIVEN fracciones con numeradores y denominadores cerca de `long.MaxValue` THEN no desborda.
- [x] CA-N014-4 (sin cambios de comportamiento): los tests de las historias 001, 002 y 012 pasan sin modificarse.
- [x] Determinismo: ordenar la misma lista desordenada de dos formas distintas da el mismo resultado.
- [x] Rendimiento: sin impacto esperado — una comparación de `long`, o un producto en `Int128` para `Ratio`.

## Notas de implementación
- No se implementa la interfaz no genérica `IComparable`; basta la genérica, que usa `Comparer<T>.Default`.
- Excepciones: ninguna nueva. Formatos: no hay parseo. `default`: el de cada tipo ya fijado (0 en su unidad; 0/1 en `Ratio`).

## Fuera de alcance
- Negación, `Zero`, producto por `Ratio` y suma de colecciones (decisión del usuario, 2026-12-04: cuando una historia los pida).
- La lista dorada de la superficie de `ModApi` (historia 011), que deberá incluir estas interfaces.

## Archivos
- src/ModApi/Numerics/Volume.cs
- src/ModApi/Numerics/Mass.cs
- src/ModApi/Numerics/WaterVolume.cs
- src/ModApi/Numerics/Duration.cs
- src/ModApi/Numerics/Ratio.cs
- tests/Simulation.Tests/Numerics/ComparableTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Numerics/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~Numerics.ComparableTests" --logger "console;verbosity=minimal"` (con solo las firmas; `CompareTo` y los operadores de `Ratio` lanzan `NotImplementedException`). Tests: `CompareTo_Magnitude_AgreesWithItsOperators`, `DefaultComparer_Magnitude_OrdersByAmountInTheSmallestUnit`, `CompareTo_Ratio_OrdersByExactValue`, `CompareTo_RatiosOfTheSameValue_ReturnsZero`, `CompareTo_DefaultRatioAndConstructedZero_ReturnsZero`, `Operators_Ratio_AgreeWithCompareTo`, `Sort_Ratios_OrdersByExactValue`, `Sort_SameMagnitudesInTwoStartingOrders_GivesTheSameResult`, `Sort_SameRatiosInTwoStartingOrders_GivesTheSameResult`.
```
System.InvalidOperationException : Failed to compare two elements in the array.
---- System.NotImplementedException : The method or operation is not implemented.
   at TheGrass.ModApi.Numerics.Ratio.CompareTo(Ratio other)
System.NotImplementedException : The method or operation is not implemented.
Con error! - Con error:    64, Superado:     0, Omitido:     0, Total:    64
```
**Verde final** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests` — 189 pasan, 0 fallan. `dotnet build` con 0 advertencias; `dotnet format --verify-no-changes` sin cambios.
Cobertura (`ComparableTests`): CA-N014-1 `CompareTo_Magnitude_AgreesWithItsOperators`; CA-N014-2 `DefaultComparer_Magnitude_OrdersByAmountInTheSmallestUnit`; CA-N014-3 `CompareTo_Ratio_OrdersByExactValue`, `CompareTo_RatiosOfTheSameValue_ReturnsZero`, `CompareTo_DefaultRatioAndConstructedZero_ReturnsZero`, `Sort_Ratios_OrdersByExactValue`, `Operators_Ratio_AgreeWithCompareTo`; CA-N014-4 `QuantityTests`, `RatioTests` y `RatioDefaultTests` sin modificar; determinismo `Sort_SameMagnitudesInTwoStartingOrders_GivesTheSameResult` y `Sort_SameRatiosInTwoStartingOrders_GivesTheSameResult`. Rendimiento: por inspección del código, sin medición.

**Desviaciones y decisiones propias**:
- Añadir `<`, `>`, `<=` y `>=` a `Ratio` (decisión del usuario, 2026-12-04). El analizador CA1036 (warning como error) los exige a un tipo con `IComparable<T>` y la historia no los nombraba (`src/ModApi/Numerics/Ratio.cs`). La alternativa era suprimir la regla. Amplían la superficie de `ModApi`: la historia 011 debe incluirlos.
- Implementada por la propia sesión, sin `godot-csharp-specialist` (`.claude/rules/sesiones.md`, sin subagentes por defecto).
- Sin refactor: no hizo falta.
- Sin `/soak-test`: solo cambia tipos de `ModApi`, no el estado de la simulación, y SimCli aún no existe.

## Dependencias
- Depende de: production/stories/numeros-exactos/historia-002-cantidades-por-magnitud.md y production/stories/numeros-exactos/historia-012-ratio-default-cero.md
- Va antes que: cualquier historia que ordene cantidades o fracciones (la primera prevista, numeros-exactos 003)

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Sin soak: SimCli aún no existe; desviación aceptada por el usuario.)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: no cambia lo visible.)
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-04 · **Criterios**: 6 de 6 (aplazados: ninguno) · **Desviaciones**: sin `/soak-test` hasta que exista SimCli (aceptada por el usuario, 2026-12-04) · **Evidencias**: `tests/Simulation.Tests/Numerics/ComparableTests.cs`; `dotnet test tests/Simulation.Tests` 189 de 189; `dotnet build --no-incremental` con 0 advertencias; `dotnet format --verify-no-changes` sin cambios; test (068d832) antes que implementación (f20c154). Sin soak ni capturas.
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS (2026-12-04), sin cambios obligatorios. Sugerencia 1 (helper en el test): no se aplica. Sugerencia 2 (la historia 011 debe citar la 014): la hace la sesión principal; pendiente. · **Captura revisada por**: N/A

## Decisiones fuera del diseño
- `Ratio` expone `<`, `>`, `<=` y `>=`, exigidos por CA1036 (`src/ModApi/Numerics/Ratio.cs`); amplían la superficie de `ModApi` y la historia 011 debe incluirlos · se queda, 2026-12-04
