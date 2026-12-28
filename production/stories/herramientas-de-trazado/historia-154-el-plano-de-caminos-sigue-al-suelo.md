# Historia 154: El plano de caminos sigue al suelo cuando cambia

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista (2026-12-28: previa r1058-088d3b2; va tras integrar la 088d3b2, comparten `ValleyView.cs`)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-28

## Contexto
Si una obra cambia el terreno con el cursor quieto, el fantasma de camino con un solo punto y el plano pendiente con otra herramienta abierta se quedan a la altura anterior: `PlanGhostCutter.Follow` y `PlanMarkModel.Refresh` no miran el relieve. Leído en el código, sin probar en el juego. La 088d3b2 lo arregla para zanja y muro con `TrenchSight.GroundChanged()`; aquí va lo mismo para caminos.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada). **Ensamblados**: Presentation y Game · **APIs de Godot**: ninguna nueva

## Criterios de aceptación
- [ ] Tras un aviso de suelo cambiado, con el cursor quieto, el fantasma de camino se vuelve a dar. Test antes.
- [ ] Tras el mismo aviso, el plano pendiente se vuelve a dibujar, también con otra herramienta abierta. Test antes.
- [ ] Sin cambios de suelo, un fotograma quieto sigue sin reservar memoria ni redibujar.
- [ ] `ValleyView` da el aviso con la misma señal de relieve que usa la 088d3b2.

## Archivos
Producción: 4 como mucho (≤ 5).
- src/Presentation/Tools/PlanMarkModel.cs
- src/Presentation/Tools/PlanGhost.cs
- src/Game/Valley/ValleyView.cs
- src/Game/Valley/ValleyTools.cs (solo si hace falta entregar el modelo)

## Fuera de alcance
- Zanja y muro (088d3b2). La marca de las órdenes en cola: descartada en la previa r1058.

## Dependencias
- Depende de: [088d3b2](historia-088d3b2-el-boton-muro-se-enciende.md).

## Evidencias
**Tipo**: Lógica · **Exigido**: test antes que implementación.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
