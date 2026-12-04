# Historia 001: Ratio, la fracción exacta (piloto del flujo TDD)

> **Épica**: numeros-exactos (`production/epics/numeros-exactos.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/dev-numeros-001
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: 2026-12-04

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), sección «Pendiente de arquitectura»; la historia es transversal y sus criterios salen de ADR-0004 (D3, D4 y «Criterios de validación» 8)
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-09 (aritmética exacta; aquí solo la pieza `Ratio`)
**Requisitos**: TR-determinismo-004 (el texto está en `docs/20-arquitectura/requisitos-tecnicos.md` y se lee al revisar)
**ADR**: ADR-0004 — Cantidades exactas y números deterministas (estado: aprobado)
**Resumen del ADR**: lo que se conserva se calcula con enteros; un factor no entero es un `Ratio` de dos `long`, reducido y con denominador positivo.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: factores no enteros como `Ratio`; aritmética `checked` con intermedios en 128 bits; cantidades y fracciones convertidas desde el texto sin pasar por `double`.
- Prohibido: `float` y `MathF`; Godot; `DateTime`, `Random`.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [x] CA-N001-1 (reducción): GIVEN los pares (2, 8), (1, −4) y (0, 5) WHEN se construye un `Ratio` THEN quedan 1/4, −1/4 y 0/1; GIVEN denominador 0 THEN se lanza una excepción.
- [x] CA-N001-2 (texto): GIVEN `"0.25"`, `"4"`, `"0.000336"` y `"0.100000000000000001"` WHEN se llama a `ParseDecimal` THEN quedan 1/4, 4/1, 21/62500 y 100000000000000001/1000000000000000000 exactos; GIVEN un texto que no es un decimal (`"abc"`, `""`) o que no cabe en `long` THEN se lanza una excepción.
- [x] CA-N001-3 (suelo): GIVEN 1461/240 THEN `FloorOf(1)` = 6 y `FloorOf(240)` = 1461; GIVEN 1/3 THEN `FloorOf(-1)` = −1; GIVEN 3/4 THEN `FloorOf(long.MaxValue)` = 6917529027641081855 (intermedio en 128 bits); GIVEN `long.MaxValue`/1 THEN `FloorOf(2)` lanza excepción.
- [x] CA-N001-4 (determinismo): GIVEN la cultura actual `es-ES` WHEN se llama a `ParseDecimal("0.25")` THEN da 1/4, igual que con la cultura invariante.
- [x] Rendimiento: sin impacto esperado — aún no hay paso de simulación que lo use.

Cobertura (`tests/Simulation.Tests/Numerics/RatioTests.cs`): CA-N001-1 → `Constructor_ReducesWithPositiveDenominator`, `Constructor_ZeroDenominator_Throws`; CA-N001-2 → `ParseDecimal_DecimalText_ReturnsExactReducedRatio`, `ParseDecimal_NotADecimal_ThrowsFormatException`, `ParseDecimal_DoesNotFitInLong_ThrowsOverflowException`; CA-N001-3 → `FloorOf_ReturnsFloorOfProduct`, `FloorOf_ResultDoesNotFitInLong_ThrowsOverflowException`; CA-N001-4 → `ParseDecimal_SpanishCurrentCulture_ReadsDotAsDecimalPoint`.

## Notas de implementación
- `Ratio` es un `readonly record struct` en `TheGrass.Simulation.Numerics`; el constructor valida y reduce (el borrador de interfaz de ADR-0004 es orientativo y los nombres se fijan aquí).
- Los productos intermedios usan `Int128`; la vuelta a `long` es `checked`.
- `ParseDecimal` convierte desde el texto, con punto decimal, sin pasar por `double` ni depender de la cultura.
- Es el piloto del flujo TDD (§15b del paquete de arranque): primero el commit del test en rojo. Si el ciclo falla aquí, se ajustan las skills antes de seguir.
- Las reglas de calidad (`Nullable`, `TreatWarningsAsErrors`, analizadores) ya están en `Directory.Build.props`: no se tocan.
- Sin valores de diseño: el factor 1461/240 solo aparece en el test.

## Fuera de alcance
- Historia 002: tipos de cantidad. Historia 003: acumulador racional. Épica registro-de-contenido: escribir la fracción como `"4/1461"` en `data/`.

## Archivos
- src/Simulation/Numerics/Ratio.cs
- tests/Simulation.Tests/Numerics/RatioTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Numerics/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):

2026-12-03, con `Ratio` solo en firmas (`dotnet build` sin warnings):

`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~Numerics.RatioTests"`

Los 19 casos nuevos fallan, todos por `System.NotImplementedException` de las firmas:

| Test (`RatioTests`) | Casos | Fallo |
|---|---|---|
| `Constructor_ReducesWithPositiveDenominator` | 3 | `NotImplementedException` en `Ratio..ctor` |
| `Constructor_ZeroDenominator_Throws` | 1 | esperaba `ArgumentException`, llegó `NotImplementedException` |
| `ParseDecimal_DecimalText_ReturnsExactReducedRatio` | 5 | `NotImplementedException` en `Ratio.ParseDecimal` |
| `ParseDecimal_NotADecimal_ThrowsFormatException` | 2 | esperaba `FormatException`, llegó `NotImplementedException` |
| `ParseDecimal_DoesNotFitInLong_ThrowsOverflowException` | 2 | esperaba `OverflowException`, llegó `NotImplementedException` |
| `FloorOf_ReturnsFloorOfProduct` | 4 | `NotImplementedException` en `Ratio..ctor` |
| `FloorOf_ResultDoesNotFitInLong_ThrowsOverflowException` | 1 | `NotImplementedException` en `Ratio..ctor` |
| `ParseDecimal_SpanishCurrentCulture_ReadsDotAsDecimalPoint` | 1 | `NotImplementedException` en `Ratio.ParseDecimal` |

```
Assert.Throws() Failure: Exception type was not an exact match
Expected: typeof(System.FormatException)
Actual:   typeof(System.NotImplementedException)
System.NotImplementedException : The method or operation is not implemented.
   at TheGrass.Simulation.Numerics.Ratio..ctor(Int64 numerator, Int64 denominator) in ...\src\Simulation\Numerics\Ratio.cs:line 10
Con error! - Con error: 19, Superado: 0, Omitido: 0, Total: 19 - TheGrass.Simulation.Tests.dll (net8.0)
```

**Verde final** (lo rellena /dev-story):

2026-12-03, commit `2367f6c` (test en rojo: `f28cca3`):

- `dotnet build`: 0 advertencias, 0 errores.
- `dotnet format --verify-no-changes`: sin cambios.
- `dotnet test tests/Simulation.Tests`: 22 superados, 0 con error, 0 omitidos (19 de `RatioTests` y 3 de arquitectura).
- Sin refactor: no hacía falta.
- SimCli todavía no existe: no hay ejecución corta ni hash.

## Desviaciones
- Rama: la historia se hace en `sesion/dev-numeros-001` (rama del worktree) en vez de `historia/numeros-exactos-001-ratio-exacto`; decisión del usuario, 2026-12-03.

## Decisiones propias de la implementación
Ningún criterio las pide ni tienen test; todas en `src/Simulation/Numerics/Ratio.cs`.
- Excepciones: `ArgumentException` (denominador 0), `FormatException` (texto no decimal), `OverflowException` (no cabe en `long`).
- `ParseDecimal` admite solo dígitos ASCII con un punto opcional con dígitos a ambos lados (admite ceros a la izquierda).
- `ParseDecimal` rechaza los negativos (`"-0.25"`), igual que `+`, espacios, coma, exponente, `".5"` y `"5."` (decisión del usuario, 2026-12-03).
- Si las cifras no caben en `long` antes de reducir, lanza `OverflowException` aunque la fracción reducida cupiera.
- El constructor reduce en `Int128`: (`long.MinValue`, −2) es válido y (1, `long.MinValue`) lanza `OverflowException`.
- `default(Ratio)` (no pasa por el constructor) debe valer 0/1; se implementa en la historia numeros-exactos 012 (decisión del usuario, 2026-12-03). En esta historia sigue siendo 0/0 y `FloorOf` sobre él lanza `DivideByZeroException`.
- Constructor explícito con propiedades de solo lectura en vez del record posicional del borrador de ADR-0004 (así `with` no se salta la reducción).

## Dependencias
- Depende de: Ninguna
- Condición previa cumplida (permiso del usuario, 2026-12-03): crear las carpetas nuevas `src/Simulation/Numerics/` y `tests/Simulation.Tests/Numerics/`.
- Desbloquea: historias 002 a 005 y 010 de esta épica; production/stories/azar-determinista/historia-001-hash-estable.md; production/stories/registro-de-contenido/historia-001-registro-por-id.md

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-04 · **Criterios**: 5 de 5 (aplazados: ninguno) · **Desviaciones**: las de abajo · **Evidencias**: `dotnet build` sin warnings, `dotnet test tests/Simulation.Tests` 22/22, `dotnet format --verify-no-changes` sin cambios (2026-12-04); `f28cca3` (test) anterior a `2367f6c` (feat); soak no ejecutado; sin capturas (nada visible)
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS (2026-12-04), sin cambios obligatorios · **Captura revisada por**: N/A

- Soak: no ejecutado, porque SimCli no existe todavía (llega con bucle-y-hash 012). Desviación aceptada por el usuario, 2026-12-04; la casilla de la definición de hecho queda sin marcar.
- Manifiesto (ADVISORY): la historia cita 2026-12-03c y en main rige 2026-12-03d. Las reglas copiadas en esta historia no cambian. La versión d sitúa `Ratio` en `TheGrass.ModApi.Numerics` (ADR-0021 D1); el traslado es la historia numeros-exactos 013.
- Rama: `sesion/dev-numeros-001` (ver «Desviaciones»).
- Sugerencias 1 a 3 de /revisar-codigo, no hechas aquí y pasadas a numeros-exactos 012: (1) test de suelo negativo exacto, `(1, 3, -3) → -1`; (2) rechazo de `"-0.25"` y de los formatos no admitidos; (3) bordes `(long.MinValue, -2)` válido y `(1, long.MinValue)` lanza.

## Decisiones fuera del diseño
Todas en `src/Simulation/Numerics/Ratio.cs`.
- Excepciones `ArgumentException` (denominador 0), `FormatException` (texto no decimal) y `OverflowException` (no cabe en `long`) · se queda, 2026-12-04
- Formato de `ParseDecimal`: dígitos ASCII con un punto opcional con dígitos a ambos lados; admite ceros a la izquierda · se queda, 2026-12-04
- Cifras que no caben en `long` antes de reducir lanzan `OverflowException` · se queda, 2026-12-04
- El constructor reduce en `Int128`: `(long.MinValue, -2)` es válido y `(1, long.MinValue)` lanza `OverflowException` · se queda, 2026-12-04
- Constructor explícito con propiedades de solo lectura en vez del record posicional del borrador de ADR-0004 · se queda, 2026-12-04
