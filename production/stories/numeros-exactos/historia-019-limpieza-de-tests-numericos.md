# Historia 019: Limpieza de los tests numéricos

> **Épica**: numeros-exactos (`production/epics/numeros-exactos.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/dev-numeros-019
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-05

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), determinismo
**Pruebas**: vectores dorados de ADR-0004
**Requisitos**: TR-determinismo-003
**ADR**: ADR-0004 — Cantidades y reales (estado: aprobado)
**Resumen del ADR**: reales en `double` con `DetMath` propio y vectores dorados.
**Versión del ADR**: 2026-11-30
**Ensamblado**: tests
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: los vectores dorados no cambian de valor.
- Prohibido: perder casos al mover tests.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [x] TD-008: vectores dorados y ayudantes en un solo sitio, sin repetirse entre los tres archivos de `DetMath` (refactor). — `DetMathGoldenVectors.cs` (`DetMathVectors`, `DetMathGoldenVectors`); `*_GoldenVectors*_AreBitIdentical`
- [x] TD-009: los tests que comprueban dos cosas quedan separados. — `DecimalReference{Exp,Log,Sin,Cos}_*`, `DecimalReferenceFromDouble_*`, `Pow_IntegerExponent_*`, `*_FromSeveralThreads_*`, `{Unit,OpenUnit}_OverTheSample_StaysInItsInterval`
- [x] TD-034: `ExpMin`/`LogMin` del primer dominio tienen un nombre que lo dice. — `FirstExpMin`, `FirstExpMax`, `FirstLogMin`, `FirstLogMax`
- [x] TD-033: la exponencial de referencia en `decimal` vive en `DecimalReference` (refactor). — `DecimalReference.Exp(decimal)`; `Weibull_SampleAndTails_*`, `StandardNormal_SampleTailsAndPieceChanges_*`
- [x] TD-032: `RingPoint` tiene una comprobación que no repite la fórmula de la implementación. — `RingPoint_ShareOfTheRingAreaInsideTheRadius_IsTheRadiusDraw`, `RingPoint_DirectionOfTheCoordinates_IsTheDrawnShareOfATurn`, `RingPoint_DistanceOfTheCoordinatesFromTheCentre_IsTheRadius`
- [x] Los valores dorados son los mismos y no se pierde ningún caso. — vectores dorados en verde sin cambios en `src/`; casos numéricos 483 → 498, batería 1679 → 1694

## Notas de implementación
- Origen: triaje de deuda del 2026-12-04.
- Son 7 archivos: antes de `/dev-story` hace falta el permiso del usuario; sin él, TD-033 sale de la historia.
- **Permiso dado (2026-12-05):** el usuario permite los 7 archivos, con TD-033 incluida.

## Fuera de alcance
- Cambios en `DetMath` o en las distribuciones.

## Archivos
- tests/Simulation.Tests/Numerics/DetMathExpLogTests.cs
- tests/Simulation.Tests/Numerics/DetMathTrigTests.cs
- tests/Simulation.Tests/Numerics/DetMathPowAndConversionTests.cs
- tests/Simulation.Tests/Numerics/DetMathGoldenVectors.cs (nuevo)
- tests/Simulation.Tests/Numerics/DistributionsTests.cs
- tests/Simulation.Tests/Numerics/NormalReference.cs
- tests/Simulation.Tests/Numerics/DecimalReference.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: toda la batería en verde antes y después.
**Fallo inicial** (lo rellena /dev-story): no hay fase roja: la historia solo cambia tests y no hay comportamiento nuevo (antes: 483 casos numéricos y 1679 en total, en verde). Para comprobar que las tres comprobaciones nuevas de `RingPoint` detectan un punto erróneo, se falseó cada una un momento dentro del propio test (radio lineal en vez de uniforme en área, `Atan2` con `X` e `Y` cambiadas, suma de valores absolutos como distancia); no se tocó `src/` y el falseo no está en ningún commit.
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~RingPoint_ShareOf|FullyQualifiedName~RingPoint_DirectionOf|FullyQualifiedName~RingPoint_DistanceOf"`
```
RingPoint_DistanceOfTheCoordinatesFromTheCentre_IsTheRadius [FAIL]  Expected: 179,73772434886533  Actual: 253,94409246178481
RingPoint_ShareOfTheRingAreaInsideTheRadius_IsTheRadiusDraw [FAIL]  Actual: -0,1854819823212633491241390525
RingPoint_DirectionOfTheCoordinates_IsTheDrawnShareOfATurn [FAIL]   Actual: 0,25
Con error: 3, Superado: 0
```
**Verde final** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests` — 1694 pasan, 0 fallan (numéricos: 498); build sin warnings; `dotnet format --verify-no-changes` OK.

| Casos numéricos | Antes | Después |
|---|---|---|
| Total | 483 | 498 |
| Separados en `DetMath` (TD-009) | | +9 |
| Nuevos de `RingPoint` (TD-032) | | +3 |
| Separados en distribuciones (revisión) | | +3 |

**Soak**: no aplica (solo tests).

## Desviaciones y decisiones
- Sin commit `feat` ni fase roja: no hay implementación. Commits: refactor (TD-008 y TD-034), refactor (TD-033), test (TD-009), test (TD-032), y dos de la revisión.
- Implementada en la propia sesión, sin subagente (ahorro de tokens).
- `DecimalReference.Exp(decimal)` es la serie exacta que ya existía, ahora pública; sustituye a la corrección de primer orden de `NormalReference.Exp`.
- De la revisión: el logaritmo de referencia en `decimal` también pasa a `DecimalReference`, y se separan dos tests de distribuciones que comprobaban varias cosas.
- `DistributionGoldenVectors` se queda en `DistributionsTests.cs`: TD-008 nombra los tres archivos de `DetMath`.
- La tolerancia geométrica de `RingPoint` (1e-11) es técnica, del test.

## Dependencias
- Depende de: production/stories/numeros-exactos/historia-009-distribuciones.md
- Desbloquea: nada

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-05 · **Criterios**: 6 de 6 (aplazados: ninguno) · **Veredicto**: COMPLETE WITH NOTES
**Desviaciones** (aceptadas por el usuario): sin fase roja ni commit `feat` porque solo cambian tests; 7 archivos, con permiso del 2026-12-05. Sugerencia de la revisión sobre el tamaño de `DistributionsTests.cs`: descartada.
**Evidencias**: en el cierre, build con 0 advertencias; `dotnet test tests/Simulation.Tests` 1694 de 1694 (numéricos 498 de 498); `dotnet format --verify-no-changes` sin cambios; las 960 entradas de vectores dorados de los archivos tocados son las mismas en `main` y en la rama; sin cambios en `src/` ni `data/`. Soak: no aplica (solo tests).
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS, sin cambios obligatorios (en la sesión de desarrollo) · **Captura revisada por**: N/A

## Decisiones fuera del diseño
- `DecimalReference.Exp(decimal)`, la serie exacta que ya existía, es pública y sustituye a la corrección de primer orden de `NormalReference.Exp` (`DecimalReference.cs`) · se queda, 2026-12-05
- El logaritmo de referencia en `decimal` también vive en `DecimalReference`, y se separan dos tests de distribuciones que comprobaban varias cosas · se queda, 2026-12-05
- `DistributionGoldenVectors` se queda en `DistributionsTests.cs` · se queda, 2026-12-05
- Tolerancia geométrica de `RingPoint` de 1e-11, valor técnico del test (`DistributionsTests.cs`) · se queda, 2026-12-05
