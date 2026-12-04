# Historia 008: `DetMath` seno, coseno, potencias y conversión comprobada

> **Épica**: numeros-exactos (`production/epics/numeros-exactos.md`)
> **Estado**: En curso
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
- [ ] CA-N008-1: GIVEN la tabla dorada de `Sin` y `Cos` en [0, 2π] (bordes, cambios de cuadrante y muestra fija) THEN igualdad bit a bit, y el error frente a la referencia del test no supera 1e-12 absoluto.
- [ ] CA-N008-2: GIVEN la tabla dorada de `Pow` con base positiva y `Sqrt` THEN igualdad bit a bit; GIVEN un exponente entero THEN la potencia se calcula por productos en orden fijo y coincide con el producto escrito a mano.
- [ ] CA-N008-3: GIVEN `NaN`, un infinito, 2⁶³ y un valor justo por debajo de −2⁶³ WHEN se llama a `ToInt64Checked` THEN se lanza excepción; GIVEN −2⁶³ y el mayor `double` menor que 2⁶³ THEN convierte.
- [ ] CA-N008-4: GIVEN un argumento fuera de dominio (ángulo fuera de [0, 2π], base no positiva en `Pow` real) THEN excepción.
- [ ] Determinismo: mismos bits en Debug, Release y varios hilos.
- [ ] Rendimiento: sin impacto esperado — se anota el coste medido.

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

## Dependencias
- Depende de: production/stories/numeros-exactos/historia-007-detmath-exp-log.md
- Desbloquea: production/stories/numeros-exactos/historia-009-distribuciones.md

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
