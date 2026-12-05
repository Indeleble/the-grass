# Historia 004: Reparto entero que conserva el total

> **Épica**: numeros-exactos (`production/epics/numeros-exactos.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/dev-numeros-004
> **Versión del manifiesto**: 2026-12-04b
> **Última actualización**: 2026-12-04

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), sección «Pendiente de arquitectura»; criterios de ADR-0004 (D3, «Criterios de validación» 7)
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-09 (diferencia 0 entre calcular de una vez y por partes)
**Requisitos**: TR-determinismo-004
**ADR**: ADR-0004 — Cantidades exactas y números deterministas (estado: aprobado)
**Resumen del ADR**: repartir un total entre partes usa un reparto entero cuya suma es el total por construcción, con las partes en orden fijo.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: ninguna división pierde el resto; aritmética `checked` e intermedios en 128 bits.
- Obligatorio (2026-12-03d): `Apportion` vive en `TheGrass.Simulation`, no en `ModApi`.
- Prohibido: resolver por «el primero que llega» ni por el orden de un contenedor, de registro o de carga; `double` en cantidades; `float`.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [x] CA-N004-1: GIVEN un total 100 y pesos (1, 1, 1) WHEN se reparte THEN las partes suman 100 exactamente, ninguna difiere de otra en más de 1 y el resultado es el mismo en cada ejecución. — `Split_HundredIntoThreeEqualWeights_SumsToHundredWithPartsWithinOne`, `Split_UnevenDivision_PlacesTheRemainderInTheDocumentedParts`
- [x] CA-N004-2: GIVEN totales y pesos generados con una secuencia fija de casos (incluidos total 0, pesos 0 intercalados y totales cercanos a `long.MaxValue`) THEN la suma de las partes es siempre el total y una parte de peso 0 recibe 0. — `Split_GeneratedCases_SumsToTotalAndStaysWithinOneOfTheExactShare`, `Split_BoundaryValues_GivesTheExactParts`
- [x] CA-N004-3: GIVEN una lista vacía de pesos, todos los pesos 0 o algún peso negativo con total distinto de 0 THEN se lanza una excepción; GIVEN un total negativo THEN también. — `Split_TotalWithoutPositiveWeights_ThrowsArgumentException`, `Split_NegativeWeight_ThrowsArgumentOutOfRangeException`, `Split_NegativeTotal_ThrowsArgumentOutOfRangeException`
- [x] Determinismo: el reparto depende solo del total y de los pesos en su orden. — `Split_ReusedDirtyBuffer_GivesTheSamePartsAsAFreshOne`, `Split_UnevenDivision_PlacesTheRemainderInTheDocumentedParts`
- [x] Rendimiento: sin impacto esperado — sin asignaciones (partes en un `Span<long>` del llamador). — `Split_RepeatedCalls_AllocatesNothing`

## Notas de implementación
- `Apportion` se queda en `TheGrass.Simulation.Numerics` (ADR-0021 D1: un mod no la necesita).
- `Apportion.Split(total, weights, parts)`. A qué parte va el resto se documenta junto al método y no cambia después (cambia partidas).
- Un total negativo se rechaza: ninguna regla de ADR-0004 lo pide.

## Fuera de alcance
- Reglas de destino de un resto de cada sistema (TR-recur-002, TR-alm-002).

## Archivos
- src/Simulation/Numerics/Apportion.cs
- tests/Simulation.Tests/Numerics/ApportionTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Numerics/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):

`dotnet test tests/Simulation.Tests --filter FullyQualifiedName~ApportionTests --logger "console;verbosity=minimal"`, con solo la firma (`NotImplementedException`). Fallan los 32 casos de `ApportionTests`:

```
Con error ...ApportionTests.Split_HundredIntoThreeEqualWeights_SumsToHundredWithPartsWithinOne
   System.NotImplementedException : The method or operation is not implemented.
Con error ...ApportionTests.Split_WeightSumBeyondLong_ThrowsOverflowException
   Assert.Throws() Failure: Exception type was not an exact match
   Expected: typeof(System.OverflowException)
   Actual:   typeof(System.NotImplementedException)
Con error! - Con error:    32, Superado:     0, Omitido:     0, Total:    32
```
**Verde final** (lo rellena /dev-story):

- `dotnet build`: compilación correcta, 0 advertencias, 0 errores.
- `dotnet format --verify-no-changes`: sin cambios.
- `dotnet test tests/Simulation.Tests`: 256 pasan, 0 fallan, 0 omitidos.

**Desviaciones** (/dev-story, 2026-12-04):
- Implementada en la propia sesión, sin `godot-csharp-specialist` (sesiones en paralelo sin subagentes por defecto).
- Sin `/soak-test`: aplazado hasta que exista SimCli; ningún sistema usa todavía el tipo.
- `/story-readiness` no se había ejecutado en esta sesión.
- Manifiesto: reglas de la historia actualizadas de 2026-12-03c a 2026-12-04b (opción (a), respuesta del usuario); sin cambios en criterios ni en alcance.

**Decisiones propias** (/dev-story, modo sin ventana):
- (confirmado por el usuario, 2026-12-05) Destino del resto: parte i = ⌊total·W(i)/W⌋ − ⌊total·W(i−1)/W⌋, con W(i) la suma de pesos hasta i. (100; 1, 1, 1) da (33, 33, 34). `Apportion.cs`.
- (confirmado por el usuario, 2026-12-05) La suma de los pesos tiene que caber en `long`; si no, `OverflowException`. `Apportion.cs`.
- (confirmado por el usuario, 2026-12-05) Un peso negativo se rechaza también con total 0; lista vacía o todos los pesos 0 con total 0 se admiten y dan partes 0. `Apportion.cs`.
- (confirmado por el usuario, 2026-12-05) Excepciones: total negativo y peso negativo, `ArgumentOutOfRangeException` (`total`, `weights`); total positivo sin ningún peso positivo, `ArgumentException` (`weights`); `parts` con otra longitud que `weights`, `ArgumentException` (`parts`). `Apportion.cs`.
- (confirmado por el usuario, 2026-12-05) Una llamada rechazada no toca `parts`. `Apportion.cs`.

## Dependencias
- Depende de: production/stories/numeros-exactos/historia-001-ratio-exacto.md
- Desbloquea: Ninguna en estas tres épicas

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. — sin soak: desviación aceptada por el usuario hasta que exista SimCli.
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. — N/A, no cambia lo visible.
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-04 · **Criterios**: 5 de 5 (aplazados: ninguno) · **Desviaciones**: sin `/soak-test` (NOT ASSESSED, aún no existe SimCli), aceptada por el usuario; implementada sin `godot-csharp-specialist`; `/story-readiness` no se ejecutó · **Evidencias**: `dotnet build` con 0 advertencias, `dotnet test tests/Simulation.Tests` 256 de 256, `dotnet format --verify-no-changes` sin cambios; test `a3fba8d` antes que feat `d2f0df3`; sin soak ni capturas
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS, sin cambios obligatorios (hecha en la sesión que implementó, sin contexto limpio) · **Captura revisada por**: N/A

**Sugerencias de la revisión** (no aplicadas por decisión del usuario, 2026-12-04):
- El resto cae siempre en las mismas posiciones: con pesos (1, 1, 1), el total 1 da (0, 0, 1). Un sistema que repita el reparto en el mismo orden favorece siempre a las mismas partes; tenerlo presente en la primera historia que lo use así.
- Subir el total puede bajar una parte: con pesos (3, 1, 3), el total 2 da (0, 1, 1) y el total 3 da (1, 0, 2). No sirve calcular entregas incrementales restando dos repartos.
- Solape de `weights` y `parts`: con el mismo búfer funciona, pero un solape desplazado daría un resultado erróneo. No está documentado ni probado.

## Decisiones fuera del diseño
- Regla del resto por reparto acumulado (`Apportion.cs`) · se queda, confirmada por el usuario, 2026-12-04
- La suma de los pesos tiene que caber en `long`; si no, `OverflowException` (`Apportion.cs`) · se queda con la recomendada, 2026-12-04; se enseña al cerrar la épica
- Con total 0, un peso negativo se rechaza; lista vacía o todos los pesos 0 dan partes 0 (`Apportion.cs`) · se queda con la recomendada, 2026-12-04; se enseña al cerrar la épica
- Excepciones de cada rechazo, según «Decisiones propias» (`Apportion.cs`) · se queda con la recomendada, 2026-12-04; se enseña al cerrar la épica
- Una llamada rechazada no modifica `parts` (`Apportion.cs`) · se queda con la recomendada, 2026-12-04; se enseña al cerrar la épica
