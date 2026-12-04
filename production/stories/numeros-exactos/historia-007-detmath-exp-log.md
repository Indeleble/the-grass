# Historia 007: `DetMath` exponencial y logaritmo con vectores dorados

> **Épica**: numeros-exactos (`production/epics/numeros-exactos.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-numeros-007
> **Versión del manifiesto**: 2026-12-04b
> **Última actualización**: 2026-12-04

## Contexto
**Especificación**: `docs/10-sistemas/colonos/atributos-y-habilidades/especificacion.md` (estado: aprobado), F7 (usa `exp`); criterios de ADR-0004 (D6, D7, D11, «Criterios de validación» 1 y 4)
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-09 (resultado exacto y reproducible)
**Requisitos**: TR-determinismo-003
**ADR**: ADR-0004 — Cantidades exactas y números deterministas (estado: aprobado); ADR-0021 D1 (estado: aprobado): `DetMath` vive en `TheGrass.ModApi.Numerics`
**Resumen del ADR**: `exp` y `log` propias en `double`, solo con `+ − × ÷` y operaciones exactas, sin FMA, con dominio comprobado, vectores dorados bit a bit y número de versión.
**Versión del ADR**: ADR-0004 2026-11-30; ADR-0021 2026-12-03
**Ensamblado**: ModApi
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: reales en `double`; exp, log y potencias por `DetMath`, con dominio declarado y vectores dorados; cambiar un bit sube `DetMath.Version` y exige aprobación del usuario; ningún `NaN` ni infinito.
- Obligatorio (`ModApi`): solo la BCL; `DetMath` vive en `TheGrass.ModApi.Numerics`, una sola implementación, la que usa `Simulation`; mismas prohibiciones numéricas y de azar que `Simulation`. La lista dorada de la superficie pública y `ModApiInfo.Version` son de la historia 011.
- Prohibido: `float` (sin exenciones en `ModApi`), `MathF`, trascendentes de `System.Math`, FMA, intrínsecos; referenciar Godot, `Simulation` u otro paquete externo.
- Límite: referencia de SP-4, 5–8 ns por llamada (no es presupuesto aprobado).

## Criterios de aceptación
- [x] CA-N007-1: GIVEN la tabla dorada de (argumento → resultado) en bits hexadecimales, con los bordes del dominio, los cambios de tramo de la reducción de rango y una muestra fija WHEN se evalúan `Exp` y `Log` THEN la igualdad es bit a bit en Debug y en Release. — `Exp_GoldenVectors_AreBitIdentical`, `Log_GoldenVectors_AreBitIdentical`
- [x] CA-N007-2: GIVEN esa muestra y una referencia de alta precisión en `decimal` (solo en tests) THEN el error relativo está dentro de la tolerancia del test, no mayor que 1e-12. — `Exp_SampleAndGrid_IsWithinRelativeToleranceOfReference`, `Log_SampleAndGrid_IsWithinRelativeToleranceOfReference`, `Log_NeighbourOfOne_IsWithinRelativeToleranceOfSeries`
- [x] CA-N007-3: GIVEN un argumento fuera del dominio declarado, `NaN` o un infinito THEN se lanza una excepción. — `Exp_ArgumentOutsideDomain_Throws`, `Log_ArgumentOutsideDomain_Throws`, `Log_NegativeZero_Throws`
- [x] CA-N007-4: GIVEN `DetMath.Version` THEN vale 1. — `Version_IsOne`
- [x] Determinismo: los mismos argumentos dan los mismos bits desde 1 y desde varios hilos. — `Exp_FromSeveralThreads_GivesTheSameBitsAsFromOne`, `Log_FromSeveralThreads_GivesTheSameBitsAsFromOne`
- [x] Rendimiento: sin impacto esperado — aún no hay paso; se anota el coste medido por llamada. — ver Evidencias → Coste

## Notas de implementación
- Piezas `OwnMath` de SP-4 como referencia; se reescriben con TDD, no se copian.
- Dominio: [decisión del usuario, 2026-12-03: confirmada la recomendada: se parte del probado en SP-4 (`exp` en [−20, 2]; `log` en los argumentos positivos de sus cargas W2–W5, que el informe del spike da) y se amplía con vectores nuevos cuando una historia de sistema lo pida; ADR-0004, pregunta 8, lo dejaba a la primera historia de `DetMath`]
- Primer rojo: el test de error frente a la referencia. Los vectores dorados se congelan después de que el error pase.
- Tolerancia 1e-12: valor técnico del test (SP-4 midió ~1e-15).

## Fuera de alcance
- Historia 008: seno, coseno, potencias y conversión a entero. Historia 009: distribuciones.
- Otra CPU, ARM64 y juego exportado (criterios 2 y 3 de ADR-0004): pendientes de equipo.

## Archivos
- src/ModApi/Numerics/DetMath.cs
- tests/Simulation.Tests/Numerics/DetMathExpLogTests.cs
- tests/Simulation.Tests/Numerics/DecimalReference.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Numerics/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~DetMathExpLogTests" --logger "console;verbosity=minimal"`, con `DetMath` solo en firmas (`NotImplementedException`, `Version = 0`). Fallan los tests de error frente a la referencia, dominio, versión e hilos; los 10 casos que comprueban la propia referencia `decimal` pasan (son del código de test).
```
Exp_ArgumentOutsideDomain_Throws(x: NaN) [FAIL]
  Expected: typeof(System.ArgumentOutOfRangeException)
  Actual:   typeof(System.NotImplementedException)
Log_ArgumentOutsideDomain_Throws(x: 0) [FAIL]   (misma razón)
Exp_SampleAndGrid_IsWithinRelativeToleranceOfReference [FAIL]
Log_SampleAndGrid_IsWithinRelativeToleranceOfReference [FAIL]
Exp_FromSeveralThreads_GivesTheSameBitsAsFromOne [FAIL]
Log_FromSeveralThreads_GivesTheSameBitsAsFromOne [FAIL]
Log_NegativeZero_Throws [FAIL]
Version_IsOne [FAIL]
```
Los vectores dorados (CA-N007-1) no entran en este rojo: se congelan después de que el error pase (Notas de implementación).
**Verde final** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests` en Debug y con `-c Release`: 494 superados, 0 con error (incluidos los tests de arquitectura de números, azar y reloj, sin cambios ni exenciones). `dotnet build` sin warnings y `dotnet format --verify-no-changes` limpio.

**Verificación de la referencia `decimal`** (`DecimalReference`): no comparte código ni constantes con `DetMath` (Taylor y atanh hasta que el término se anula, ln 2 calculado como 2·atanh(1/3), `double` convertido bit a bit). Se comprueba sola, y esos tests pasaban ya en el rojo: cifras publicadas de e, 1/e, e², e⁻²⁰, ln 2, ln 10 y ln 0,5; `Exp(Log(x)) = x` a 1e-16 en la rejilla de `Log`; acuerdo con `System.Math` a 1e-15 en las dos rejillas; y conversión exacta de 0,1. Límite: a un ulp de 1 el logaritmo vale ~1e-16 y las 28 cifras decimales de `decimal` dejan la referencia en ~12 dígitos (medido 9,0e-13 de diferencia); esos dos argumentos se comparan con la serie `d − d²/2`.

**Error medido** (muestra y rejilla): `Exp` ≤ 1,6e-16 relativo; `Log` ≤ 2,3e-16 en la rejilla.

**Vectores dorados**: 98 de `Exp` y 175 de `Log`, congelados en commits posteriores al verde del test de error.

**Corrección de la revisión**: la primera tabla de `Log` solo cubría una selección de exponentes. Se ampliaron los argumentos a todos los cambios de tramo del dominio; `Log_GoldenVectors_AreBitIdentical` falló (14 de 15 tests de `Log_` en verde, incluido el de error sobre los argumentos nuevos) y después se congeló la tabla. La implementación no cambió.

**Coste** (Release, máquina de desarrollo, 20 M llamadas, tras la primera ronda de calentamiento, bucle incluido): `Exp` 7,4–8,2 ns; `Log` 7,8–7,9 ns. Referencia de SP-4: 5–8 ns. Medido con un test temporal que no se commitea.

**Desviaciones**:
- `/soak-test` aplazado hasta que exista SimCli.
- Implementada por la propia sesión, sin subagentes (`sesiones.md`, ahorro de tokens).
- Manifiesto actualizado de 2026-12-03c a 2026-12-04b (reglas de la capa); sin cambios en criterios ni alcance.
- Los vectores dorados no tienen fallo inicial: se congelan desde la implementación ya verificada (Notas de implementación).

**Decisiones propias** (sin ventana: aplicada la recomendada):
1. Dominio de `Log`: [2⁻³², 32·ln 2], los argumentos positivos de W2–W5 según el código y `params.json` de SP-4 (el informe no los enumera). `Exp`: [−20, 2].
2. Fuera de dominio, `NaN` e infinitos: `ArgumentOutOfRangeException`.
3. Los límites del dominio son privados y se documentan en el XML de cada función; la superficie pública es `Version`, `Exp` y `Log`.
4. Polinomios: Taylor hasta r¹³ para `exp` y atanh hasta s²³ para `log`, por Horner con coeficientes constantes. El orden de las operaciones fija los bits.
5. Vectores: los 32 cambios de tramo de `exp`; en `log`, √2·2ᵉ y 2ᵉ para todos los exponentes del dominio; muestra fija por la fracción áurea (sin azar, `KeyedRandom` no existe aún en esta rama).
6. La tabla dorada va en una clase `file` dentro del fichero de tests, para no salir de los ficheros reclamados.

## Dependencias
- Depende de: production/stories/numeros-exactos/historia-005-test-arquitectura-numeros.md; historia-013-mover-ratio-a-modapi.md (carpeta `src/ModApi/Numerics/`)
- Desbloquea: historias 008 y 009 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-04 · **Criterios**: 4 de 4, más determinismo y rendimiento (aplazados: ninguno) · **Desviaciones**: aceptadas por el usuario: cierre sin soak hasta que exista SimCli (bucle-y-hash 012); vectores dorados sin rojo previo a la implementación (se congelan después de que el error pase, como pide la historia) · **Evidencias**: `DetMathExpLogTests`; tras traer `main`, build sin warnings, 521 tests en Debug y en Release y `dotnet format --verify-no-changes` limpio; soak no ejecutado
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS (494 tests en Debug y Release en la rama) · **Captura revisada por**: N/A

**Sugerencias de la revisión**:
1. `DetMathExpLogTests.cs` ronda 390 líneas: mover los vectores a `DetMathGoldenVectors.cs` en un refactor aparte (TD-008).
2. Dos tests de la referencia `decimal` comprueban dos cosas cada uno y se podrían separar (TD-009).
3. Historia 009: `OpenUnit` baja hasta 2⁻⁵³ y `Log` solo admite desde 2⁻³²; habrá que ampliar el dominio con vectores nuevos y revisar los argumentos de `Exp` en Weibull.
4. Atributos F7: con los extremos de los rangos el argumento de `exp` puede bajar de −20; su historia tendrá que ampliar el dominio.

## Decisiones fuera del diseño
Las seis de «Evidencias → Decisiones propias» · se quedan, confirmada la recomendada por el usuario, 2026-12-04:
- Dominio de `Log` [2⁻³², 32·ln 2] y de `Exp` [−20, 2] (`DetMath.cs`).
- Fuera de dominio, `NaN` e infinitos: `ArgumentOutOfRangeException` (`DetMath.cs`).
- Límites del dominio privados, documentados en el XML; superficie pública `Version`, `Exp` y `Log` (`DetMath.cs`).
- Polinomios por Horner: Taylor hasta r¹³ y atanh hasta s²³; el orden de las operaciones fija los bits (`DetMath.cs`).
- Elección de los vectores dorados: cambios de tramo y muestra por la fracción áurea (`DetMathExpLogTests.cs`).
- Tabla dorada en una clase `file` dentro del fichero de tests (`DetMathExpLogTests.cs`; ver TD-008).
