# Historia 006: El test de arquitectura prohíbe azar global, reloj y referencias indebidas

> **Épica**: numeros-exactos (`production/epics/numeros-exactos.md`)
> **Estado**: Hecha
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
- [x] CA-N006-1: GIVEN `TheGrass.Simulation` y `TheGrass.ModApi` WHEN se ejecuta el test THEN no usan ninguno de los miembros prohibidos. — `Simulation_HasNoForbiddenClockOrRandomUse`, `ModApi_HasNoForbiddenClockOrRandomUse`
- [x] CA-N006-2: GIVEN tipos de prueba con `new Random()`, `Random.Shared`, `DateTime.Now`, `Guid.NewGuid()`, `Environment.TickCount` y `"a".GetHashCode()` WHEN el comprobador los analiza THEN detecta cada uno. — `ForbiddenClockOrRandomCall_IsReported`, `StringHashCode_IsReportedWhereverTheStringComesFrom`
- [x] CA-N006-3: GIVEN las referencias de `Simulation` y `ModApi` THEN no incluyen Godot, `TheGrass.Presentation`, `TheGrass.Content`, JsonSchema.Net ni un ECS (Arch, Friflo), y `ModApi` no referencia `Simulation`; GIVEN una lista de prohibidos que incluye una referencia real THEN el comprobador la detecta. — `Ensamblado_NoReferenciaNadaProhibido`, `ReferenciaVetada_SeDetecta`, `ReferenciaPermitida_NoSeMarca`, `Comprobador_DetectaUnaReferenciaReal`
- [x] Rendimiento: sin impacto esperado — solo tests.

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

- `dotnet build TheGrass.sln`: 0 advertencias, 0 errores.
- `dotnet format TheGrass.sln --verify-no-changes`: sin cambios.
- `dotnet test tests/Simulation.Tests`: 458 pasan, 0 fallan; igual en `-c Release`.
- `Simulation` y `ModApi` sin hallazgos y sin referencias vetadas; `src/` sin cambios.
- Soak: no se ejecuta; la historia solo añade tests (no cambia la simulación).

**Desviaciones**:
- La rama es la de la sesión en paralelo (`sesion/dev-numeros-006`). Sin subagentes (`.claude/rules/sesiones.md`): la propia sesión hizo el papel del programador con los mismos pasos. `/story-readiness` no se ejecutó antes.
- Reglas actualizadas del manifiesto 2026-12-03c al 2026-12-04b: los cambios no afectan a los criterios ni al alcance.
- En el commit `feat` se corrigió un test de la fase roja: `Comprobador_DetectaUnaReferenciaReal` exigía solo `System.Runtime`, y esa familia incluye `System.Runtime.Intrinsics`; pasa a `Assert.Contains`.

**Decisiones propias**:
- `System.DateTime` y `System.Random` se prohíben como tipos enteros (también campos, firmas y herencia), no solo `DateTime.Now` (`ForbiddenApis`).
- `Environment.TickCount64` se prohíbe junto a `TickCount` (`ForbiddenApis`).
- `"a".GetHashCode()` compila como llamada a `object.GetHashCode`: el comprobador sigue el tipo de la pila en el IL y marca todo receptor de tipo estático `string`; donde se juntan dos caminos, basta con que uno traiga un `string` (`ReceiverTracker`).
- Referencias vetadas según toda la tabla del manifiesto: además de las del criterio, `TheGrass.Game` en las dos y `TheGrass.WaterGpu` en `Simulation` (`ReferenciasProhibidasTests`).
- Un nombre vetado cubre su familia (`Arch` incluye `Arch.System`; `Friflo`, `Friflo.Engine.ECS`).

## Dependencias
- Depende de: production/stories/numeros-exactos/historia-005-test-arquitectura-numeros.md
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. — N/A: solo añade tests.
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. — N/A: nada visible.
- [x] /revisar-codigo aprobado. — APPROVED WITH SUGGESTIONS.

## Notas de cierre
**Cerrada**: 2026-12-04 · **Criterios**: 4 de 4 (aplazados: ninguno) · **Desviaciones**: cerrada sin soak, desviación aceptada por el usuario hasta que exista SimCli (bucle-y-hash 012); la historia solo añade tests y no toca `src/` ni `data/`. Las demás, en «Desviaciones». · **Evidencias**: tras traer `main`, `dotnet build TheGrass.sln` con 0 advertencias, `dotnet test tests/Simulation.Tests` 458/458 y `dotnet format TheGrass.sln --verify-no-changes` sin cambios; el test (6339f6a) va antes que la implementación (d4adf98). Sin soak ni capturas.
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A

**Sugerencias de la revisión**:
1. Otras puertas al reloj y al azar sin vetar: `DateTimeOffset`, `Stopwatch`, `TimeProvider`, `RandomNumberGenerator` y hash de textos vía `StringComparer` / `EqualityComparer<string>` / `HashCode`. Decisión del usuario (2026-12-04): se amplía la historia numeros-exactos 016 (S → M) y entran en la nota pendiente del ADR (0004 o 0005). No van a deuda.
2. No se detecta un `string` en una variable `object` o genérico `T`, y que `ModApi` no use paquetes externos no se comprueba con lista de permitidos. — TD-001
3. Sin test del seguimiento de IL para `switch`, `catch ... when` ni más de 255 variables. — TD-002
4. Los tests `*_HasNoForbidden...` duplicados en dos clases hacen el mismo escaneo. — TD-003
5. `ForbiddenApiScanner.cs` ronda 600 líneas: separar el seguimiento de IL. — TD-004

## Decisiones fuera del diseño
- `System.DateTime` y `System.Random` se prohíben como tipos enteros (`ForbiddenApis`) · se queda, 2026-12-04
- `Environment.TickCount64` se prohíbe junto a `TickCount` (`ForbiddenApis`) · se queda, 2026-12-04
- Todo receptor de tipo estático `string` en `GetHashCode` se marca siguiendo la pila del IL (`ReceiverTracker`) · se queda, 2026-12-04
- Referencias vetadas según toda la tabla del manifiesto, incluidas `TheGrass.Game` y `TheGrass.WaterGpu` (`ReferenciasProhibidasTests`) · se queda, 2026-12-04
- Un nombre vetado cubre su familia (`ReferenciasProhibidasTests`) · se queda, 2026-12-04
