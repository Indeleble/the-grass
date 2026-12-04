# Historia 012: `default(Ratio)` vale 0/1

> **Épica**: numeros-exactos (`production/epics/numeros-exactos.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/dev-numeros-012
> **Versión del manifiesto**: 2026-12-03d
> **Última actualización**: 2026-12-04

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), sección «Pendiente de arquitectura»; la historia es transversal y sus criterios salen de la decisión del usuario del 2026-12-03 y de ADR-0004 (D3, D4)
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-09 (aritmética exacta; aquí solo la pieza `Ratio`)
**Requisitos**: TR-determinismo-004
**ADR**: ADR-0004 — Cantidades exactas y números deterministas (estado: aprobado); ADR-0021 D1 (estado: aprobado)
**Resumen del ADR**: un factor no entero es un `Ratio` de dos `long`, reducido y con denominador positivo; el tipo vive en `TheGrass.ModApi.Numerics`.
**Versión del ADR**: ADR-0004 2026-11-30; ADR-0021 2026-12-03
**Ensamblado**: ModApi
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: factores no enteros como `Ratio`; aritmética `checked` con intermedios en 128 bits; `Ratio` vive en `TheGrass.ModApi.Numerics`, una sola implementación que usa `Simulation`.
- Prohibido: `float` y `MathF`; Godot; `DateTime`, `Random`.
- Límite: sin presupuesto propio.

## Criterios de aceptación
*Decisión del usuario, 2026-12-03: `default(Ratio)` vale 0/1 guardando el denominador desplazado (denominador − 1), sin cambiar la API pública ni el comportamiento de los tests de la historia 001.*
- [x] CA-N012-1: GIVEN `default(Ratio)`, y también un elemento de un array recién creado o un campo sin asignar, THEN `Numerator` = 0 y `Denominator` = 1, y `FloorOf` de cualquier `long` (incluidos `long.MinValue` y `long.MaxValue`) devuelve 0 sin excepción. — `RatioDefaultTests`: `Default_IsZeroOverOne`, `NewArrayElement_IsZeroOverOne`, `UnassignedField_IsZeroOverOne`, `Default_FloorOfAnyAmount_ReturnsZero`
- [x] CA-N012-2: GIVEN `default(Ratio)` y `new Ratio(0, 5)` THEN son iguales (`==`, `Equals`) y tienen el mismo `GetHashCode`. — `Default_EqualsConstructedZero`
- [x] CA-N012-3 (sin cambios de comportamiento): los tests de la historia 001 pasan sin modificarse; denominador 0 sigue lanzando `ArgumentException`; (`long.MinValue`, −2) sigue valiendo y (1, `long.MinValue`) sigue lanzando `OverflowException`; el denominador `long.MaxValue` se conserva. — `RatioTests` sin cambios (incluido `Constructor_ZeroDenominator_Throws`); `Constructor_LargestDenominator_IsPreserved`, `Constructor_MinValueOverMinusTwo_IsStillValid`, `Constructor_OneOverMinValue_ThrowsOverflowException`
- [x] CA-N012-4 (parseo, sin cambios): `ParseDecimal` sigue rechazando negativos (`"-0.25"`, decisión del usuario), `+`, espacios, coma, exponente, `".5"`, `"5."` y `"1.2.3"` con `FormatException`; lo que no cabe en `long`, `OverflowException`. — `ParseDecimal_RejectedForm_ThrowsFormatException`; `RatioTests.ParseDecimal_DoesNotFitInLong_ThrowsOverflowException`
- [x] CA-N012-5 (suelo negativo exacto; sugerencia 1 de `/revisar-codigo` de la historia 001, 2026-12-04): GIVEN `Ratio(1, 3)` WHEN `FloorOf(-3)` THEN −1 (y no −2: el suelo solo baja cuando el producto no es múltiplo exacto). Las sugerencias 2 y 3 de esa revisión las cubren CA-N012-4 y CA-N012-3. — `FloorOf_ExactNegativeProduct_DoesNotStepDown`
- [x] Rendimiento: sin impacto esperado — una suma al leer el denominador. — por inspección, sin medición

## Notas de implementación
- El campo guarda `denominador − 1`; la propiedad `Denominator` lo devuelve sumando 1. La igualdad generada del `record struct` sigue valiendo porque el valor guardado es único para cada fracción reducida.
- La API pública (constructor, `Numerator`, `Denominator`, `ParseDecimal`, `FloorOf`) no cambia.
- Es un cambio funcional: primero el test en rojo (hoy `FloorOf` sobre `default` lanza `DivideByZeroException` y `Denominator` es 0).
- El denominador desplazado es un detalle de memoria: quien exporte o haga hash de un `Ratio` escribe `Numerator` y `Denominator`.

## Fuera de alcance
- Admitir negativos en `ParseDecimal`. Historia 003: acumulador racional.

## Archivos
- src/ModApi/Numerics/Ratio.cs
- tests/Simulation.Tests/Numerics/RatioDefaultTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Numerics/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~RatioDefaultTests" --logger "console;verbosity=minimal"` (2026-12-04, build sin warnings)
```
Default_IsZeroOverOne, NewArrayElement_IsZeroOverOne, UnassignedField_IsZeroOverOne
  Assert.Equal() Failure: Values differ   Expected: Tuple (0, 1)   Actual: Tuple (0, 0)
Default_FloorOfAnyAmount_ReturnsZero (long.MinValue, -1, 0, 1, long.MaxValue)
  System.DivideByZeroException : Attempted to divide by zero.   (Ratio.FloorOf)
Default_EqualsConstructedZero
  Assert.True() Failure   Expected: True   Actual: False
Con error: 9, Superado: 13, Omitido: 0, Total: 22
```
Los 13 que ya pasan son guardas de comportamiento que no cambia (CA-N012-3, CA-N012-4 y CA-N012-5): protegen la implementación, no prueban nada nuevo.
**Verde final** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --logger "console;verbosity=minimal"` (2026-12-04): 44 pasan, 0 fallan, 0 omitidos. `dotnet build`: 0 advertencias, 0 errores. `dotnet format --verify-no-changes`: sin cambios. Commits: test `0190a09` → feat `5e2b724`; sin refactor (no hacía falta).

**Desviaciones** (/dev-story, 2026-12-04):
- Sin soak: `tools/SimCli` aún no existe (decisión del usuario del 2026-12-04: cerrar sin soak hasta entonces).
- Implementada por la propia sesión en paralelo, sin subagente (`.claude/rules/sesiones.md`, «Sin subagentes por defecto»).
- Manifiesto actualizado de 2026-12-03c a 2026-12-03d (decisión del usuario) y regla de `ModApi.Numerics` añadida a las reglas de la historia. Las versiones de los ADR no cambian.
- ADVISORY: `/story-readiness` no se ejecutó antes de `/dev-story`. La historia ya estaba revisada al escribirse; a partir de ahora la sesión principal lo pasa antes de cada `/dev-story` (usuario, 2026-12-04).

**Decisiones propias** (/dev-story):
- Campo privado `_denominatorMinusOne` y `Denominator` calculado; la igualdad y el hash siguen siendo los generados por el `record struct` con constructor explícito (`src/ModApi/Numerics/Ratio.cs`).

## Dependencias
- Depende de: production/stories/numeros-exactos/historia-013-mover-ratio-a-modapi.md (que a su vez espera a la 001)
- Va antes que: production/stories/numeros-exactos/historia-003-acumulador-racional.md
- Desbloquea: historia 003 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. — no ejecutado: SimCli aún no existe (desviación aceptada por el usuario, 2026-12-04)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. — N/A, no cambia nada visible
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-04 · **Criterios**: 5 de 5 y la nota de rendimiento, por inspección (aplazados: ninguno) · **Desviaciones**: sin soak porque `tools/SimCli` aún no existe (aceptada por el usuario); `/story-readiness` no ejecutado antes de `/dev-story` (ADVISORY) · **Evidencias**: `RatioDefaultTests` y `RatioTests`, 44/44 en verde; build sin warnings; `dotnet format --verify-no-changes` sin cambios; test `0190a09` antes que feat `5e2b724`; soak no ejecutado
**Revisión**: /revisar-codigo APPROVED (2026-12-04), sin cambios ni sugerencias · **Captura revisada por**: N/A

## Decisiones fuera del diseño
- Ninguna. `default(Ratio)` = 0/1 con el denominador desplazado es decisión del usuario (2026-12-03); el campo privado `_denominatorMinusOne` es estructura interna.
