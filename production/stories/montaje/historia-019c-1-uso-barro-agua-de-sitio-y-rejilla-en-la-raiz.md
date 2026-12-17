# Historia 019c-1: Uso, barro, agua de sitio y rejilla de rutas en la raíz

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: Bloqueada (espera a 019b y caminos 021b)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/dev-montaje-019c-1
> **Sesión**: normal
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-17

## Contexto
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), regla 8
**Requisitos**: TR-cam-003, TR-cam-009, TR-cam-011
**ADR**: ADR-0029 (aprobado), D3, D4 y D7; ADR-0002 D4, ADR-0012, ADR-0014 (aprobados)
**Resumen del ADR**: la raíz registra procesos y estados de cada sistema; una arista con un proceso que no existe es un error al montar; lo que aún no tiene sistema tiene un neutro anotado.
**Versión del ADR**: ADR-0029 2026-12-12
**Ensamblado**: Simulation (`src/Simulation/Session/`, `src/Simulation/Roads/`)
**APIs de Godot**: Ninguna
**Comprobado en el código (2026-12-17, `main` en 75959549)**: `DailyRoadsProcess`, `RouteGridProcess` y `SiteWaterProcess` existen. Sus puertos no tienen implementación de producción: `IWaterDepthPort`, `IRouteCellSource`, `IRouteDirtyCells`, `IWearWater`, `IMudGround`, `IDayExcess`. **`RouteGridProcess.cs:24-25` declara aristas con `roads.underwater`, `logistics.posts`, `worksites.posts` y `settler_transport.step`, que no existen**, y `ProcessSchedule.cs:84` lanza al registrarlo tal cual. `water.publish`, `work.assign` y `needs.step` sí existen.

## Criterios de aceptación
- [ ] CA-MON019c1-1: `roads.route_grid` declara aristas solo con procesos registrados: después de `water.publish`, antes de `work.assign` y de `needs.step`. Un test monta la partida y `Build` no lanza.
- [ ] CA-MON019c1-2: `roads.daily`, `roads.route_grid` y `roads.site_water` están en la lista dorada por su ID, con su fase y sus aristas. Sin corte de pasarela.
- [ ] CA-MON019c1-3: el uso, el barro, el agua de cada sitio, `RouteGridStep` y `DailyChangeStep` entran en el hash y en el guardado (021b); guardar, cargar y continuar da el mismo hash.
- [ ] CA-MON019c1-4: el agua de cada sitio y el uso leen la lámina del agua montada en 018, sin doble: con agua sembrada por encima del umbral en una celda, ese sitio queda como dice caminos 023.
- [ ] CA-MON019c1-5: la rejilla de rutas lee terreno, red y agua reales, sin tableros: un tramo que pasa a `Built` (019b) cambia el coste de paso de sus celdas, y en un mundo cargado la rejilla es igual a la incremental.
- [ ] CA-MON019c1-6: si hidrología no publica el exceso de agua del día, `IDayExcess` tiene un neutro documentado en la propia clase (no nace barro) y anotado en `AbsentSystems`.

## Hash montado
**Lo cambia a propósito** (entran estados y secciones nuevas): dos ejecuciones con el mismo hash nuevo y **renovar la línea base con OK del usuario** (017, D18).

## Notas de implementación
- `[PREGUNTA: aplicada la recomendada — las aristas van solo a procesos que existan hoy; logistics.posts, worksites.posts y settler_transport.step entran con la historia que cree cada proceso, y roads.underwater se quita porque ningún proceso lleva ese ID (el agua de sitio es roads.site_water y ya se declara antes de la rejilla desde su propio descriptor). La alternativa es crear procesos neutros con esos cuatro IDs, que mete en la lista dorada procesos vacíos de sistemas sin código]`.
- Los adaptadores van en `SessionRoadPorts.cs`. Estados y procesos se añaden por las listas que dejó CA-MON019a1-4, sin tocar `GameSession.cs` ni `SessionStates.cs`.
- Si la carga necesita registrar otra tabla en `SessionLoad.Register`, o sale cualquier otro archivo, se para y se consulta: ya son 5.

## Fuera de alcance
- Rescate (019c-2). Rutas y colonos andando. Pasarelas. Vista de caminos, del uso o del barro.

## Archivos (5 de producción)
- src/Simulation/Roads/RouteGridProcess.cs
- src/Simulation/Session/SessionRoadPorts.cs (nuevo)
- src/Simulation/Session/SessionRoads.cs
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
- Depende de: [019b](historia-019b-obra-de-caminos-hasta-construido.md) y [caminos 021b](../caminos/historia-021b-guardado-de-uso-barro-agua-y-rejilla.md). Hecha: 018. **No** espera a caminos 020.
- Desbloquea: [019c-2](historia-019c-2-rescate-en-la-raiz.md). Fuera de la ruta crítica hacia ver un camino construido.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (El hash cambia a propósito: renovar la línea base con OK del usuario.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
