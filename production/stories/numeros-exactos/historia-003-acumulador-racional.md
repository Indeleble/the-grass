# Historia 003: Acumulador racional sin deriva

> **Épica**: numeros-exactos (`production/epics/numeros-exactos.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/dev-numeros-003
> **Versión del manifiesto**: 2026-12-03d
> **Última actualización**: 2026-12-04

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), regla 4 (k = `factor_calendario` = 1461/240)
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-09 y CA-57 (acumulador sin deriva; aquí se cubre en el tipo con CA-N003-1, sin el doble de flujo de actividad)
**Requisitos**: TR-tiempo-009, TR-tiempo-002
**ADR**: ADR-0004 — Cantidades exactas y números deterministas (estado: aprobado); ADR-0021 D1 (estado: aprobado)
**Resumen del ADR**: `RationalAccumulator` guarda un resto entero por puesto o acto; es el mismo tipo para tiempo, procesos y recursos, y vive en `TheGrass.ModApi.Numerics`.
**Versión del ADR**: ADR-0004 2026-11-30; ADR-0021 2026-12-03
**Ensamblado**: ModApi
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: k con `RationalAccumulator`; su resto es estado y entra en hash y guardado; ninguna división pierde el resto; `checked` e intermedios en 128 bits.
- Obligatorio (`ModApi`, 2026-12-03d): solo la BCL; `RationalAccumulator` vive en `TheGrass.ModApi.Numerics`, una sola implementación; mismas prohibiciones numéricas y de azar que `Simulation`. La versión semántica y la lista dorada de la superficie son de la historia 011.
- Prohibido: acumular en `double`; `float`; duplicar el tipo en `Simulation`.
- Límite: una división entera por acto.

## Criterios de aceptación
- [x] CA-N003-1: GIVEN el factor 1461/240 WHEN se hacen n actos de 1 unidad, para cada n hasta 10⁷ THEN lo entregado en total es exactamente ⌊n·1461/240⌋ y cada acto entrega 6 o 7. — `Take_UnitActsUpToTenMillion_DeliversFloorOfAccumulatedProduct`, `Take_UnitActsUpToTenMillion_EachDeliversSixOrSeven`
- [x] CA-N003-2: GIVEN un solo `Take(1_000_000_000, 1461/240)` THEN entrega ⌊10⁹·1461/240⌋ = 6.087.500.000 con resto 0. — `Take_OneBillionAtOnce_DeliversExactTotalWithoutRemainder`
- [x] CA-N003-3: GIVEN un acumulador a mitad de una serie WHEN se reconstruye otro desde su `Remainder` THEN los dos entregan la misma secuencia; GIVEN un resto fuera de [0, denominador) al reconstruir THEN se rechaza; GIVEN el factor 0 (incluido `default(Ratio)`, 0/1) al reconstruir (decisión del usuario, 2026-12-04) THEN se admite cualquier resto no negativo, un resto negativo se rechaza y, después, los actos con el factor anterior siguen la serie. — `Constructor_FromRemainderMidSeries_ContinuesTheSameSequence`, `Constructor_RemainderAtTheEdgesOfTheRange_IsKept`, `Constructor_RemainderOutOfRange_ThrowsArgumentOutOfRangeException`, `Constructor_ZeroFactor_KeepsAnyNonNegativeRemainder`, `Constructor_NegativeRemainderWithZeroFactor_ThrowsArgumentOutOfRangeException`, `Constructor_RebuiltDuringAPause_ContinuesTheSameSequenceAfterIt`
- [x] CA-N003-4: GIVEN `cantidad × numerador` mayor que `long.MaxValue` pero con cociente que cabe THEN el resultado es exacto; si el cociente no cabe, excepción. — `Take_ProductWiderThanLong_IsExact`, `Take_LargestOperandsAndRemainder_IsExact`, `Take_QuotientDoesNotFitInLong_ThrowsOverflowException`, `Take_QuotientDoesNotFitInLong_KeepsTheRemainder`
- [x] CA-N003-5 (decisión del usuario, 2026-12-04): GIVEN un resto fuera de [0, denominador) al reconstruir (con factor 0, solo si es negativo; CA-N003-3) THEN `ArgumentOutOfRangeException`; GIVEN un cociente que no cabe en `long` THEN `OverflowException`; GIVEN `default` THEN es un acumulador con resto 0 (como uno nuevo); GIVEN `Take` con cantidad negativa THEN `ArgumentOutOfRangeException` (un acto entrega y no devuelve; los ajustes se hacen con la resta de cantidades). — `Default_HasZeroRemainder`, `Take_NegativeAmount_ThrowsArgumentOutOfRangeException`, `Take_ZeroAmount_DeliversNothingAndKeepsTheRemainder` y los de CA-N003-3 y CA-N003-4
- [x] CA-N003-6 (decisión del usuario, 2026-12-04): GIVEN un resto pendiente que no es menor que el denominador reducido del factor WHEN se llama a `Take` THEN `ArgumentOutOfRangeException` (`factor`) y el resto no cambia, y el error queda por debajo de 1 unidad **por cada cambio de factor** (no para toda la serie: alternar factores muchas veces puede crear o perder unidades; se decide en la primera historia que varíe el factor a menudo); GIVEN el factor 0 (incluido `default(Ratio)`, 0/1) THEN entrega 0 y conserva el resto sin lanzar, antes de la comprobación anterior. — `Take_RemainderNotBelowTheNewDenominator_ThrowsAndKeepsTheRemainder`, `Take_RemainderBelowTheNewDenominator_IsCarriedOver`, `Take_ZeroFactor_DeliversNothingAndKeepsTheRemainder`, `Take_AfterAZeroFactorAct_ContinuesTheSameSequence`
- [x] Determinismo: la misma serie de actos da la misma secuencia de entregas y de restos. — `Take_SameSeriesOfActs_GivesSameDeliveriesAndRemainders`
- [x] Rendimiento: sin impacto esperado — una división entera por acto. — por lectura del código: un único `Int128.DivRem` en `Take`; sin medición

## Notas de implementación
- Tras n actos con el mismo factor, lo entregado es ⌊n·num/den⌋. El resto forma parte del estado de quien lo usa: el tipo debe permitir exportarlo y reconstruirlo.
- El factor entra como parámetro (`Ratio`); su valor vive en `data/` y lo lee el sistema dueño.
- El caso del agua del suelo (resto de denominador 65 536, nota de ADR-0004) no es de esta historia.
- El criterio de validación 6 de ADR-0004 pide la propiedad hasta 10⁹: en la batería se llega a 10⁷ y a 10⁹ con la forma cerrada.

## Fuera de alcance
- Serialización y hash del resto (épicas bucle-y-hash y guardado-y-carga).

## Archivos
- src/ModApi/Numerics/RationalAccumulator.cs
- tests/Simulation.Tests/Numerics/RationalAccumulatorTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Numerics/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):

`dotnet test tests/Simulation.Tests --filter FullyQualifiedName~RationalAccumulatorTests --logger "console;verbosity=minimal"`, con solo las firmas (`NotImplementedException`). Fallan los 20 casos de `RationalAccumulatorTests`:

```
Con error ...RationalAccumulatorTests.Take_OneBillionAtOnce_DeliversExactTotalWithoutRemainder
   System.NotImplementedException : The method or operation is not implemented.
Con error ...RationalAccumulatorTests.Take_NegativeAmount_ThrowsArgumentOutOfRangeException(amount: -1)
   Assert.Throws() Failure: Exception type was not an exact match
   Expected: typeof(System.ArgumentOutOfRangeException)
   Actual:   typeof(System.NotImplementedException)
Con error! - Con error: 20, Superado: 0, Omitido: 0, Total: 20
```
**Fallo inicial de CA-N003-6** (tras /revisar-codigo, 2026-12-04), mismo comando, antes de cambiar `Take`:

```
Con error ...Take_ZeroFactor_DeliversNothingAndKeepsTheRemainder(remainder: 79, amount: 5)
   Assert.Equal() Failure: Values differ  Expected: Tuple (0, 79)  Actual: Tuple (79, 0)
Con error ...Take_RemainderNotBelowTheNewDenominator_ThrowsAndKeepsTheRemainder(remainder: 79, amount: 0)
   Assert.Throws() Failure: No exception was thrown
Con error! - Con error: 7, Superado: 22, Omitido: 0, Total: 29
```

**Fallo inicial de la reconstrucción en pausa** (2026-12-04), mismo comando, antes de cambiar el constructor (3 fallan, 32 pasan; los dos casos de resto negativo ya pasaban):

```
Con error ...Constructor_ZeroFactor_KeepsAnyNonNegativeRemainder(remainder: 79)
   System.ArgumentOutOfRangeException : remainder ('79') must be less than '1'. (Parameter 'remainder')
Con error ...Constructor_RebuiltDuringAPause_ContinuesTheSameSequenceAfterIt
   System.ArgumentOutOfRangeException : remainder ('59') must be less than '1'. (Parameter 'remainder')
Con error! - Con error: 3, Superado: 32, Omitido: 0, Total: 35
```

**Verde final** (lo rellena /dev-story):

- `dotnet build`: compilación correcta, 0 advertencias, 0 errores.
- `dotnet format --verify-no-changes`: sin cambios.
- `dotnet test tests/Simulation.Tests`: 224 pasan, 0 fallan, 0 omitidos.

**Desviaciones** (/dev-story, 2026-12-04):
- Implementada en la propia sesión, sin `godot-csharp-specialist` (sesiones en paralelo sin subagentes por defecto).
- Sin `/soak-test`: aún no existe SimCli y ningún sistema usa todavía el tipo.
- Un commit de refactor (2026-12-04): mensaje propio en la excepción de `Take` cuando el resto no es menor que el denominador; mismo tipo y parámetro, sin test nuevo.

**Decisiones propias** (/dev-story, modo sin ventana):
- Se reconstruye con `new RationalAccumulator(resto, factor)`; el intervalo válido es [0, `factor.Denominator`) del factor reducido (80 para 1461/240). `RationalAccumulator.cs`.
- Decisión del usuario, 2026-12-04: `Take` rechaza un factor negativo con `ArgumentOutOfRangeException`, porque un acto no devuelve y el resto saldría de [0, denominador). `RationalAccumulator.cs`.
- Decisión del usuario, 2026-12-04: el acumulador no guarda el factor; si cambia, `Take` exige que el resto sea menor que el nuevo denominador reducido (CA-N003-6). El resto pasa a leerse en partes del nuevo denominador, con un error menor de 1 unidad por cada cambio de factor. `RationalAccumulator.cs`.
- Decisión del usuario, 2026-12-04: los cambios de factor se dejan como están; el error acumulado al alternar factores se decide en la primera historia que varíe el factor a menudo.
- Decisión del usuario, 2026-12-04: al reconstruir con factor 0 se admite cualquier resto no negativo (CA-N003-3). `RationalAccumulator.cs`.
- Un acto rechazado deja el resto como estaba.
- Decisión del usuario, 2026-12-04: la cantidad 0 se admite (solo se rechazan las negativas).
- Decisión del usuario, 2026-12-04: el factor 0 entrega 0 y conserva el resto sin lanzar, porque una eficiencia 0 es normal (CA-N003-6). `RationalAccumulator.cs`.
- Es un `struct` mutable: en un campo `readonly` o devuelto por una propiedad, `Take` actúa sobre una copia; lo advierte el `<summary>` del tipo.
- `struct` sin igualdad propia ni `IComparable<T>`: nada compara acumuladores.

## Dependencias
- Depende de: production/stories/numeros-exactos/historia-012-ratio-default-cero.md (y, por ella, de la 013 y la 001)
- Desbloquea: Ninguna en estas tres épicas

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. — sin soak: desviación aceptada por el usuario hasta que exista SimCli.
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. — N/A, no cambia lo visible.
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-04 · **Criterios**: 8 de 8 (aplazados: ninguno; el de rendimiento, por lectura del código) · **Desviaciones**: sin `/soak-test`, aceptada por el usuario hasta que exista SimCli; implementada sin `godot-csharp-specialist` · **Evidencias**: `dotnet build` con 0 advertencias, `dotnet test tests/Simulation.Tests` 224 de 224, `dotnet format --verify-no-changes` sin cambios; sin soak ni capturas
**Revisión**: /revisar-codigo (segunda ronda) APPROVED WITH SUGGESTIONS, sin cambios obligatorios · **Captura revisada por**: N/A
**Aviso para la historia de guardado**: al reconstruir con factor 0 se admite un resto mayor que el denominador del factor anterior; un resto corrupto en un guardado hecho en pausa no se rechazaría al cargar, sino en el primer `Take` con factor distinto de 0.

## Decisiones fuera del diseño
- `Take` rechaza un factor negativo (`RationalAccumulator.cs`) · se queda, 2026-12-04
- El acumulador no guarda el factor; `Take` exige que el resto sea menor que el nuevo denominador reducido (`RationalAccumulator.cs`) · se queda, 2026-12-04
- La cantidad 0 se admite (`RationalAccumulator.cs`) · se queda, 2026-12-04
- El factor 0 entrega 0 y conserva el resto (`RationalAccumulator.cs`) · se queda, 2026-12-04
- Cada cambio de factor deja un error menor de 1 unidad; el acumulado al alternar factores se decide en la primera historia que varíe el factor a menudo (`RationalAccumulator.cs`) · se queda, 2026-12-04
- Al reconstruir con factor 0 se admite cualquier resto no negativo (`RationalAccumulator.cs`) · se queda, 2026-12-04
- `struct` mutable sin igualdad propia ni `IComparable<T>` (`RationalAccumulator.cs`) · se queda, 2026-12-04
- Un acto que desborda deja el resto como estaba (`RationalAccumulator.cs`) · se queda, 2026-12-04
