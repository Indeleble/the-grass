# Historia 009: Distribuciones reales sobre `DetMath`

> **Épica**: numeros-exactos (`production/epics/numeros-exactos.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-numeros-009
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-04

## Contexto
**Especificación**: `docs/10-sistemas/colonos/ocio/especificacion.md` (estado: aprobado), F3 (punto en el anillo); criterios de ADR-0004 (D8, «Criterios de validación» 1 y 4)
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-09
**Requisitos**: TR-determinismo-003
**ADR**: ADR-0004 — Cantidades exactas y números deterministas (estado: aprobado); ADR-0005 — Azar determinista por clave (estado: aprobado); ADR-0021 D1 (estado: aprobado): `Distributions` vive en `TheGrass.ModApi.Numerics`
**Resumen del ADR**: a partir de 64 bits: `Unit` en [0, 1), `OpenUnit` en (0, 1), normal por inversa (AS 241), Weibull y punto en un anillo.
**Versión del ADR**: ADR-0004 2026-11-30; ADR-0005 2026-11-30; ADR-0021 2026-12-03
**Ensamblado**: ModApi
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: reales en `double` por `DetMath`; cambiar un bit de una distribución sube `DetMath.Version`.
- Prohibido: generador con estado, `System.Random`, trascendentes de `System.Math` y sus otras vías (otros tipos numéricos, relojes, hash por proceso; lista de `ForbiddenApiScanner.cs`).
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [x] CA-N009-1: GIVEN bits 0 y `ulong.MaxValue` THEN `Unit` = (bits >> 11) × 2⁻⁵³ da 0 y 1 − 2⁻⁵³, y `OpenUnit` = (2 × (bits >> 12) + 1) × 2⁻⁵³ nunca da 0 ni 1. — `Unit_IsTheHigh53BitsTimesTwoToMinus53`, `OpenUnit_IsTheOddMultipleOfTwoToMinus53`, `UnitAndOpenUnit_OverTheSample_StayInTheirIntervals`
- [x] CA-N009-2: GIVEN la tabla de referencia de la normal estándar (incluidas las dos colas extremas de `OpenUnit`) THEN el error absoluto es ≤ 1e-6, la función es monótona en la muestra y los vectores dorados coinciden bit a bit. — `StandardNormal_ReferenceQuantiles_…`, `StandardNormal_SampleTailsAndPieceChanges_…`, `StandardNormal_OverTheOrderedSample_NeverDecreases`, `StandardNormal_GoldenVectors_…`
- [x] CA-N009-3: GIVEN escala y forma dadas THEN `Weibull` = escala × Exp(Log(−Log(u)) / forma) con error absoluto ≤ 1e-6 y vectores bit a bit; escala o forma no positivas lanzan excepción. — `Weibull_SampleAndTails_…`, `Weibull_IsScaleTimesExpOfLogOfMinusLogOverShape`, `Weibull_ScaleOrShapeOutsideDomain_Throws`, `Weibull_GoldenVectors_…`
- [x] CA-N009-4: GIVEN r_min, r_max y dos valores u THEN el punto del anillo usa θ = 2π·u₁ y r = Sqrt(r_min² + u₂·(r_max² − r_min²)), con r en [r_min, r_max] y vectores bit a bit. — `RingPoint_UsesTheAngleAndAreaUniformRadiusOfTheFormula`, `RingPoint_RadiusStaysBetweenTheTwoRadii`, `RingPoint_ExampleOfTheSpecification`, `RingPoint_GoldenVectors_…`
- [x] Determinismo: los mismos bits de entrada dan los mismos bits de salida en Debug y Release. — vectores dorados en verde en Debug y en Release; `Distributions_FromSeveralThreads_…`
- [x] Rendimiento: sin impacto esperado — aún no hay paso que las use. — sin medir: nada las llama todavía

## Notas de implementación
- Las funciones toman `ulong`: no dependen de `KeyedRandom` (épica azar-determinista, historia 007).
- 2π es una constante `double` literal.
- `OpenUnit` baja hasta 2⁻⁵³ y `DetMath.Log` (historia 007) solo admite desde 2⁻³²: hay que ampliar el dominio con vectores nuevos y revisar los argumentos de `Exp` en Weibull (sugerencia 3 de la revisión de la 007).
- Si la normal por inversa no cumpliera 1e-6, ADR-0004 prevé Box-Muller; eso toca ADR-0005: se para y se consulta.
- La conversión del punto a celda (`Floor`) es de ocio.

## Fuera de alcance
- Probabilidades `Chance` (épica azar-determinista). Criterios de error de F7, Tobler y atributos a 200 años: en sus sistemas.

## Archivos
- src/ModApi/Numerics/Distributions.cs
- src/ModApi/Numerics/DetMath.cs
- tests/Simulation.Tests/Numerics/DetMathExpLogTests.cs
- tests/Simulation.Tests/Numerics/DetMathPowAndConversionTests.cs
- tests/Simulation.Tests/Numerics/DistributionsTests.cs
- tests/Simulation.Tests/Numerics/NormalReference.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Numerics/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~DistributionsTests|FullyQualifiedName~DetMathExpLogTests|FullyQualifiedName~DetMathPowAndConversionTests"`, con `Distributions` solo en firmas (`NotImplementedException`) y `DetMath` sin tocar.
```
DistributionsTests.OpenUnit_IsTheOddMultipleOfTwoToMinus53(bits: 0, ...) [FAIL]
  System.NotImplementedException : The method or operation is not implemented.
DistributionsTests.Weibull_ScaleOrShapeOutsideDomain_Throws(scale: 0, shape: 2) [FAIL]
  Assert.Throws() Failure: Exception type was not an exact match
DetMathExpLogTests.Log_OnTheAddedStretches_IsWithinRelativeToleranceOfReference [FAIL]
  System.ArgumentOutOfRangeException : The argument must be in [2,3283064365386963E-10, 22,18070977791825].
DetMathExpLogTests.Exp_BelowTheFirstDomain_IsWithinRelativeToleranceOfReference [FAIL]
  System.ArgumentOutOfRangeException : The argument must be in [-20, 2].
Con error: 46, Superado: 97, Total: 143
```
Pasan ya en el rojo los casos que comprueban la propia referencia (código de test). Los vectores dorados se congelan después de que el error pase, como en las historias 007 y 008: sus tablas entran vacías.
**Verde final** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests` en Debug y con `-c Release`: 999 superados, 0 con error. `dotnet build` sin warnings y `dotnet format --verify-no-changes` limpio.

**Error**: normal dentro de 1e-6 absoluto frente a la función de distribución en `decimal` (`NormalReference`: colas hasta 2⁻⁵³, cambios de tramo de AS 241 y rejilla) y frente a los cuantiles publicados; no hizo falta Box-Muller. En la revisión, con la tolerancia apretada de forma temporal: ≤ 4·10⁻¹⁵ para u entre 2⁻¹⁶ y 1 − 2⁻¹⁶, y ≤ 10⁻¹⁰ en toda la muestra, colas incluidas. Weibull dentro de 1e-6 absoluto frente a `decimal`. `Exp` y `Log` dentro de 1e-12 relativo en los tramos añadidos.

**Vectores dorados**: normal, Weibull, punto del anillo y los tramos nuevos de `Exp` y `Log`, congelados en un commit posterior al verde, con instrumentación temporal que no se commitea. Las tablas anteriores no cambian: ningún bit ya publicado se mueve.

**Desviaciones**:
- `/soak-test` aplazado hasta que exista SimCli (decisión del usuario).
- Implementada por la propia sesión, sin subagentes (`sesiones.md`, ahorro de tokens).
- Manifiesto actualizado de 2026-12-03c a 2026-12-04c (regla «Prohibido» de la capa); sin cambios en criterios ni alcance.
- `/story-readiness` no se había ejecutado.
- Los vectores dorados no tienen fallo inicial útil: se congelan desde la implementación ya verificada, como en las historias 007 y 008.
- Tres casos de `Pow_RealPowerOutsideDomain_Throws` (historia 008) cambian de argumentos porque los antiguos ya están dentro del dominio ampliado.

**Decisiones propias** (sin ventana; resueltas al cerrar, ver «Decisiones fuera del diseño»):
1. `DetMath.Exp` pasa a [−37, 4] y `DetMath.Log` a [2⁻⁵³, 53·ln 2]; `Pow` real hereda ambos. `DetMath.Version` sigue en 1: solo se añaden tramos.
2. `Weibull` exige forma finita ≥ 1 (clima usa 1–4): con formas menores, parte de las tiradas pediría exponentes muy fuera de `Exp`. Es más estricto que «no positivas lanzan».
3. `Weibull` exige escala finita > 0 y lanza si el resultado desborda. Clima admite λ = 0 («calma total»): ese caso lo resuelve clima sin llamar.
4. `Weibull` decrece al crecer los bits (usa −ln u, como ADR-0004 D8; la F5 de clima escribe −ln(1 − u), misma distribución).
5. El anillo es `RingPoint(angleBits, radiusBits, minRadius, maxRadius)`, con θ y r sobre `Unit`, y devuelve `RingOffset(Angle, Radius, X, Y)` relativo al centro.
6. Radios: 0 ≤ mínimo < máximo y cuadrado del máximo finito; el radio se recorta al máximo por si el redondeo lo pasara.
7. `DetMath.TwoPi` y `DetMath.Polynomial` pasan a `internal` para no duplicarlos.

## Dependencias
- Depende de: production/stories/numeros-exactos/historia-008-detmath-trig-potencias-conversion.md
- Desbloquea: production/stories/azar-determinista/historia-007-reales-por-clave.md

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. — aplazado hasta SimCli (aceptado por el usuario)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. — N/A, no cambia nada visible
- [x] /revisar-codigo aprobado. — APPROVED WITH SUGGESTIONS, sin cambios obligatorios (2026-12-04)

## Notas de cierre
**Cerrada**: 2026-12-04 · **Criterios**: 6 de 6 (aplazados: ninguno; el de rendimiento, sin medir porque nada llama aún a las funciones) · **Veredicto**: COMPLETE WITH NOTES · **Evidencias**: tras traer `main`, `dotnet build` sin warnings, 1054 tests superados en Debug y en Release, `dotnet format --verify-no-changes` limpio; soak no ejecutado; sin capturas (nada visible)
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS, sin cambios obligatorios · **Captura revisada por**: N/A
**Desviaciones** (aceptadas por el usuario, 2026-12-04):
- `/soak-test` no ejecutado: aún no existe SimCli.
- Vectores dorados congelados en un commit posterior al `feat` (en el `feat` fallaban sus 5 tests).
- Tres casos de `Pow_RealPowerOutsideDomain_Throws` (historia 008) cambian de argumentos.
**Notas**:
- La historia cita CA-09 de `docs/10-sistemas/partida/tiempo/pruebas.md`, que no trata de distribuciones. La especificación no se toca.
- Las sugerencias de la revisión quedan en `production/informes/deuda-tecnica.md` (TD-030 a TD-034).
**Pendiente**:
- Ajustar la F5 de la especificación del clima a −ln u (hoy escribe −ln(1 − u); misma distribución), por `/propagate-design-change`, más adelante.

## Decisiones fuera del diseño
- `DetMath.Exp` pasa a [−37, 4] y `DetMath.Log` a [2⁻⁵³, 53·ln 2]; `Pow` real hereda ambos; `DetMath.Version` sigue en 1 (`DetMath.cs`) · se queda, 2026-12-04 (recomendada)
- `Weibull` exige forma finita ≥ 1 (`Distributions.cs`) · se queda, confirmada por el usuario, 2026-12-04
- `Weibull` usa −ln u, como ADR-0004 D8, y decrece al crecer los bits (`Distributions.cs`) · se queda, confirmada por el usuario, 2026-12-04
- `Weibull` exige escala finita > 0 y lanza si el resultado desborda; la «calma total» (λ = 0) la resuelve clima sin llamar (`Distributions.cs`) · se queda, 2026-12-04 (recomendada)
- `RingPoint(angleBits, radiusBits, minRadius, maxRadius)` con θ y r sobre `Unit`, devuelve `RingOffset` relativo al centro (`Distributions.cs`) · se queda, 2026-12-04 (recomendada)
- Radios: 0 ≤ mínimo < máximo, cuadrado del máximo finito y radio recortado al máximo (`Distributions.cs`) · se queda, 2026-12-04 (recomendada)
- `DetMath.TwoPi` y `DetMath.Polynomial` pasan a `internal` (`DetMath.cs`) · se queda, 2026-12-04 (recomendada)
