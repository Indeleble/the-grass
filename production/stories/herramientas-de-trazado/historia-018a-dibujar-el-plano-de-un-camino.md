# Historia 018a: Trazar y dibujar el plano de un camino en el valle

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista (espera a 017b)
> **Capa**: Presentación
> **Tipo**: UI
> **Estimación**: M
> **Rama**: sesion/dev-herramientas-018a
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-16

## Contexto
**Origen**: primera mitad de la [018](historia-018-trazar-y-confirmar-un-camino-en-el-valle.md) (D114).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 1, 3 (validez a la vista, nunca solo por color) y 11 (punto resuelto; colocar punto); Requisitos visuales («plano»)
**Requisitos**: TR-trazado-007, TR-trazado-008
**ADR**: ADR-0011 (aprobado); ADR-0017 (aprobado): la vista previa se dibuja sobre el terreno; el punto bajo el cursor sale de `TerrainPicker` (render 010); ADR-0027 (aprobado).
**Versión del ADR**: ADR-0011 2026-12-01; ADR-0017 2026-12-07; ADR-0027 2026-12-08
**Ensamblado**: Game · **APIs de Godot**: `Node3D`, `ImmediateMesh` o `MeshInstance3D`, `Label3D`

## Criterios de aceptación
- [ ] CA-H018a-1: con la herramienta de caminos en Trazar, el clic coloca un punto en el punto resuelto del terreno (`TerrainPicker`); sin punto bajo el cursor no coloca nada. Doble clic o Intro termina el trazo. Sin herramienta de caminos activa, nada de esto actúa.
- [ ] CA-H018a-2: el plano se dibuja sobre el terreno como franja greybox del ancho del camino, apoyada en la cota del suelo.
- [ ] CA-H018a-3: dado un `PreviewResult`, cada parte muestra su clase con trama o icono y su motivo en texto (no solo color); sin resultado actual, el plano muestra «calculando» (`tools.status.calculating`, de 017b); con error, `tools.status.query_failed`.
- [ ] CA-H018a-4: cada código de motivo que puede devolver `RoadPlanEvaluator` tiene su clave `tools.reason.<código>` en `data/locale/en/tools.po` y `data/locale/es/tools.po`.
- [ ] CA-H018a-5: captura revisada por el usuario: un plano con una parte construible y otra con problema, y el mismo plano «calculando».

## Notas de implementación
- El nodo recibe el modelo (`ToolPlan`) y el resultado; no monta capturas ni envía órdenes (018b).
- `[PREGUNTA: aplicada la recomendada: el nodo de la herramienta de caminos lo instancia ToolSelectorBar (017a) en el nodo 3D que le pase ValleyView, para que esta historia no toque ValleyView.cs; si no cabe, va en serie por ValleyView.cs como 017a y 018b]`

## Archivos
Producción: 5.
- src/Game/Tools/RoadToolNode.cs (nuevo: entrada → herramienta y plano)
- src/Game/Tools/PlanDrawing.cs (nuevo: franja y marcas del plano)
- src/Game/Tools/ToolSelectorBar.cs (de 017a: instancia el nodo)
- data/locale/en/tools.po (de 017a)
- data/locale/es/tools.po (de 017a)

## Fuera de alcance
Confirmar, «en cola» y la consulta real (018b); fantasma desde el último punto con imán y anuncios; dibujar los caminos construidos (render 022 y 023).

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Exigido**: presentación pura: captura con godot-mcp-runtime revisada por el usuario (excepción TDD de CLAUDE.md).

## Dependencias
- Depende de: 017b; 011 y 012 (hechas); render 010 (picking), 016 (Terrain3D), 018 y 019.
- Desbloquea: 018b.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Presentación pura: captura.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
