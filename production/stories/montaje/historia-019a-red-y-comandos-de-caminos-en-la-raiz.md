# Historia 019a: La red de caminos y sus comandos en la raíz

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: Bloqueada (espera a 019p, 020b y caminos 021a)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/dev-montaje-019a
> **Sesión**: normal
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-16

## Contexto
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), reglas 6, 8 y 11
**Requisitos**: TR-cam-008, TR-cam-011
**ADR**: ADR-0029 (aprobado), D1, D3 y D4; ADR-0003, ADR-0012, ADR-0016 D8 (aprobados)
**Resumen del ADR**: la raíz registra comandos, códecs, handlers y estados de cada sistema; falla al montar si falta un códec o un estado del hash no se puede guardar. Terraformación lee los caminos por un puerto de solo lectura.
**Versión del ADR**: ADR-0029 2026-12-12
**Ensamblado**: Simulation (`src/Simulation/Session/`, `src/Simulation/Roads/`)
**APIs de Godot**: Ninguna
**Comprobado en el código (2026-12-16)**: los comandos, sus `Register`, códecs y handlers de construir, cancelar y editar existen en `src/Simulation/Roads/`. `IRoadFootprintReader` (`RoadWorkOrders.cs`) no tiene implementación en `src/`. Comandos, códecs y emisores se montan en `SessionCommands.cs`; handlers y estados del hash, en `SessionStates.cs`.

## Criterios de aceptación
- [ ] CA-MON019a-1: `GameSession.Build` registra con su handler y su códec `roads.build`, `roads.cancel`, `roads.move_node`, `roads.split_section`, `roads.delete_segment` y `roads.dismantle`; quitar un códec hace fallar `Build` nombrando el comando.
- [ ] CA-MON019a-2: la `RoadPlanRules` de la partida se monta desde las tablas del contenido (019p); un test comprueba un valor de `data/logistics/roads/types.jsonc` y otro de `junctions.jsonc` en ella. Si falta algún valor en `data/`, se para y se consulta: no se escribe en el código.
- [ ] CA-MON019a-3: `RoadNetwork` (021a) entra en el hash y en el guardado; con un camino confirmado, guardar, cargar y continuar da el mismo hash.
- [ ] CA-MON019a-4: un `roads.build` en un mundo montado por la raíz, sobre terreno que pide desmonte, crea el tramo en `ConfirmedNotStarted` y su encargo de terraformación, sin dobles de terraformación.
- [ ] CA-MON019a-5: `RoadFootprints` implementa `IRoadFootprintReader` sobre la red. GIVEN un tramo vivo con encargo THEN `At` de una celda de su huella lo devuelve con su grupo, su estado (`NotStarted`, `UnderConstruction`, `Built` o `Replacing`), su franja, su cota prevista y sus nodos, por identificador ascendente; `At` de una celda fuera devuelve vacío; un tramo en estado final no aparece.
- [ ] CA-MON019a-6: la raíz pasa esa `RoadFootprints` como lector a la terraformación montada en 020b, sin tocar `SessionTerraforming.cs`; `roads` deja de estar en `AbsentSystems`.
- [ ] CA-MON019a-7: `SessionRoads` expone a `GameSession` la lista de estados del hash y la de procesos de caminos, de modo que 019b y 019c añadan los suyos sin tocar `GameSession.cs` ni `SessionStates.cs`.

## Hash montado
**Lo cambia a propósito** (entra la sección de la red, aunque esté vacía, y cambia la lista de ausentes): dos ejecuciones con el mismo hash nuevo y **renovar la línea base con OK del usuario** (017, D18).

## Notas de implementación
- **Aviso de caminos 021a (2026-12-17):** crear la red con `RoadNetwork.Create(...)`, porque con `new` falla en el primer hash; y registrar la tabla `road_types` en el `ContentIdResolver`, o se rechazará todo guardado con caminos.
- La raíz solo conecta. `RoadFootprints` es comportamiento de caminos y vive en `src/Simulation/Roads/`. Si falta un `Register`, un códec o un handler en caminos, se para y se consulta.
- La franja y la cota prevista de un tramo se derivan de lo guardado en la red y de su encargo; no se añade estado nuevo. Si no se pueden derivar, se para y se consulta.
- El ciclo terraformación ↔ caminos (caminos pide encargos, terraformación lee huellas) se cierra en `GameSession` con la referencia diferida que deja preparada 020b.

## Fuera de alcance
- Que el tramo llegue a `Built` (019b). Uso, barro, rejilla, agua de sitio y rescate (019c). Pasarelas. Publicar la red para la vista (herramientas 013b).

## Archivos (5 de producción)
- src/Simulation/Roads/RoadFootprints.cs (nuevo)
- src/Simulation/Session/SessionRoads.cs (nuevo)
- src/Simulation/Session/SessionCommands.cs
- src/Simulation/Session/SessionStates.cs
- src/Simulation/Session/GameSession.cs
- tests/Simulation.Tests/Session/SessionRoadsTests.cs (nuevo)
- tests/Simulation.Tests/Roads/RoadFootprintsTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: [019p](historia-019p-parametros-de-caminos-visibles-para-la-raiz.md), [020b](historia-020b-terraformacion-montada.md) y [caminos 021a](../caminos/historia-021a-guardado-de-la-red.md). **No** depende de caminos 020, 021b ni 029c, ni de la pasarela.
- Desbloquea: [019b](historia-019b-obra-de-caminos-hasta-construido.md); herramientas 013b.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (El hash cambia a propósito: renovar la línea base con OK del usuario.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
