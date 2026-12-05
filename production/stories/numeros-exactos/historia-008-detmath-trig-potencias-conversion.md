# Historia 008: `DetMath` seno, coseno, potencias y conversión comprobada

> **Épica**: numeros-exactos (`production/epics/numeros-exactos.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-numeros-008
> **Versión del manifiesto**: 2026-12-04b
> **Última actualización**: 2026-12-04

## Contexto
**Especificación**: `docs/10-sistemas/colonos/ocio/especificacion.md` (estado: aprobado), F3 (seno, coseno y raíz bit a bit); criterios de ADR-0004 (D6, D7, D10)
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-09
**Requisitos**: TR-determinismo-003
**ADR**: ADR-0004 — Cantidades exactas y números deterministas (estado: aprobado); ADR-0021 D1 (estado: aprobado): `DetMath` vive en `TheGrass.ModApi.Numerics`
**Resumen del ADR**: seno y coseno propios, `Pow(x, y) = Exp(y · Log(x))`, potencias enteras por productos en orden fijo y una única función comprobada de `double` a entero.
**Versión del ADR**: ADR-0004 2026-11-30; ADR-0021 2026-12-03
**Ensamblado**: ModApi
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: reales en `double`; seno, coseno y potencias por `DetMath`, con dominio declarado y vectores dorados; `double` → entero solo con la función que comprueba el rango; cambiar un bit sube `DetMath.Version` y exige aprobación del usuario; ningún `NaN` ni infinito.
- Obligatorio (`ModApi`): solo la BCL; `DetMath` vive en `TheGrass.ModApi.Numerics`, una sola implementación, la que usa `Simulation`; mismas prohibiciones numéricas y de azar que `Simulation`. La lista dorada de la superficie pública y `ModApiInfo.Version` son de la historia 011.
- Prohibido: `float` (sin exenciones en `ModApi`), `MathF`, trascendentes de `System.Math`, FMA, intrínsecos; referenciar Godot, `Simulation` u otro paquete externo.
- Límite: referencia de SP-4, 5–8 ns por llamada (no es presupuesto aprobado).

## Criterios de aceptación
- [x] CA-N008-1: GIVEN la tabla dorada de `Sin` y `Cos` en [0, 2π] (bordes, cambios de cuadrante y muestra fija) THEN igualdad bit a bit, y el error frente a la referencia del test no supera 1e-12 absoluto. — `Sin_GoldenVectors_AreBitIdentical`, `Cos_GoldenVectors_AreBitIdentical`, `Sin_SampleAndGrid_IsWithinAbsoluteToleranceOfReference`, `Cos_SampleAndGrid_IsWithinAbsoluteToleranceOfReference`
- [x] CA-N008-2: GIVEN la tabla dorada de `Pow` con base positiva y `Sqrt` THEN igualdad bit a bit; GIVEN un exponente entero THEN la potencia se calcula por productos en orden fijo y coincide con el producto escrito a mano. — `Pow_GoldenVectors_AreBitIdentical`, `Sqrt_GoldenVectors_AreBitIdentical`, `Pow_SmallIntegerExponent_MatchesTheProductWrittenByHand`, `Pow_EveryIntegerExponent_MultipliesFromLeftToRight`
- [x] CA-N008-3: GIVEN `NaN`, un infinito, 2⁶³ y un valor justo por debajo de −2⁶³ WHEN se llama a `ToInt64Checked` THEN se lanza excepción; GIVEN −2⁶³ y el mayor `double` menor que 2⁶³ THEN convierte. — `ToInt64Checked_OutsideTheRangeOfLong_Throws`, `ToInt64Checked_InsideTheRangeOfLong_TruncatesTowardZero`
- [x] CA-N008-4: GIVEN un argumento fuera de dominio (ángulo fuera de [0, 2π], base no positiva en `Pow` real) THEN excepción. — `Sin_AngleOutsideDomain_Throws`, `Cos_AngleOutsideDomain_Throws`, `Pow_RealPowerOfBaseNotPositive_OrNotFinite_Throws`, `Pow_RealPowerOfNegativeZero_Throws`
- [x] Determinismo: mismos bits en Debug, Release y varios hilos. — vectores dorados en Debug y Release; `Sin_FromSeveralThreads…`, `Cos_FromSeveralThreads…`, `PowAndSqrt_FromSeveralThreads…`
- [x] Rendimiento: sin impacto esperado — se anota el coste medido. — ver Evidencias → Coste

## Notas de implementación
- `Sqrt` es `Math.Sqrt` (exacta por IEEE 754).
- `ToInt64Checked` trunca hacia cero; quien quiera suelo llama antes a `Math.Floor`.
- Añadir una función nueva más adelante (arcotangente) sigue las mismas reglas sin otro ADR.

## Fuera de alcance
- Tabla de Tobler (ADR-0014).

## Archivos
- src/ModApi/Numerics/DetMath.cs
- tests/Simulation.Tests/Numerics/DetMathTrigTests.cs
- tests/Simulation.Tests/Numerics/DetMathPowAndConversionTests.cs
- tests/Simulation.Tests/Numerics/DecimalReference.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Numerics/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~DetMathTrigTests|FullyQualifiedName~DetMathPowAndConversionTests"`, con las funciones nuevas de `DetMath` solo en firmas (`NotImplementedException`). 79 casos: 75 fallan y 4 pasan, los que verifican la propia referencia `decimal` (código de test).
```
Sin_SampleAndGrid_IsWithinAbsoluteToleranceOfReference [FAIL]   (NotImplementedException)
Pow_RealExponent_IsExpOfExponentTimesLog [FAIL]
  System.NotImplementedException : The method or operation is not implemented.
Cos_AngleOutsideDomain_Throws(radians: NaN) [FAIL]
  Expected: typeof(System.ArgumentOutOfRangeException)
  Actual:   typeof(System.NotImplementedException)
Pruebas totales: 79 · Correcto: 4 · Incorrecto: 75
```
Los vectores dorados no entran en este rojo: se congelan después de que el error pase, como en la historia 007.
**Verde final** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests` en Debug y con `-c Release`: 757 superados, 0 con error (incluidos los tests de arquitectura de números, azar y reloj, sin cambios ni exenciones). `dotnet build` sin warnings y `dotnet format --verify-no-changes` limpio.

**Error**: `Sin` y `Cos` dentro de 1e-12 absoluto frente a la referencia `decimal` (muestra y rejilla de 4001 puntos); `Pow` real dentro de 1e-12 relativo en su muestra. La referencia se comprueba sola (cifras publicadas de sen 1, cos 1, la distancia de los `double` más cercanos a π y π/2, y acuerdo con `System.Math` a 1e-15); esos 4 casos pasaban ya en el rojo.

**Vectores dorados**: `Sin`, `Cos`, `Pow` y `Sqrt`, congelados en un commit posterior al verde del test de error, con un generador temporal que no se commitea.

**Coste** (Release, máquina de desarrollo, 20 M llamadas, tras la primera ronda de calentamiento, bucle y delegado incluidos, medido con un test temporal que no se commitea): `Sin` 5,2–5,6 ns; `Cos` 7,8 ns; `Pow` real 24,5 ns (es `Log` + `Exp`); `Pow` con exponente 8, 5,6–5,8 ns; `Sqrt` 3,8–4,9 ns; `ToInt64Checked` 2,9 ns. Referencia de SP-4: 5–8 ns.

**Desviaciones**:
- `/soak-test` aplazado hasta que exista SimCli.
- Implementada por la propia sesión, sin subagentes (`sesiones.md`, ahorro de tokens).
- Manifiesto actualizado de 2026-12-03c a 2026-12-04b (reglas de la capa); sin cambios en criterios ni alcance.
- Los vectores dorados no tienen fallo inicial: se congelan desde la implementación ya verificada, como en la historia 007.

**Decisiones propias** (sin ventana) (confirmado por el usuario, 2026-12-05):
1. La potencia entera es una sobrecarga `Pow(double, int)`; un exponente `double` con valor entero usa la potencia real y sus bits pueden diferir.
2. Exponente entero en [0, 64], sin negativos; base finita; un resultado que desborda lanza excepción (el subdesbordamiento a 0 se admite).
3. Productos de izquierda a derecha (`x * x * x`), no por cuadrados.
4. `Pow` real hereda los dominios: base en el de `Log` ([2⁻³², 32·ln 2]) y `y·ln x` en el de `Exp` ([−20, 2]); por ejemplo, `Pow(10.0, 2.0)` lanza.
5. `Sqrt` admite [0, `double.MaxValue`]; negativos, `NaN` e infinitos lanzan.
6. Todas las excepciones son `ArgumentOutOfRangeException`, también las de `ToInt64Checked`.
7. Reducción de `Sin` y `Cos` en cuadrantes con π/2 partido en dos; Taylor hasta r¹⁷ y r¹⁸ por Horner. `Sin(−0.0)` devuelve +0.
8. `DetMath.Version` sigue en 1: se añaden funciones y no cambia ningún bit anterior.
9. Las tablas doradas y los ayudantes comunes de test van en los dos ficheros de tests reclamados; la referencia `decimal` gana `Sin`, `Cos` y `Pow`.

## Dependencias
- Depende de: production/stories/numeros-exactos/historia-007-detmath-exp-log.md
- Desbloquea: production/stories/numeros-exactos/historia-009-distribuciones.md

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. — aplazado hasta SimCli (aceptado por el usuario)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. — N/A, no cambia nada visible
- [x] /revisar-codigo aprobado.

## Limitaciones y notas
- `Pow` real solo admite `y·ln x` en [−20, 2]. La primera historia que necesite más amplía el dominio de `Exp` con vectores dorados nuevos.
- Cuando `y·ln x` sale de ese dominio, la excepción de `Pow` real viene de `Exp` y su mensaje confunde: nombra el argumento de `Exp`, no `x` ni `y`. Sugerencia de la revisión, anotada y sin implementar.

## Notas de cierre
**Cerrada**: 2026-12-04 · **Criterios**: 6 de 6 (aplazados: ninguno) · **Desviaciones**: sin `/soak-test` (no existe SimCli; el usuario acepta cerrar sin él) · **Evidencias**: tras `git merge main`, 832 tests superados en Debug y en Release, build sin warnings, `dotnet format --verify-no-changes` limpio; commit de tests anterior al de implementación (`0125fc0` antes de `105baac`)
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS, sin cambios obligatorios (sugerencias 1 y 2 en TD-008 y TD-009; la 3, en Limitaciones y notas) · **Captura revisada por**: N/A
**Manifiesto**: la historia cita 2026-12-04b; el cambio 2026-12-04c solo añade prohibiciones que el test de arquitectura ya hacía cumplir y no la afecta (confirmado por el usuario).

## Decisiones fuera del diseño
- Las decisiones propias 1 a 9 de Evidencias (`src/ModApi/Numerics/DetMath.cs` y sus tests) · se quedan con la recomendada, 2026-12-04; el usuario las verá juntas al cerrar la épica.
