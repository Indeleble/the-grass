# Historia 018b-1: La consulta del plano, en vivo en el valle

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista (espera a 013b, 018a-2, 024, 025, render 029 y 028–031)
> **Capa**: Presentación
> **Tipo**: UI
> **Estimación**: M
> **Rama**: sesion/dev-herramientas-018b-1
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-17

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
