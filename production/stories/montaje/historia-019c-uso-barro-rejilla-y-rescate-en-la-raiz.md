# Historia 019c: Uso, barro, rejilla de rutas, agua de sitio y rescate en la raíz

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: Bloqueada (espera a 019b, caminos 020 y caminos 021b)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/dev-montaje-019c
> **Sesión**: normal
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-16

## Contexto
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), regla 8
**Requisitos**: TR-cam-003, TR-cam-009, TR-cam-011
**ADR**: ADR-0029 (aprobado), D3, D4 y D7; ADR-0012, ADR-0014 (aprobados)
**Resumen del ADR**: la raíz registra procesos, estados y comandos de cada sistema; lo que aún no tiene sistema tiene un neutro anotado.
**Versión del ADR**: ADR-0029 2026-12-12
**Ensamblado**: Simulation (`src/Simulation/Session/`)
**APIs de Godot**: Ninguna
**Comprobado en el código (2026-12-16)**: `DailyRoadsProcess`, `RouteGridProcess` y `SiteWaterProcess` existen. Sus puertos no tienen implementación de producción: `IWaterDepthPort`, `IRouteCellSource`, `IRouteDirtyCells`, `IWearWater`, `IMudGround`, `IDayExcess`. `ISettlerPositions` lo crea caminos 020.

## Criterios de aceptación
- [ ] CA-MON019c-1: `roads.daily`, `roads.route_grid`, el proceso del agua de cada sitio y `roads.rescue` están en la lista dorada por su ID, con su fase y sus aristas; el rescate, al final de la fase 2. Sin corte de pasarela.
- [ ] CA-MON019c-2: `roads.rescue` se registra con su handler y su códec; quitar el códec hace fallar `Build` nombrando el comando.
- [ ] CA-MON019c-3: el uso, el barro, el agua de cada sitio, `RouteGridStep` y `DailyChangeStep` entran en el hash y en el guardado (021b); guardar, cargar y continuar da el mismo hash.
- [ ] CA-MON019c-4: el agua de cada sitio y el uso leen la lámina del agua montada en 018, sin doble: con agua sembrada por encima del umbral en una celda, ese sitio queda como dice caminos 023.
- [ ] CA-MON019c-5: la rejilla de rutas lee terreno, red y agua reales, sin tableros: un tramo que pasa a `Built` (019b) cambia el coste de paso de sus celdas, y en un mundo cargado la rejilla es igual a la incremental.
- [ ] CA-MON019c-6: lo que aún no tiene sistema tiene neutro documentado en la propia clase y anotado en `AbsentSystems`: posiciones de colonos (no hay a quién rescatar) y el exceso de agua del día si hidrología no lo publica (no nace barro).

## Hash montado
**Lo cambia a propósito** (entran estados y secciones nuevas): dos ejecuciones con el mismo hash nuevo y **renovar la línea base con OK del usuario** (017, D18).

## Notas de implementación
- Los adaptadores (y los neutros que solo usan ellos) van en `SessionRoadPorts.cs`. Estados y procesos se añaden por las listas que dejó CA-MON019a-7, sin tocar `GameSession.cs` ni `SessionStates.cs`.
- Si al contar salen más de 5 archivos de producción, se para y se parte antes de implementar.

## Fuera de alcance
- Rutas y colonos andando. Pasarelas. Vista de caminos, del uso o del barro.

## Archivos (5 de producción)
- src/Simulation/Session/SessionRoadPorts.cs (nuevo)
- src/Simulation/Session/SessionRoads.cs
- src/Simulation/Session/SessionCommands.cs
- src/Simulation/Session/SessionPorts.cs
- src/Simulation/Session/AbsentPorts.cs
- tests/Simulation.Tests/Session/SessionRoadStatesTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: [019b](historia-019b-obra-de-caminos-hasta-construido.md), [caminos 020](../caminos/historia-020-rescate.md) y [caminos 021b](../caminos/historia-021b-guardado-de-uso-barro-agua-y-rejilla.md). Hecha: 018.
- Desbloquea: Ninguna en la ruta hacia ver un camino construido (fuera de la ruta crítica).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (El hash cambia a propósito: renovar la línea base con OK del usuario.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
