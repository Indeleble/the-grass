# Historia 018: Trazar y confirmar un camino en el valle

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista (permiso P-G de 017; espera a 007, 016 y 017)
> **Capa**: Presentación
> **Tipo**: UI
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-14

## Contexto
**Origen**: D114: «el jugador traza un camino, lo confirma y ve construirse». Esta historia es la última del camino más corto en `Game`.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 1, 3 (validez a la vista, nunca solo por color), 4, 8 (marca «en cola») y 11 (punto resuelto; colocar punto); Requisitos visuales («plano», «en cola»)
**Requisitos**: TR-trazado-007, TR-trazado-008
**ADR**: ADR-0011 (aprobado); ADR-0016 (aprobado) D2 y D7 (recoger el resultado en el fotograma); ADR-0017 (aprobado): la vista previa se dibuja sobre el terreno; el punto bajo el cursor sale de `TerrainPicker` (render 010).
**Ensamblado**: Game · **APIs de Godot**: `Node3D`, `ImmediateMesh` o `MeshInstance3D`, `Label3D`, `_Process`

## Criterios de aceptación
- [ ] CA-H018-1: con la herramienta de caminos en Trazar, el clic coloca un punto en el punto resuelto del terreno (`TerrainPicker`); sin punto bajo el cursor no coloca nada. Doble clic o Intro termina el trazo.
- [ ] CA-H018-2: el plano se dibuja sobre el terreno como franja greybox del ancho del camino; cada parte muestra su clase con trama o icono y su motivo en texto (no solo color), y «calculando» mientras llega la consulta.
- [ ] CA-H018-3: «confirmar» (017) llama a la confirmación (016); enviada la orden, el plano se ve con la marca «en cola» hasta que llega su resultado; si se rechaza, el plano vuelve con su motivo.
- [ ] CA-H018-4: con la partida corriendo (007), la orden se aplica en el paso siguiente; en pausa, al reanudar (regla 8).
- [ ] CA-H018-5: cada fotograma recoge la consulta (`Collect`) y lee el seguidor de órdenes sin reservar memoria por fotograma.
- [ ] CA-H018-6: captura revisada por el usuario: un camino trazado, confirmado, «en cola» en pausa y aplicado al reanudar (el terreno de la obra cambia; el camino se ve cuando exista su dibujo, ver Dependencias).

## Archivos
- src/Game/Tools/RoadToolNode.cs (nuevo: entrada → herramienta y plano)
- src/Game/Tools/PlanDrawing.cs (nuevo: franja y marcas del plano)
- src/Game/Valley/ValleyView.cs (lo crea render 019: aquí se cuelga la herramienta)

## Fuera de alcance
Fantasma desde el último punto con imán y anuncios (otra historia de la herramienta de caminos); dibujar los caminos construidos (sin historia: ver la épica).

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Exigido**: presentación pura: captura con godot-mcp-runtime revisada por el usuario (excepción TDD de CLAUDE.md).

## Dependencias
- Depende de: 007, 016 y 017; render 010 (picking, implementada), 016 (Terrain3D), 018 y 019; en la simulación, caminos 010c (obra en modo de validación) y montaje 019 y 020 (caminos y terraformación en la raíz), sin los que `roads.build` no se acepta en la partida real.
- Para **ver** el camino construido: dibujo de los caminos construidos (ADR-0017 D7), sin historia.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Presentación pura: captura.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
