# Historia 028: Lista dorada de procesos con rutas e índices

> **Épica**: bucle-y-hash (`production/epics/bucle-y-hash.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/dev-bucle-028
> **Versión del manifiesto**: 2026-12-07e
> **Última actualización**: 2026-12-07

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), orden de los procesos
**Pruebas**: CA-B005-2 de la historia 005 (lista dorada), ampliado
**Requisitos**: TR-tiempo-013
**ADR**: ADR-0002 (estado: aprobado), D4 y nota del 2026-12-07; ADR-0014 (estado: aprobado), D3; ADR-0015 (estado: aprobado), D2
**Resumen del ADR**: cuatro procesos nuevos de la fase 2: `roads.route_grid`, `settler_transport.invalidate`, `storage.indexes` y `resources.indexes`, con sus aristas; los de índices no tienen arista entre sí y los ordena el desempate ordinal.
**Versión del ADR**: ADR-0002 2026-12-07 · ADR-0014 2026-12-07 · ADR-0015 2026-12-07
**Ensamblado**: Simulation (solo tests)
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: `settler_transport.invalidate` después de `roads.route_grid` y antes de quien lee campos; índices antes de sus consumidores.
- Prohibido: orden que dependa del registro.
- Límite: sin impacto.

## Criterios de aceptación
- [x] CA-B028-1: GIVEN los descriptores de prueba con los cuatro procesos y sus aristas (ADR-0014 D3, ADR-0015 D2) WHEN se construye el orden en cualquier orden de registro THEN no hay ciclo y la fase 2 coincide con la lista dorada nueva (19 procesos). — `Build_FakeProcessesWithTheEdgesOfTheDesign_MatchTheGoldenListInAnyRegistrationOrder`
- [x] CA-B028-2: en esa lista, `roads.route_grid` va antes que `settler_transport.invalidate`, y los dos y los de índices antes que `work.assign` y `needs.step`; `roads.rescue` sigue el último. — `Build_RouteAndIndexProcessesOfTheDesign_RunBeforeAssignmentAndNeeds`

## Notas de implementación
- Solo cambian los descriptores y la lista dorada de `ProcessScheduleTests`; no hay código de producción. Los procesos reales los registra cada dueño.
- El fallo inicial se obtiene cambiando primero la lista esperada.
- Las filas de `storage.indexes` y `resources.indexes` aún no tienen nota en ADR-0002 (la pide «Migración» de ADR-0015): la fuente es ADR-0015 D2.

## Fuera de alcance
- Implementar cualquiera de los cuatro procesos.

## Archivos
- tests/Simulation.Tests/Loop/ProcessScheduleTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en verde, con el fallo inicial de la lista nueva.
**Fallo inicial** (lo rellena /dev-story): lista dorada nueva de 19 procesos, sin los cuatro descriptores.
`dotnet test TheGrass.sln --filter "FullyQualifiedName~ProcessScheduleTests"` → Con error: 2, Superado: 41, Total: 43.
```
Build_FakeProcessesWithTheEdgesOfTheDesign_MatchTheGoldenListInAnyRegistrationOrder [FAIL]
  Assert.Equal() Failure: Collections differ at index 0
  Expected: "water.inputs"   Actual: "logistics.posts"
Build_RouteAndIndexProcessesOfTheDesign_RunBeforeAssignmentAndNeeds [FAIL]
  Assert.Contains() Failure: Item not found in collection
  Not found: "roads.route_grid"
```
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` → Simulation.Tests 3045 y Presentation.Tests 442 superados, 0 con error · `dotnet build` sin warnings · `dotnet format --verify-no-changes` limpio.

## Desviaciones
- Soak aplazado: no existe SimCli (decisión del usuario). La historia no cambia código de producción.
- Manifiesto actualizado de 2026-12-07 a 2026-12-07e al empezar; sus cambios no tocan las reglas de la historia.
- La tercera nota de implementación está superada: ADR-0002 ya tiene la nota del 2026-12-07 con las filas de `storage.indexes` y `resources.indexes`, iguales a ADR-0015 D2.
- `/story-readiness` no consta ejecutado.

## Revisión de código
Fecha: 2026-12-07 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `tests/Simulation.Tests/Loop/ProcessScheduleTests.cs`
1. El diagrama de ADR-0015 pone `storage.indexes` y `resources.indexes` antes de `zones.allocation`, pero ni la tabla D2 ni la nota de ADR-0002 declaran esa arista; en la lista dorada se cumple solo porque `zones` es el último en orden ordinal. `[PREGUNTA: aplicada la recomendada: solo las aristas de la tabla aprobada]` — Consecuencia: el orden de hoy es correcto, pero nada lo garantiza si cambian los identificadores o las aristas, y el reparto podría leer índices sin refrescar — Propuesta: deuda (disparador: historia que registre `zones.allocation` o los procesos reales de índices).
2. El test tiene 36 descriptores (19 + 16 + 1) y la nota de ADR-0002 y el manifiesto hablan de una lista dorada de 35; no se ha buscado de dónde sale la diferencia — Consecuencia: quien compare la lista del MVP con el documento no le cuadrará la cuenta — Propuesta: deuda (disparador: próxima pasada de documentos).
3. `ProcessScheduleTests.cs` ronda las 500 líneas, por encima de las 300 orientativas (ya las superaba antes) — Consecuencia: ninguna — Propuesta: descartar.

## Dependencias
- Depende de: production/stories/bucle-y-hash/historia-005-orden-de-procesos.md (Hecha)
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
