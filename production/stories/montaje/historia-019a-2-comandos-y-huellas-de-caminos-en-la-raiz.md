# Historia 019a-2: Los comandos de caminos y sus huellas en la raíz

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: Lista (019a-1 y 041 Implementadas e integradas en `main`, 020b Hecha; /story-readiness del 2026-12-17 contra `main` en 92144009)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/dev-montaje-019a-2
> **Sesión**: normal
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-17 (/story-readiness)

## Contexto
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), reglas 6, 8 y 11
**Requisitos**: TR-cam-008, TR-cam-011
**ADR**: ADR-0029 (aprobado), D1, D3, D4 y D7; ADR-0003, ADR-0012, ADR-0016 D8 (aprobados)
**Resumen del ADR**: la raíz registra comandos, códecs y handlers de cada sistema; falla al montar si falta un códec. Terraformación lee los caminos por un puerto de solo lectura.
**Versión del ADR**: ADR-0029 2026-12-12
**Ensamblado**: Simulation (`src/Simulation/Session/`, `src/Simulation/Roads/`)
**APIs de Godot**: Ninguna
**Comprobado en el código (2026-12-17, `main` en 92144009)**: los comandos, sus `Register`, códecs y handlers de construir, cancelar y editar existen en `src/Simulation/Roads/`; los handlers piden un `IRoadWorkOrders`, que expone la terraformación montada en 020b. `IRoadFootprintReader` no tiene implementación real en `src/` (solo `AbsentRoadFootprints`). Quien pone `roads` en la lista de ausentes es `SessionPorts.cs:82`, por el tipo del puerto; `SessionProcesses.AbsentSystems` solo la copia.

## Criterios de aceptación
- [ ] CA-MON019a2-1: `GameSession.Build` registra con su handler y su códec `roads.build`, `roads.cancel`, `roads.move_node`, `roads.split_section`, `roads.delete_segment` y `roads.dismantle`; quitar un códec hace fallar `Build` nombrando el comando.
- [ ] CA-MON019a2-2: un `roads.build` en un mundo montado por la raíz, sobre terreno que pide desmonte, crea el tramo en `ConfirmedNotStarted` y su encargo de terraformación, sin dobles de terraformación.
- [ ] CA-MON019a2-3: con ese camino confirmado, guardar, cargar y continuar da el mismo hash.
- [ ] CA-MON019a2-4: `RoadFootprints` implementa `IRoadFootprintReader` sobre la red y sobre la lectura del encargo de [terraformación 041](../terraformacion/historia-041-lector-de-huella-y-cotas-del-encargo-de-un-camino.md). GIVEN un tramo vivo con encargo THEN `At` de una celda de su huella lo devuelve con su grupo, su estado (`NotStarted`, `UnderConstruction`, `Built` o `Replacing`), su franja, su cota prevista y sus nodos, por identificador ascendente; `At` de una celda fuera devuelve vacío; un tramo en estado final no aparece. La huella es la que da la 041; la franja, las celdas de `RoadPlanSurface` para el eje y el ancho guardados en la red; la cota prevista de una celda de la franja, la objetivo de la 041. Un caso con una celda de la franja que ya estaba a su cota (el encargo no la cambia) devuelve la superficie de esa celda.
- [ ] CA-MON019a2-5: la raíz pone esa `RoadFootprints` en la referencia diferida que deja preparada la 020b, sin tocar `SessionTerraforming.cs`.
- [ ] CA-MON019a2-6: `roads` deja de estar en `AbsentSystems`: se quita su entrada de `SessionPorts.AbsentSystems`.

## Hash montado
**Lo cambia a propósito** (entran comandos y cambia la lista de ausentes). Hash montado vigente de partida: día 1 12:00 `b8dd4e089ab7259d` (montaje con el río asentado, generación 021b; el `f0111ffd7b28c296` y los anteriores están obsoletos); la sesión anota el nuevo.
**Soak que pide**: corto de 10 días (`--seed 1 --days 10`), con las dos ejecuciones a la vez y con el mismo hash nuevo; no hay `baseline-s1-d10.json` (la línea base de 30 días está pendiente de renovar tras generación 021b), así que **la renovación de la línea base con OK del usuario la hace la principal** (D18) una sola vez para esta y las demás historias de la tanda (019a-1 ya integrada).

## Notas de implementación
- **Firma de `SessionRoads.Mount`** (comprobado 2026-12-17: hoy es `Mount(game, shape)`, y `GameSession.cs:95` lo llama antes de `SessionStates.Handle`): esta historia la amplía para recibir `states`, `Terraforming` (da `RoadWorkOrders`) y `request.Ports`, de modo que la 019b (proceso de obra, `IRoadPlants`) no vuelva a abrir `GameSession.cs` y se quede en 5 archivos.
- La raíz solo conecta. `RoadFootprints` es comportamiento de caminos y vive en `src/Simulation/Roads/`. Si falta un `Register`, un códec o un handler en caminos, se para y se consulta.
- Los handlers se registran desde `SessionRoads`, llamado por `GameSession`: `SessionStates.cs` no se toca.
- La franja y la cota prevista de un tramo se derivan de lo guardado en la red y de su encargo; no se añade estado nuevo. `IRoadWorkOrders` no expone hoy la huella ni las cotas (`_footprints` es privado): las da terraformación 041, antes que esta historia. Aquí no se toca `src/Simulation/World/Terraforming/`; siguen siendo 5 archivos de producción (recontado el 2026-12-17). Si aun así algo no se puede derivar, se para y se consulta.
- `[PREGUNTA: aplicada la recomendada — una celda de la franja sin cota en su encargo toma la del encargo de otro tramo del mismo grupo si la planea (la comparte con el de identificador menor) y, si ninguno la cambia, la superficie actual leída por ITerrainReader]`.
- El ciclo terraformación ↔ caminos (caminos pide encargos, terraformación lee huellas) se cierra en `GameSession` con esa referencia diferida.

## Fuera de alcance
- Que el tramo llegue a `Built` (019b). Uso, barro, rejilla, agua de sitio y rescate (019c-1, 019c-2). Pasarelas. Publicar la red para la vista (herramientas 013b).

## Archivos (5 de producción, recontados el 2026-12-17 contra `main`)
- src/Simulation/Roads/RoadFootprints.cs (nuevo)
- src/Simulation/Session/SessionRoads.cs
- src/Simulation/Session/SessionCommands.cs
- src/Simulation/Session/GameSession.cs
- src/Simulation/Session/SessionPorts.cs
- tests/Simulation.Tests/Session/SessionRoadsTests.cs (nuevo)
- tests/Simulation.Tests/Roads/RoadFootprintsTests.cs (nuevo)
- tests/Simulation.Tests/Session/AbsentPortsTests.cs y GameSessionTests.cs (listas de `AbsentSystems`)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~RoadFootprintsTests|FullyQualifiedName~SessionRoadsTests"` — 26 fallan, 1 pasa (27). `RoadFootprintsTests.*`: `NotImplementedException` en `RoadFootprints.At` (firma sin comportamiento). `SessionRoadsTests`: `RequireCodecs_WithoutThoseOfRoads_NamesTheCommand`: `Assert.Contains() Failure: Not found: "'roads.cancel'"` (los seis, el mensaje solo nombra los comandos de otros sistemas); `Build_OverGroundThatAsksForACut_…`: `ArgumentException: Command type 'BuildRoadCommand' is not registered`; `RoadFootprints_AreTheOnesOfTheRoot…`: `Assert.IsType() Failure: Expected RoadFootprints, Actual AbsentRoadFootprints`; `AbsentSystems_NoLongerListRoads`: `Assert.DoesNotContain() Failure: Found "roads"`.
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: [019a-1](historia-019a-1-red-de-caminos-en-la-raiz.md), [020b](historia-020b-terraformacion-montada.md) (le da `IRoadWorkOrders` y la referencia diferida de huellas) y [terraformación 041](../terraformacion/historia-041-lector-de-huella-y-cotas-del-encargo-de-un-camino.md) (lector de huella y cotas del encargo).
- Desbloquea: [019b](historia-019b-obra-de-caminos-hasta-construido.md); herramientas 013b.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (El hash cambia a propósito: renovar la línea base con OK del usuario.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
