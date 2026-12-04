# Historia 005: El test de arquitectura prohíbe `float` y las matemáticas no deterministas

> **Épica**: numeros-exactos (`production/epics/numeros-exactos.md`)
> **Estado**: En curso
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
- [ ] CA-N005-1: GIVEN los ensamblados `TheGrass.Simulation` y `TheGrass.ModApi` WHEN se ejecuta el test THEN no hay ningún hallazgo.
- [ ] CA-N005-2: GIVEN tipos de prueba en el ensamblado de tests con un campo, un parámetro y una variable local `float`, y llamadas a `Math.Exp`, `Math.FusedMultiplyAdd` y `MathF`, un uso de `System.Runtime.Intrinsics` y uno de `Vector<T>` WHEN el mismo comprobador los analiza THEN detecta cada uno y nombra el tipo y el miembro.
- [ ] CA-N005-3: GIVEN llamadas a `Math.Sqrt`, `Abs`, `Floor`, `Round`, `ScaleB` y `BigMul` THEN no se marcan.
- [ ] CA-N005-4: GIVEN un tipo de prueba con un almacén `float` incluido por nombre completo en la lista de exención THEN solo se admite su almacenamiento; un local o un cálculo en `float` en otro tipo sigue fallando. La lista de producción nace vacía.
- [ ] Rendimiento: sin impacto esperado — solo tests.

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

## Dependencias
- Depende de: production/stories/numeros-exactos/historia-001-ratio-exacto.md
- Desbloquea: historias 006 y 007 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
