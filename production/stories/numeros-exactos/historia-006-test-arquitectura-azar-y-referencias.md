# Historia 006: El test de arquitectura prohíbe azar global, reloj y referencias indebidas

> **Épica**: numeros-exactos (`production/epics/numeros-exactos.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/dev-numeros-006
> **Versión del manifiesto**: 2026-12-04b
> **Última actualización**: 2026-12-04

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), sección «Pendiente de arquitectura»; criterios de ADR-0005 («Criterios de validación» 8) y ADR-0011
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-01 (mismo resultado en cada ejecución)
**Requisitos**: TR-determinismo-001
**ADR**: ADR-0005 — Azar determinista por clave (estado: aprobado); ADR-0011 — Presentación sin Godot (estado: aprobado); ADR-0007 — Datos (estado: aprobado); ADR-0006 — Entidades (estado: aprobado)
**Resumen del ADR**: `Simulation` y `ModApi` no usan `Random`, `DateTime`, `Guid.NewGuid`, `Environment.TickCount` ni `string.GetHashCode`; las referencias entre ensamblados siguen la tabla del manifiesto.
**Versión del ADR**: ADR-0005 2026-11-30; ADR-0011 2026-12-01; ADR-0007 2026-11-30; ADR-0006 2026-12-01
**Ensamblado**: Simulation y ModApi (solo el test)
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: sin Godot en `Simulation` y `ModApi`; `Simulation` y `ModApi` sin `Presentation`; `ModApi` sin `Simulation`; sin JsonSchema.Net ni `Content`; sin ECS. Según la tabla de referencias, tampoco `Game` (ni `WaterGpu` en `Simulation`); `ModApi` sin paquetes externos.
- Prohibido: `System.Random`, `Random.Shared`, `DateTime`, `Guid.NewGuid`, `Environment.TickCount`, `string.GetHashCode`.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [ ] CA-N006-1: GIVEN `TheGrass.Simulation` y `TheGrass.ModApi` WHEN se ejecuta el test THEN no usan ninguno de los miembros prohibidos.
- [ ] CA-N006-2: GIVEN tipos de prueba con `new Random()`, `Random.Shared`, `DateTime.Now`, `Guid.NewGuid()`, `Environment.TickCount` y `"a".GetHashCode()` WHEN el comprobador los analiza THEN detecta cada uno.
- [ ] CA-N006-3: GIVEN las referencias de `Simulation` y `ModApi` THEN no incluyen Godot, `TheGrass.Presentation`, `TheGrass.Content`, JsonSchema.Net ni un ECS (Arch, Friflo), y `ModApi` no referencia `Simulation`; GIVEN una lista de prohibidos que incluye una referencia real THEN el comprobador la detecta.
- [ ] Rendimiento: sin impacto esperado — solo tests.

## Notas de implementación
- Se amplía `ReferenciasProhibidasTests.cs` y el comprobador de la historia 005.
- El código que genera el compilador en un `record` no cuenta si no llama directamente a un miembro prohibido; se fija con un caso de prueba.
- Los ensamblados que aún no existen (`Content`, `Presentation`) se comprueban por nombre en las referencias: no hace falta crearlos.
- Las reglas de las interfaces de escritura, comandos y `Simulation.Geometry` son de las épicas comandos y geometria-compartida.

## Fuera de alcance
- Comprobar `Presentation` (aún no existe).

## Archivos
- tests/Simulation.Tests/Arquitectura/ForbiddenApiScanner.cs
- tests/Simulation.Tests/Arquitectura/ForbiddenClockAndRandomTests.cs
- tests/Simulation.Tests/Arquitectura/ReferenciasProhibidasTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Arquitectura/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):

`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~ForbiddenClockAndRandomTests|FullyQualifiedName~ReferenciasProhibidasTests" --logger "console;verbosity=minimal"`, con el comprobador sin tocar y las listas de referencias vacías. La solución compila y los 51 casos nuevos de detección fallan por aserción:

- `ForbiddenClockOrRandomCall_IsReported` (7), `ForbiddenClockOrRandomField_IsReported` (2), `TypeDerivedFromRandom_IsReported`, `StringHashCode_IsReportedWhereverTheStringComesFrom` (20), `RecordCallingStringHashCodeItself_IsReported` (CA-N006-2)
- `ReferenciaVetada_SeDetecta` (20, CA-N006-3)

```
Not found:  ForbiddenUse { TypeName = TheGrass.Simulation.Tests.Arquitectura.ClockAndRandomFixture, MemberName = NewRandom, Kind = Instruction, Api = System.Random }
Assert.Equal() Failure: Collections differ    Expected: ["GodotSharp"]    Actual: []
Con error! - Con error:    51, Superado:    11, Omitido:     0, Total:    62
```

Los 11 que pasan son guardas: `Simulation` y `ModApi` sin hallazgos ni referencias vetadas (CA-N006-1 y 3), receptores que no son `string`, el `record` sin llamada propia, referencias permitidas y la detección de una referencia real.
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/numeros-exactos/historia-005-test-arquitectura-numeros.md
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
