# Historia 019c-1a: El uso y el barro del suelo, en la raíz

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: Bloqueada (espera a caminos 021b, hecha en otra rama como Implementada pendiente de integrar; pasa a Lista al integrarse). /story-readiness del 2026-12-18 contra `main` en 10f30d6c: criterios, enlaces y 5 archivos en orden
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/dev-montaje-019c-1a
> **Sesión**: normal
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-18

## Contexto
**Origen**: primera parte de la [019c-1](historia-019c-1-uso-barro-agua-de-sitio-y-rejilla-en-la-raiz.md), partida el 2026-12-18 porque el recuento real daba más de 5 archivos (seis puertos sin implementación, las reglas de uso, barro, vadeo, rejilla y paso sin constructor desde `data/`, y el alimentador de celdas sucias).
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), regla 8
**Requisitos**: TR-cam-003, TR-cam-009, TR-cam-011
**ADR**: ADR-0029 (aprobado), D3, D4 y D7; ADR-0002 D4, ADR-0012, ADR-0014 (aprobados)
**Resumen del ADR**: la raíz registra los estados de cada sistema; lo que aún no tiene sistema tiene un neutro anotado.
**Versión del ADR**: ADR-0029 2026-12-12
**Ensamblado**: Simulation (`src/Simulation/Session/`)
**APIs de Godot**: Ninguna
**Comprobado en el código (2026-12-18, `main` en 10f30d6c)**: `WearLayer(PathWearRule, IWearWater)` y `MudState(MudRule, IMudGround, IDayExcess)` existen y ningún puerto tiene implementación de producción; nadie construye `PathWearRule` ni `MudRule` fuera de tests; las tablas `RoadPathParameters`, `RoadMudParameters` y `RoadWadingParameters` existen (`RoadParameters.cs`). `SessionRoads.Mount(game, shape)` solo monta la red; `GameSession.cs:95` lo llama sin el agua.

## Criterios de aceptación
- [ ] CA-MON019c1a-1: `WearLayer` y `MudState` están en `SessionRoads.States` (hash y guardado, por su `ISavableState` de 021b); guardar, cargar y continuar da el mismo hash.
- [ ] CA-MON019c1a-2: sus reglas (`PathWearRule`, `MudRule`) salen de las tablas de `data/` convertidas de unidades (metros a milímetros, días); ningún valor de diseño en el código.
- [ ] CA-MON019c1a-3: el uso lee la profundidad del agua de la lámina montada en 018, sin doble: con agua sembrada por encima de la profundidad visible en una celda, esa celda se lee con esa profundidad.
- [ ] CA-MON019c1a-4: `IMudGround` da, por celda, si es camino de tierra (de la red), si su sustrato es limo o arcilla (del terreno) y si es pasarela (nunca, sin pasarelas).
- [ ] CA-MON019c1a-5: si hidrología no publica el exceso de agua del día, `IDayExcess` tiene un neutro documentado en la propia clase (no nace barro), sustituible desde `SessionPorts` y anotado en `AbsentSystems`; un test lo sustituye por un doble con exceso y nace barro en esa celda tras cerrar el día.

## Hash montado
**Lo cambia a propósito** (entran dos estados y sus secciones). Hash de referencia, día 1 12:00 en `main`: `b8dd4e089ab7259d`; la 019a-2 lo cambiará antes que esta; la sesión anota el nuevo. **Soak**: corto de 10 días (`--seed 1 --days 10`), dos ejecuciones a la vez, mismo hash; una sola vez para toda la tanda 019a-2, 019b, 019c-1a y 019c-1b (la línea base la renueva la principal con OK del usuario, D18).

## Notas de implementación
- `[PREGUNTA: aplicada la recomendada — el adaptador del agua (`IWearWater`, y más adelante `IWaterDepthPort` de la 019c-1b) es una sola clase sobre la lámina publicada; lo reutiliza la 019c-1b]`.
- `[PREGUNTA: aplicada la recomendada — `SessionRoads.Mount` recibe el agua montada; es el 5.º archivo (`GameSession.cs`). La 019a-2 amplía esa misma firma y esta historia va después de ella, sobre su versión integrada. Si el agua ya llega por la firma de la 019a-2, `GameSession.cs` sale de la lista y quedan 4]`.
- Sin proceso propio: `roads.daily` (que cierra el día de uso y barro) entra con la 019c-1b junto a la rejilla, de la que depende `DailyRoadsProcess`. Hasta entonces uso y barro están montados y quietos.
- Si hace falta tocar `SessionLoad.cs` o `SessionStates.cs`, se para y se consulta.

## Fuera de alcance
- Agua de cada sitio, rejilla de rutas, pasabilidad y el proceso diario (019c-1b). Rescate (019c-2). Vista de uso o barro.

## Archivos (5 de producción, recontados el 2026-12-18 contra `main`)
- src/Simulation/Session/SessionRoadGround.cs (nuevo: reglas desde las tablas y adaptadores de agua y suelo)
- src/Simulation/Session/SessionRoads.cs
- src/Simulation/Session/SessionPorts.cs
- src/Simulation/Session/AbsentPorts.cs
- src/Simulation/Session/GameSession.cs
- tests/Simulation.Tests/Session/SessionRoadGroundTests.cs (nuevo)
- tests/Simulation.Tests/Session/AbsentPortsTests.cs y GameSessionTests.cs (lista de `AbsentSystems`, si cambia)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: [caminos 021b](../caminos/historia-021b-guardado-de-uso-barro-agua-y-rejilla.md) (guardable; la raíz exige `ISavableState`) y de la [019a-2](historia-019a-2-comandos-y-huellas-de-caminos-en-la-raiz.md) (en curso en otra sesión: comparte `SessionRoads.cs`, `SessionPorts.cs` y `GameSession.cs`, en serie después de ella). Hechas: 019a-1, 018. **No** espera a la 019b ni a caminos 020.
- Desbloquea: [019c-1b](historia-019c-1b-agua-de-sitio-rejilla-y-dia-en-la-raiz.md).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (El hash cambia a propósito: renovar la línea base con OK del usuario.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
