# Historia 015: El test de arquitectura tapa las otras puertas a las matemáticas no deterministas

> **Épica**: numeros-exactos (`production/epics/numeros-exactos.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/dev-numeros-015
> **Versión del manifiesto**: 2026-12-04b
> **Última actualización**: 2026-12-04

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), sección «Pendiente de arquitectura»; criterios de ADR-0004 (D5, D6, pauta «Test de arquitectura»)
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-35b (comparación exacta, no en coma flotante)
**Requisitos**: TR-determinismo-003
**ADR**: ADR-0004 — Cantidades exactas y números deterministas (estado: aprobado)
**Resumen del ADR**: las funciones trascendentes y la FMA del sistema no son reproducibles entre equipos; el código usa `DetMath`. El ADR nombra `System.Math` y `MathF`; esta historia cubre las demás vías a las mismas operaciones (decisión del usuario, 2026-12-04, a partir de las sugerencias 1 y 2 de la revisión de la historia 005).
**Versión del ADR**: 2026-11-30
**Ensamblado**: Simulation y ModApi (solo el test)
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: test sin `float`, `MathF`, miembros prohibidos de `System.Math`, intrínsecos ni `Vector<T>` (metadatos e IL), con la única lista cerrada del caudal.
- Prohibido: ampliar la lista de exención sin decisión del usuario.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [x] CA-N015-1: GIVEN tipos de prueba que llaman a `double.Exp`, `double.Log`, `double.Sin`, `double.Pow` y `double.FusedMultiplyAdd` y a un miembro de cada familia restante de la lista de «Notas de implementación» WHEN el comprobador los analiza THEN detecta cada uno y nombra el tipo y el miembro. — `ForbiddenDoubleMember_IsReported`, `ForbiddenDoubleMemberTakenAsDelegate_IsReported`
- [x] CA-N015-2: GIVEN un método genérico que llama a una función prohibida a través de una interfaz de `System.Numerics` (por ejemplo `T.Exp` con `T : IExponentialFunctions<T>`) THEN se detecta. — `ForbiddenMemberThroughNumericsInterface_IsReported`
- [x] CA-N015-3: GIVEN llamadas a `Math.SinCos`, `Math.Asinh`, `Math.Acosh`, `Math.Atanh`, `Math.ReciprocalEstimate` y `Math.ReciprocalSqrtEstimate` THEN se detectan. — `ForbiddenMathMember_IsReported`
- [x] CA-N015-4: GIVEN un campo, un parámetro o una variable local de tipo `System.Numerics.Vector2`, `Vector3`, `Vector4`, `Quaternion`, `Plane`, `Matrix3x2` o `Matrix4x4` THEN se detecta cada uno. — `NumericsFloatStruct_IsReportedAsFieldParameterAndLocal`, `ExemptType_MayNotUseBannedNumerics`
- [x] CA-N015-5: GIVEN llamadas a `double.Sqrt`, `Abs`, `Floor`, `Round` y `ScaleB`, y usos de `System.Numerics.BigInteger` THEN no se marcan. — `AllowedDoubleMembersAndBigInteger_AreNotReported`
- [x] CA-N015-6: GIVEN `TheGrass.Simulation` y `TheGrass.ModApi` THEN no hay ningún hallazgo, y la lista de exención sigue vacía. — `Simulation_HasNoForbiddenNumericUse`, `ModApi_HasNoForbiddenNumericUse`, `ProductionExemptionList_IsEmpty`
- [x] Rendimiento: sin impacto esperado — solo tests.

## Notas de implementación
- Se amplía el comprobador de la historia 005; sin dependencias nuevas.
- Miembros prohibidos en `System.Double` y en las interfaces de `System.Numerics` que los declaran: `Exp`, `ExpM1`, `Exp2`, `Exp2M1`, `Exp10`, `Exp10M1`, `Log`, `LogP1`, `Log2`, `Log2P1`, `Log10`, `Log10P1`, `Pow`, `Sin`, `Cos`, `Tan`, `SinCos`, `SinPi`, `CosPi`, `TanPi`, `SinCosPi`, `Asin`, `Acos`, `Atan`, `Atan2`, `AsinPi`, `AcosPi`, `AtanPi`, `Atan2Pi`, `Sinh`, `Cosh`, `Tanh`, `Asinh`, `Acosh`, `Atanh`, `Cbrt`, `Hypot`, `RootN`, `FusedMultiplyAdd`, `ReciprocalEstimate`, `ReciprocalSqrtEstimate`.
- Si algún miembro de la lista no existe en la versión de .NET del proyecto, se omite y se dice en el informe.
- El almacén exento del caudal no admite ninguno de estos miembros ni tipos.

## Fuera de alcance
- Historia 006: azar, reloj y referencias entre ensamblados.
- Restricciones de genéricos, argumentos de atributos y nombres obsoletos en la lista de exención (sugerencias 3 y 4 de la historia 005).
- Qué cuenta como «almacenamiento» al guardar o calcular el hash del caudal (épica del agua).
- Cambiar ADR-0004 o el manifiesto.

## Archivos
- tests/Simulation.Tests/Arquitectura/ForbiddenApiScanner.cs
- tests/Simulation.Tests/Arquitectura/ForbiddenNumericFixtures.cs
- tests/Simulation.Tests/Arquitectura/ForbiddenNumericApiTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Arquitectura/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):

`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~ForbiddenNumericApiTests" --logger "console;verbosity=minimal"`, con el comprobador sin tocar. La solución compila y los 65 casos nuevos de detección fallan por aserción (`Assert.Contains() Failure: Item not found in collection`):

- `ForbiddenDoubleMember_IsReported` (41 casos) y `ForbiddenDoubleMemberTakenAsDelegate_IsReported` (CA-N015-1)
- `ForbiddenMemberThroughNumericsInterface_IsReported` (8 casos, CA-N015-2)
- `ForbiddenMathMember_IsReported` (los 6 miembros nuevos, CA-N015-3)
- `NumericsFloatStruct_IsReportedAsFieldParameterAndLocal` (7 casos, CA-N015-4)
- `ExemptType_MayNotUseBannedNumerics` (2 casos)

```
Not found:  ForbiddenUse { TypeName = TheGrass.Simulation.Tests.Arquitectura.ForbiddenDoubleFixture, MemberName = DelegateToExp, Kind = Instruction, Api = System.Double.Exp }
Con error! - Con error:    65, Superado:    51, Omitido:     0, Total:   116
```

`AllowedDoubleMembersAndBigInteger_AreNotReported` (CA-N015-5) y los de `Simulation` y `ModApi` (CA-N015-6) son guardas contra falsos positivos: pasan antes y después.
**Verde final** (lo rellena /dev-story):

- `dotnet build TheGrass.sln`: 0 advertencias, 0 errores.
- `dotnet format TheGrass.sln --verify-no-changes`: sin cambios.
- `dotnet test tests/Simulation.Tests --logger "console;verbosity=minimal"`: 372 pasan, 0 fallan.
- La clase `ForbiddenNumericApiTests` también en `-c Release`: 116 pasan, 0 fallan.
- `Simulation` y `ModApi` sin hallazgos; `ProductionFloatStorageExemptions` vacía.
- Soak: no se ejecuta; la historia solo añade tests (no cambia la simulación).

**Desviaciones**: la rama es la de la sesión en paralelo (`sesion/dev-numeros-015`). Sin subagentes (`.claude/rules/sesiones.md`): la propia sesión hizo el papel del programador con los mismos pasos. Todos los miembros de la lista existen en .NET 8: no se omite ninguno.

**Decisiones propias**:
- Una sola lista de miembros para `System.Math`, `System.Double` y las siete interfaces que los declaran (`ForbiddenApis`).
- Un miembro referenciado se atribuye solo a su tipo declarante, no a los argumentos genéricos de este: sin eso, `Journal<double>.Log` daría un falso `System.Double.Log` (guarda en `AllowedDoubleFixture`).
- Los tests cubren los 41 miembros de la lista en `double`, no solo uno por familia, y uno por cada interfaz.

## Dependencias
- Depende de: production/stories/numeros-exactos/historia-005-test-arquitectura-numeros.md
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. — N/A: solo añade tests.
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. — N/A: nada visible.
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-04 · **Criterios**: 6 de 6, más el de rendimiento (aplazados: ninguno) · **Desviaciones**: ninguna bloqueante; sin soak (la historia solo añade tests; el usuario acepta cerrar sin él hasta que exista SimCli) · **Evidencias**: tras `git merge main` (con azar-determinista 001), build 0 advertencias, `dotnet format --verify-no-changes` sin cambios, 399/399 tests; test (`6cb2f8d`) antes que la implementación (`c4e3b76`)
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS, sin cambios obligatorios · **Captura revisada por**: N/A

### Sugerencias de la revisión (no obligatorias)
1. Siguen sin detectarse `System.Numerics.Complex`, `System.Half`, `NFloat` y `BigInteger.Log`/`Log10` (deducido leyendo el código, sin test). Pendiente de decisión del usuario; no se anota como deuda.
2. Los comentarios de `ForbiddenApiScanner.cs:28` y `ForbiddenNumericFixtures.cs:9` citan solo ADR-0004 D5/D6 y la lista ya es más amplia.
3. Si los tests crecen, separar por familias la clase de tests y los fixtures.

## Decisiones fuera del diseño
Son decisiones menores: se quedan con la recomendada y se enseñarán juntas al cerrar la épica.
- Una sola lista de miembros para `System.Math`, `System.Double` y las siete interfaces que los declaran (`ForbiddenApis`) · se queda, 2026-12-04
- Un miembro referenciado se atribuye solo a su tipo declarante, no a los argumentos genéricos de este (`ForbiddenApiScanner.cs`; guarda en `AllowedDoubleFixture`) · se queda, 2026-12-04
- Los tests cubren los 41 miembros de la lista en `double`, y uno por cada interfaz (`ForbiddenNumericApiTests.cs`) · se queda, 2026-12-04
