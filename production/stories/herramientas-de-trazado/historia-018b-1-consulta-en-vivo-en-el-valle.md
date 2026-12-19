# Historia 018b-1: La consulta del plano, en vivo en el valle

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Partida el 2026-12-19 en 018b-1a (conversión y réplica) y 018b-1b (sesión en el valle) tras el recuento real de la sesión r342 (8 archivos, más de 5). Esta ficha queda como índice y como fuente del recuento.
> **Capa**: Presentación
> **Tipo**: UI
> **Estimación**: M
> **Rama**: sesion/dev-herramientas-018b-1
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-19 (recuento real: 8 archivos; propuesta de corte en `## Archivos`)

## Contexto
**Origen**: parte 1 de 2 de la [018b](historia-018b-confirmar-y-seguir-la-orden.md) (D114).
**Permiso**: `src/Game/Tools/` (D115) y `src/Game/Valley/` (P-S, concedido el 2026-12-17, D128).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 3 y 4
**Requisitos**: TR-trazado-007, TR-trazado-008
**ADR**: ADR-0011 (aprobado); ADR-0016 (aprobado) D7 (recoger el resultado en el fotograma).
**Versión del ADR**: ADR-0011 2026-12-01; ADR-0016 2026-12-02
**Ensamblado**: Game · **APIs de Godot**: `Node3D`, `_Process`

## Criterios de aceptación
- [ ] CA-H018b-1: cada cambio del plano pide una consulta a `RoadPlanController` (025) y su resultado llega al dibujo (`RoadToolNode.ShowResult`, 018a-2) y al resumen (017b).
- [ ] CA-H018b1-2: con la herramienta cerrada, la región declarada queda vacía y el valle sigue dibujando sin errores (depende de render 029).
- [ ] CA-H018b1-3: cada fotograma recoge la consulta sin reservar memoria por fotograma.
- [ ] CA-H018b1-4: captura revisada por el usuario: un plano trazado en la partida real con su clase y su coste, y otro con una parte no construible.
- [ ] CA-H018b1-5 (revisión del especialista, 2026-12-19, riesgo 2): la réplica de región recibe la publicación que contiene la `FullSnapshot` antes de abrir la herramienta (o se pide en su interés al crearla): con la réplica creada después de la instantánea, `HasArrived` se cumple y `Build` no falla con «have not arrived» (test con el host real o un doble que reproduzca el orden). Además `CaptureBuilder` se construye con `ColumnFillsDepthMax` y `ToolRegionMarginChunks` de `TerraformingParameters`, sin literales.

## Archivos
Producción: 3, con tope de 5.
- src/Game/Tools/RoadToolSession.cs (nuevo: conecta controlador, nodo y panel)
- src/Game/Tools/ToolSelectorBar.cs (de 017a: entrega el panel y el nodo)
- src/Game/Valley/ValleyView.cs (de render 019a: le pasa la partida, la publicación y la región)

### Recuento real contra el código (2026-12-19, sesión r342): 8 archivos, más de 5 → se parte
Contado mirando el código de `main` en `ba9d9b8c`. La historia **no se implementa así**; propuesta de corte al final.
1. `src/Game/Tools/RoadToolSession.cs` (nuevo): une controlador, nodo y panel por fotograma.
2. `src/Game/Valley/ValleyView.cs`: crea la sesión en `Start` y le pasa la partida, la vista y los dos enteros de datos.
3. `src/Game/Tools/ToolPanel.cs`: `PlanSummary` y `CostLine` viven aquí (`ToolPanel.cs:11,18`) y `Presentation` no puede nombrar `Game`; para que la conversión `PreviewResult → PlanSummary` esté en `Presentation` (con su test) hay que mover los dos tipos.
4. `src/Presentation/Tools/PlanSummary.cs` (nuevo): los dos tipos movidos y la conversión desde `PreviewResult` (nota de la 017b).
5. `src/Presentation/Tools/` + un archivo nuevo (p. ej. `RoadToolFeed.cs`): la vista de la herramienta. Hoy `ValleyTerrainFeed` (`src/Presentation/View/ValleyTerrainFeed.cs:86-104`) toma cada publicación, la aplica a su réplica y la devuelve en el mismo bucle: nadie se la da a `CaptureBuilder.Apply`, y la interés se fija una vez en su constructor (`:35`). Hace falta un envoltorio de `ISimulationView` (o tocar `ValleyTerrainFeed`, fuera de lo reclamado) que aplique cada publicación a `CaptureBuilder` antes de devolverla, avise a `RoadPlanController.PublicationApplied` y declare la región conservando `NeedsFullSnapshot`. Creado en `Start` junto al alimentador, recibe la publicación con la `FullSnapshot` (CA-H018b1-5, riesgo 2).
6. `src/Presentation/Tools/RegionMirror.cs`: hallazgo 16 (r322 n.º 3): `IsTooDeep` copia el trozo con `.ToArray().Max()` (`:98`) y `Take` lo vuelve a llamar (`:104`).
7. `src/Presentation/Tools/CaptureBuilder.cs`: mismo hallazgo, los `Where/ToArray` de `Build` (`:96,102`).
8. Los dos enteros de datos: `ColumnFillsDepthMax` y `ToolRegionMarginChunks` solo existen en `TerraformingParameters` (Simulation), que ni `Game` (lista cerrada de `HostedGame.cs:9-13`) ni `Presentation` pueden nombrar. Hace falta un accesor en `src/Content/BaseGameContent.cs` (como `TerrainView`, `Camera`), **fuera de las rutas reclamadas**; la alternativa (`RoadPlanning` en `SessionRoads.cs` + `RoadToolWorld` + `HostedGame.cs`) son 3 archivos.
- `ToolSelectorBar.cs` ya no hace falta: `Panel` es público desde la 017b (`ToolSelectorBar.cs:39`).
- **Riesgo 7, comprobado en lectura:** `RoadNetworkPublisher.cs:45-49` y `EarthworksPublisher.cs:30-42` comparten el mismo `_current` mientras no cambia la revisión o el contenido, así que la firma por referencia no cambia cada paso. Falta un test que lo fije (en `tests/Simulation.Tests`, fuera de lo reclamado); va en la 018b-1a si se reclama esa ruta.

**Corte propuesto** (la principal decide y reclama):
- **018b-1a — conversión y réplica** (Presentación, TDD, 4 archivos): 3, 4, 6 y 7. Criterios: conversión `PreviewResult → PlanSummary` (éxito, fallo de consulta, costes); hallazgo 16 con test de asignaciones de `Build` sin cambios y «demasiado profundo» una vez por trozo; test del riesgo 7 si se reclama su ruta de tests.
- **018b-1b — sesión en el valle** (4 archivos, tras la 1a): 1, 2, 5 y 8 (reclamar `src/Content/BaseGameContent.cs`). Criterios: CA-H018b-1, -2, -3, -4 (captura) y -5 (doble de `ISimulationView` que entrega la `FullSnapshot` en la primera publicación).

## Fuera de alcance
Confirmar, «en cola» y rechazos (018b-2); la lógica del controlador (025).

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Exigido**: presentación pura: captura con godot-mcp-runtime revisada por el usuario (excepción TDD de CLAUDE.md). Si el cableado pide lógica nueva, se para: va con TDD en `Presentation`.

## Dependencias
- Depende de: 013b, 018a-2, 024, 025 y [render 029](../render-del-terreno-y-camara/historia-029-viewmirror-tolera-capas-que-no-replica.md); **A1/A2 hechas**: [028](historia-028-region-de-la-replica-no-pierde-trozos-de-version-vieja.md), [029](historia-029-la-replica-olvida-lo-que-el-publicador-olvido.md), [030](historia-030-tope-de-la-columna-y-margen-de-la-region-en-datos.md) y [031](historia-031-topes-de-la-captura-y-build-sin-excepciones.md) (revisión r294; 030 da los valores de `marginChunks` y `fillDepths` que esta historia lee para construir `CaptureBuilder`). Ninguna historia se monta sobre la 015b-3 mientras 028–031 sigan abiertas (práctica 3 de épica).
- En serie por `ValleyView.cs` con 017a, 018a-1 y las de render que lo tocan.
- **Nota de la 017b (2026-12-19)**: el panel recibe un `PlanSummary` neutro porque `Game` no puede nombrar `TheGrass.Simulation.Preview`. Falta la conversión `PreviewResult → PlanSummary` en `src/Presentation/Tools` (con su test); se hace aquí o en una historia pequeña previa (contar archivos). Con ella se toman las 4 capturas pendientes de la 017b (resultado inyectado, «Calculando…», consulta fallida y diálogo de descartar).
- Desbloquea: 018b-2.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Presentación pura: captura.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
