# Historia 005: El test de arquitectura prohíbe `float` y las matemáticas no deterministas

> **Épica**: numeros-exactos (`production/epics/numeros-exactos.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-numeros-005
> **Versión del manifiesto**: 2026-12-04b
> **Última actualización**: 2026-12-04

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), sección «Pendiente de arquitectura»; criterios de ADR-0004 (pautas «Test de arquitectura», «Criterios de validación» 9 y nota del 2026-12-02)
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-35b (comparación exacta, no en coma flotante)
**Requisitos**: TR-determinismo-003, TR-agua-023
**ADR**: ADR-0004 — Cantidades exactas y números deterministas (estado: aprobado); ADR-0001 — Método del agua (estado: aprobado), solo la exención del caudal
**Resumen del ADR**: un test recorre metadatos e IL de `Simulation` y `ModApi` y falla ante `float`, `MathF`, trascendentes de `System.Math`, FMA, intrínsecos o `Vector<T>`; la única exención es el almacén del caudal en `float32`, por lista nominal y cerrada.
**Versión del ADR**: ADR-0004 2026-11-30; ADR-0001 2026-11-29
**Ensamblado**: Simulation y ModApi (solo el test)
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: test sin `float`, `MathF`, miembros prohibidos de `System.Math`, intrínsecos ni `Vector<T>` en `Simulation` y `ModApi` (metadatos e IL), con la única lista cerrada del caudal.
- Obligatorio: la exención es el caudal por cara, el de canal y el del enlace de conducto en `float32`, solo como almacén dentro de los tipos ya exentos (lista nominal).
- Prohibido: ampliar la lista sin decisión del usuario; en `ModApi` no hay exenciones.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [x] CA-N005-1: GIVEN los ensamblados `TheGrass.Simulation` y `TheGrass.ModApi` WHEN se ejecuta el test THEN no hay ningún hallazgo. — `Simulation_HasNoForbiddenNumericUse`, `ModApi_HasNoForbiddenNumericUse`
- [x] CA-N005-2: GIVEN tipos de prueba en el ensamblado de tests con un campo, un parámetro y una variable local `float`, y llamadas a `Math.Exp`, `Math.FusedMultiplyAdd` y `MathF`, un uso de `System.Runtime.Intrinsics` y uno de `Vector<T>` WHEN el mismo comprobador los analiza THEN detecta cada uno y nombra el tipo y el miembro. — `FloatField_IsReported`, `FloatParameter_IsReported`, `FloatReturnType_IsReported`, `FloatLocal_IsReported`, `FloatInsideMethodBody_IsReported`, `FloatInImplementedInterface_IsReported`, `ForbiddenMathMember_IsReported`, `ForbiddenMathMemberTakenAsDelegate_IsReported`, `MathF_IsReported`, `Intrinsics_AreReported`, `NumericsVector_IsReported`
- [x] CA-N005-3: GIVEN llamadas a `Math.Sqrt`, `Abs`, `Floor`, `Round`, `ScaleB` y `BigMul` THEN no se marcan. — `AllowedMathMembers_AreNotReported`
- [x] CA-N005-4: GIVEN un tipo de prueba con un almacén `float` incluido por nombre completo en la lista de exención THEN solo se admite su almacenamiento; un local o un cálculo en `float` en otro tipo sigue fallando. La lista de producción nace vacía. — `ExemptType_MayStoreFloat`, `StorageNotListedByFullName_IsReported`, `ExemptType_MayOnlyStore`, `Exemption_DoesNotReachOtherTypes`, `ProductionExemptionList_IsEmpty`
- [x] Rendimiento: sin impacto esperado — solo tests.

## Notas de implementación
- `System.Reflection.Metadata` (viene con .NET): sin dependencias nuevas.
- Miembros prohibidos: `Math.Exp`, `Log`, `Log2`, `Log10`, `Pow`, `Sin`, `Cos`, `Tan`, `Asin`, `Acos`, `Atan`, `Atan2`, `Sinh`, `Cosh`, `Tanh`, `Cbrt`, `FusedMultiplyAdd`; todo `MathF`.
- La lista de exención se rellena con los tipos de estado de `TheGrass.Simulation.Water` cuando existan (épica del agua).
- Rojo inicial del TDD: el test de CA-N005-2 sin comprobador.

## Fuera de alcance
- Historia 006: azar, reloj y referencias entre ensamblados.

## Archivos
- tests/Simulation.Tests/Arquitectura/ForbiddenApiScanner.cs
- tests/Simulation.Tests/Arquitectura/ForbiddenNumericFixtures.cs
- tests/Simulation.Tests/Arquitectura/ForbiddenNumericApiTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Arquitectura/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --filter FullyQualifiedName~ForbiddenNumericApiTests --logger "console;verbosity=minimal"`, con el comprobador solo en firmas (los 50 casos fallan):
```
Con error ...ForbiddenNumericApiTests.NumericsVector_IsReported(method: "GenericVector", api: "System.Numerics.Vector`1")
   System.NotImplementedException : The method or operation is not implemented.
     at ...ForbiddenApiScanner.Scan(Assembly assembly, IReadOnlyCollection`1 floatStorageExemptions)
Con error ...ForbiddenNumericApiTests.ProductionExemptionList_IsEmpty
   System.NotImplementedException : The method or operation is not implemented.
     at ...ForbiddenApiScanner.get_ProductionFloatStorageExemptions()
Con error! - Con error: 50, Superado: 0, Omitido: 0, Total: 50
```
**Verde final** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --logger "console;verbosity=minimal"`: 274 pasan, 0 fallan, en Debug y en Release (`-c Release`). `dotnet build` sin warnings y `dotnet format --verify-no-changes` sin cambios. `Simulation` y `ModApi`: ningún hallazgo; lista de exención vacía.
**Soak:** no aplica; la historia solo añade tests y no cambia la simulación.

## Desviaciones y decisiones
- `/story-readiness` no se ejecutó antes de empezar.
- Implementada en la propia sesión, sin `godot-csharp-specialist` (regla de ahorro de tokens de `sesiones.md`).
- Manifiesto actualizado de 2026-12-03c a 2026-12-04b: sin efecto en criterios ni alcance.
- Un fixture estaba mal tras el rojo: `Constant() => 1.5f` con retorno `double` no emite ningún `float` (el compilador pliega la constante). Pasa a devolver `object`, en commit `test` aparte antes del `feat`.
- (confirmado por el usuario, 2026-12-05) «Almacenar» en un tipo exento es: campos (también arrays) `float`, y en su IL `conv.r4`, `ldelem.r4`, `stelem.r4`, `ldind.r4`, `stind.r4`, `newarr`, `ldelema` y el acceso a sus propios campos. Siguen fallando en él parámetros, retornos, locales, constantes `float`, llamadas ajenas con `float` y `MathF`. La aritmética entre valores ya cargados de su almacén no se distingue en el IL y no se detecta dentro del tipo exento (sí en cualquier otro).
- (confirmado por el usuario, 2026-12-05) La exención casa por nombre completo exacto; no alcanza a los tipos anidados ni a los generados por el compilador.
- (confirmado por el usuario, 2026-12-05) `ModApi` se analiza siempre con la lista vacía (manifiesto: sin exenciones), no con la de producción.
- (confirmado por el usuario, 2026-12-05) De `System.Numerics` solo se prohíben `Vector` y `Vector<T>`, la lista literal de ADR-0004 D6; `Vector2/3/4`, `Quaternion` y `Matrix4x4` no se marcan por su nombre (sí cualquier `float` que crucen sus firmas).
- El comprobador lee el `.dll` de cada ensamblado desde disco (`Assembly.Location`), la única E/S del test.

## Dependencias
- Depende de: production/stories/numeros-exactos/historia-001-ratio-exacto.md
- Desbloquea: historias 006 y 007 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. — no aplica: solo añade tests.
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. — no aplica.
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-04 · **Criterios**: 4 de 4, más rendimiento (aplazados: ninguno) · **Desviaciones**: ninguna bloqueante; `/story-readiness` no ejecutado · **Evidencias**: `ForbiddenNumericApiTests`; tras traer `main` (con la 004), build sin warnings, `dotnet format --verify-no-changes` sin cambios y 306/306 tests en verde, sin hallazgos en `Simulation` ni `ModApi`; lista de exención vacía. Soak: no aplica (sin cambios en `src/Simulation` ni `data/`).
**Historial**: `2b37b20` test → `049747c` test → `fd364da` feat.
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS, sin cambios obligatorios · **Captura revisada por**: N/A

### Sugerencias de la revisión (sin implementar)
1. Los miembros de `System.Double` equivalentes a los prohibidos de `System.Math` (p. ej. `double.Exp`, `double.Pow`) no se marcan.
2. `System.Numerics.Vector2/3/4`, `Quaternion` y `Matrix4x4` no se marcan por su nombre.
3. No se miran las restricciones de genéricos (`where T : IComparable<float>`) ni los argumentos de atributos.
4. Cuando la lista de exención tenga entradas, convendría un test que falle si un nombre ya no corresponde a ningún tipo.
5. `NamesInToken` mezcla nombres de tipo y de miembro en la misma secuencia de texto; separarlos sería más claro.

Las sugerencias 1 y 2 pasan a la historia 015 (decisión del usuario, 2026-12-04). El resto no es obligatorio y no genera deuda técnica.

Pendiente para la épica del agua: guardar o calcular el hash del caudal con llamadas como `BinaryWriter.Write(float)` o `BitConverter.SingleToInt32Bits` hará fallar el test incluso dentro del tipo exento; habrá que decidir si cuenta como almacenamiento.

## Decisiones fuera del diseño
Se enseñarán juntas al usuario al cerrar la épica.
- «Almacenar» en un tipo exento son sus campos y las instrucciones de almacén listadas arriba; la aritmética sobre valores ya cargados no se detecta dentro de él (`ForbiddenApiScanner`) · se queda la recomendada, 2026-12-04
- La exención casa por nombre completo exacto, sin tipos anidados ni generados (`ForbiddenApiScanner`) · se queda la recomendada, 2026-12-04
- `ModApi` se analiza siempre con la lista vacía (`ForbiddenNumericApiTests`) · se queda la recomendada, 2026-12-04
- De `System.Numerics` solo se prohíben `Vector` y `Vector<T>` (`ForbiddenApiScanner`) · se queda la recomendada, 2026-12-04; ampliarlo es la pendiente 2
