# Historia 016: Rejilla de rutas derivada

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Funcionalidad
> **Tipo**: Integración
> **Estimación**: L
> **Rama**: historia/caminos-016-rejilla-de-rutas
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-14

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Roads/`).
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), regla 8
**Pruebas**: criterios de validación de ADR-0014
**Requisitos**: TR-cam-001, TR-cam-007
**ADR**: ADR-0014 — Rutas (aprobado), D3 y contrato `IPassability`; ADR-0029 — raíz de composición (**sin escribir**)
**Resumen del ADR**: 7 bytes por celda, derivada (ni hash ni guardado); proceso `roads.route_grid` en fase 2 con tres listas de salida.
**Versión del ADR**: 2026-12-07
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: «reconstruido = incremental»; listas en orden de celda.
- Prohibido: meterla en el hash.
- Límite: 28 MB a 4 km.

## Criterios de aceptación
- [x] La rejilla se construye de terreno, red, entidades y bandas de agua, y la actualización incremental da lo mismo que reconstruirla.
- [x] El paso publica los pasos que dejan de poder darse, los que vuelven y las celdas cambiadas, en orden de celda.
- [x] Caminos implementa `IPassability` (ADR-0014): `CanStep`, `StepCostMs`, `StepsClosedThisStep`, `StepsOpenedThisStep`, `NodesChangedThisStep`, `RouteGridStep` y `DailyChangeStep`. `ZoneOf` e `IsMainland` los completa la 019; hasta entonces devuelven la misma zona para todo sitio transitable.
- [x] `RouteGridStep` y `DailyChangeStep` son estado: entran en el hash y en el guardado de la 021; `roads.daily` anota `DailyChangeStep`.

## Notas de implementación
- Las bandas de agua llegan de la historia 023 (agua de un sitio); en esta historia, por un doble.
- No existe todavía una lista dorada de los procesos reales del juego: la de `tests/Simulation.Tests/Loop/ProcessScheduleTests.cs` es de procesos falsos. Esta historia declara `roads.route_grid` (fase 2) con su `ProcessDeclaration` y lo prueba con `ProcessSchedule.Build` en su propio test; la lista real y su registro son de la raíz de composición (ADR-0029).

## Fuera de alcance
- La búsqueda de rutas.

## Archivos
- src/Simulation/Roads/RouteGrid.cs
- src/Simulation/Roads/RouteGridProcess.cs
- src/Simulation/Roads/RouteGridChanges.cs
- src/Simulation/Roads/IPassability.cs
- src/Simulation/Roads/Passability.cs
- src/Simulation/Roads/DailyRoadsProcess.cs (para que `roads.daily` anote `DailyChangeStep`)
- tests/Simulation.Tests/Roads/RouteGridTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit antes que la implementación; /soak-test cuando haya línea base.
**Fallo inicial** (lo rellena /dev-story): `6f56ff39`, el build falla con CS0246 (`NodeId`, `RouteStep`, `Passability`, `RouteGridRule`, `IRouteDirtyCells`, `IRouteCellSource` no existen).
**Verde final** (lo rellena /dev-story): 2026-12-14, pruebas rápidas 7.623 (Simulation) y 1.303 (Presentation) sin fallos; `dotnet format` limpio. Sin soak (decisión de la tarea). No hay pruebas lentas en Roads.

## Dependencias
- Depende de: production/stories/caminos/historia-010b-3-construir-el-plano.md (sin hacer; con ella, 010b-1 y 010b-2, sin hacer). Ya disponibles: historia-012-factor-de-velocidad.md e historia-013-transitabilidad-del-paso.md (implementadas) y production/stories/rejilla-del-terreno/historia-006-cambios-del-paso.md (hecha)
- Desbloquea: historias 018, 019, 020, 023 y 024 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [x] /revisar-codigo aprobado.

## Revisión de código
Fecha: 2026-12-14 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `src/Simulation/Roads` (RouteGrid, RouteGridChanges, RouteGridProcess, IPassability, Passability, DailyRoadsProcess) y sus tests. Hecha en la misma sesión que la implementación.
1. Faltaba el mapa de bits de sectores de las celdas cambiadas (ADR-0014 D3) — Consecuencia: la 019 y la invalidación de rutas no lo tendrían — Propuesta: arreglado (`SectorsChangedThisStep`).
2. No hay adaptador real de `IRouteCellSource` ni de `IRouteDirtyCells`: los cambios de terreno, entidades, bandas y tramos llegan por dobles — Consecuencia: la rejilla no se alimenta en una partida — Propuesta: deuda (disparador: la raíz de composición de caminos, ADR-0029).
3. La rejilla relee vegetación y barro en `roads.daily` — Consecuencia: si un proceso que los cambia corre después en el cierre, la rejilla va un día por detrás y no coincide con la reconstruida al cargar — Propuesta: deuda (disparador: la raíz de composición declara ese orden y lo prueba).
4. `ApplyDailyCosts` recorre el mapa entero (4 millones de celdas a 4 km, tope de 50 ms del cierre) — Consecuencia: el cierre del día puede pasarse — Propuesta: medir con SimCli.
5. La altura no está en los 7 bytes: toda celda sucia sale en las celdas cambiadas aunque nada haya cambiado — Consecuencia: invalidaciones de más si la fuente marca celdas sin cambios — Propuesta: deuda (disparador: la medida del criterio 4 de ADR-0014).

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
