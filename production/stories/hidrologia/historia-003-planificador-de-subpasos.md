# Historia 003: Planificador de subpasos

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r5-hidrologia
> **Versión del manifiesto**: 2026-12-12b (implementada con 2026-12-08b)
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Water/`, el mismo de la historia 002).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), regla 17
**Pruebas**: `pruebas.md` (en borrador); criterios de validación de ADR-0001
**Requisitos**: TR-agua-007, TR-agua-024
**ADR**: ADR-0001 — Método del agua (aprobado), D5, D8 y notas del 2026-12-04
**Resumen del ADR**: los subpasos del paso k salen solo del resumen k − R y de los parámetros.
**Versión del ADR**: 2026-11-29 (con sus notas)
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: función pura; `DetMath` para la raíz.
- Prohibido: reloj, fps o llegada de lecturas.
- Límite: sin impacto esperado.

## Criterios de aceptación
- [x] Con `h_max` el mayor `maxDepth` del resumen, Δt = `cfl_alpha` × `cfl_surface_factor` × lado / √(g × h_max) y N = techo(duración del paso / Δt), nunca menor que `min_substeps` (agua-nucleo §4). — `Substeps_FollowTheDeepestSheet`, `Substeps_TakeTheDeepestOfAllChunks`, `Substeps_AreNeverFewerThanTheMinimum`
- [x] Con todo seco (h_max = 0), N = `min_substeps`. — `DryMap_TakesTheMinimum`
- [x] Mismo resumen y parámetros dan el mismo N; vector dorado con 3 láminas (0,05, 0,5 y 3 m). — `SameSummaryAndParameters_GiveTheSameCount`; vector dorado 31, 98 y 240 subpasos con un paso de 60 s
- [ ] (pendiente) La validación de datos rechaza `cfl_alpha` > 0,7 con un hietograma de menos de 1 h solo cuando exista el hietograma de clima: aquí se anota como pendiente.

## Notas de implementación
- g es una constante física en el código, con su comentario. El término de canal (SCp, ADR-0020 D4) lo añade obras hidráulicas.

## Fuera de alcance
- Historia 008: usar el resumen k − R.

## Archivos
- src/Simulation/Water/WaterSubstepPlanner.cs
- src/Simulation/Water/WaterSolverParameters.cs
- tests/Simulation.Tests/Water/WaterSubstepPlannerTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~WaterSubstepPlannerTests"`
```
System.NotImplementedException : The method or operation is not implemented.  (9 de 9 fallan)
```
**Verde final** (lo rellena /dev-story): `dotnet build` sin warnings · `dotnet format --verify-no-changes` OK · tests de `Water` y del ensamblado de producción: 157 pasan, 0 fallan. La batería completa se pasa una vez al final de la sesión (ver historia 004).

**Desviaciones**: sin /soak-test (no hay línea base). El cuarto criterio queda pendiente, como dice su texto: no existe el hietograma de clima.

**Decisiones propias**: g = 9,81 m/s²; sin redondeo de N a par (el núcleo fusionado de GPU lo necesitará: historia 029); `WaterSolverParameters` recibe la duración del paso y los coeficientes ya tipados; quien los toma de `data/` queda para la historia que conecte el agua al paso.

## Dependencias
- Depende de: production/stories/hidrologia/historia-001-parametros-del-solver.md; historia-002-estado-y-contratos.md
- Desbloquea: production/stories/hidrologia/historia-004-gemela-nucleo-de-superficie.md

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Revisión de código
Fecha: 2026-12-12 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `WaterSubstepPlanner.cs`, `WaterSolverParameters.cs`
1. El prototipo redondea N a par para el núcleo fusionado de GPU y el planificador no — Consecuencia: la gemela y la GPU podrían dar pasos distintos — Propuesta: deuda (disparador: historia 029; decidirlo en el planificador, no en el solver).

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
