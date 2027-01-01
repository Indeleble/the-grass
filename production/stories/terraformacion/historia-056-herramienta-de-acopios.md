# Historia 056: Herramienta de acopios: poner, mover y quitar

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Bloqueada (sin diseño de interfaz ni archivos contados)
> **Capa**: Presentación
> **Tipo**: UI
> **Estimación**: por estimar
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
El jugador no puede ver, mover ni quitar un acopio; uno automático puede estorbar una acequia (previa-r1320-058.md, hallazgo 2). El dibujo es la fila RI5; esta historia es la herramienta. Paga además TD-511. Decisión del usuario (2027-01-01): una acequia no aparta un acopio; se rodea, y con esta herramienta el jugador lo mueve.

## Criterios de aceptación
- [ ] El jugador puede poner, vaciar y quitar un acopio, y ve por qué no se puede.
- [ ] Vaciar un acopio traslada lo libre aunque haya algo reservado, o dice qué lo impide (TD-511).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
