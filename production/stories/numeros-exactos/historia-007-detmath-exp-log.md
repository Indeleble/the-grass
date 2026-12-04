# Historia 007: `DetMath` exponencial y logaritmo con vectores dorados

> **Épica**: numeros-exactos (`production/epics/numeros-exactos.md`)
> **Estado**: En curso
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
- [ ] CA-N007-1: GIVEN la tabla dorada de (argumento → resultado) en bits hexadecimales, con los bordes del dominio, los cambios de tramo de la reducción de rango y una muestra fija WHEN se evalúan `Exp` y `Log` THEN la igualdad es bit a bit en Debug y en Release.
- [ ] CA-N007-2: GIVEN esa muestra y una referencia de alta precisión en `decimal` (solo en tests) THEN el error relativo está dentro de la tolerancia del test, no mayor que 1e-12.
- [ ] CA-N007-3: GIVEN un argumento fuera del dominio declarado, `NaN` o un infinito THEN se lanza una excepción.
- [ ] CA-N007-4: GIVEN `DetMath.Version` THEN vale 1.
- [ ] Determinismo: los mismos argumentos dan los mismos bits desde 1 y desde varios hilos.
- [ ] Rendimiento: sin impacto esperado — aún no hay paso; se anota el coste medido por llamada.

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

## Dependencias
- Depende de: production/stories/numeros-exactos/historia-005-test-arquitectura-numeros.md; historia-013-mover-ratio-a-modapi.md (carpeta `src/ModApi/Numerics/`)
- Desbloquea: historias 008 y 009 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
