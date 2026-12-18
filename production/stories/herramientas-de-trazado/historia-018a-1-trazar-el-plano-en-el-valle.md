# Historia 018a-1: Trazar el plano de un camino en el valle

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista (espera a 017b, a render 019b-3 y a 028–031)
> **Capa**: Presentación
> **Tipo**: UI
> **Estimación**: M
> **Rama**: sesion/dev-herramientas-018a-1
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-17

## Contexto
**Origen**: parte 1 de 2 de la [018a](historia-018a-dibujar-el-plano-de-un-camino.md) (D114).
**Permiso**: `src/Game/Tools/` concedido (D115); `src/Game/Valley/` (P-S) concedido el 2026-12-17 (D128).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 1 y 11 (punto resuelto; colocar punto); Requisitos visuales («plano»)
**Requisitos**: TR-trazado-007, TR-trazado-008
**ADR**: ADR-0011 (aprobado); ADR-0017 (aprobado): la vista previa se dibuja sobre el terreno; el punto bajo el cursor sale de `TerrainPicker` (render 010).
**Versión del ADR**: ADR-0011 2026-12-01; ADR-0017 2026-12-07
**Ensamblado**: Game · **APIs de Godot**: `Node3D`, `ImmediateMesh` o `MeshInstance3D`

## Criterios de aceptación
- [ ] CA-H018a-1: con la herramienta de caminos en Trazar, el clic coloca un punto en el punto resuelto del terreno (`TerrainPicker`); sin punto bajo el cursor no coloca nada. Doble clic o Intro termina el trazo. Sin herramienta de caminos activa, nada de esto actúa.
- [ ] CA-H018a-2: el plano se dibuja sobre el terreno como franja greybox del ancho del camino, apoyada en la cota del suelo.
- [ ] CA-H018a1-3: captura revisada por el usuario: un trazo de tres puntos sobre una ladera, con la semilla anotada.

## Notas de implementación
- El nodo recibe el modelo (`ToolPlan`) y lo dibuja; no monta capturas, no pinta validez (018a-2) ni envía órdenes (018b-2).
- `ToolSelectorBar` instancia el nodo; `ValleyView` le pasa el nodo 3D, la cámara y la réplica. Ninguna regla en `ValleyView`.

## Archivos
Producción: 4, recontados contra `main` el 2026-12-17 con `ValleyView`.
- src/Game/Tools/RoadToolNode.cs (nuevo: entrada → herramienta y plano)
- src/Game/Tools/PlanDrawing.cs (nuevo: franja del plano)
- src/Game/Tools/ToolSelectorBar.cs (de 017a: instancia el nodo)
- src/Game/Valley/ValleyView.cs (de render 019a: le pasa nodo, cámara y réplica)

## Fuera de alcance
Validez a la vista (018a-2); consulta real (018b-1); confirmar (018b-2); fantasma con imán; dibujar los caminos construidos (render 022 y 023).

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Exigido**: presentación pura: captura con godot-mcp-runtime revisada por el usuario (excepción TDD de CLAUDE.md).

## Dependencias
- Depende de: 017b y [render 019b-3](../render-del-terreno-y-camara/historia-019b-3-camara-en-pantalla.md); 011 (hecha); render 010, 016 y 018; **A1/A2 hechas** (arreglos de la réplica de región: [028](historia-028-region-de-la-replica-no-pierde-trozos-de-version-vieja.md), [029](historia-029-la-replica-olvida-lo-que-el-publicador-olvido.md), [030](historia-030-tope-de-la-columna-y-margen-de-la-region-en-datos.md) y [031](historia-031-topes-de-la-captura-y-build-sin-excepciones.md); revisión r294).
- En serie por `ValleyView.cs` con 017a, 018b-1 y render 019c, 020, 023b, 023c, 026 y 028b-2.
- Desbloquea: 018a-2.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Presentación pura: captura.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
