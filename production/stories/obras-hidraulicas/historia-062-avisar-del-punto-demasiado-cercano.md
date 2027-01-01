# Historia 062: Se avisa de por qué no se pone un punto demasiado cercano

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`)
> **Estado**: Partida (su criterio pasa a la [065](historia-065-un-clic-que-no-pone-nada-dice-por-que.md), 2027-01-01)
> **Capa**: Presentación
> **Tipo**: UI
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
Un clic a menos de 2 m del punto anterior no pone punto y no dice nada (016a). El usuario lo aceptó el 2027-01-01 y pidió apuntar el aviso.

## Criterios de aceptación
- [ ] Al hacer clic a menos de la distancia mínima, se dice por qué, en los dos idiomas. El valor sale de `data/`. Test antes.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
