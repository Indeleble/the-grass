# Historia 084: El clic suave junto a un quiebro sin sitio (TD-529)

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista (recontar archivos al empezar)
> **Capa**: Simulación
> **Tipo**: Lógica
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-22

## Contexto
**Origen**: TD-529, disparador cumplido por la 078 (toca `StraightStroke.cs`). Un clic suave que cae exactamente donde empieza el arco del quiebro vecino se acepta como construible sin sitio.

## Criterios de aceptación
- [ ] CA-H084-1: el caso de TD-529 (ver su fila en `production/informes/deuda-tecnica.md`) se rechaza con su motivo; test que falla primero.
- [ ] CA-H084-2: hash del día 1 sin cambios.

## Archivos
~2: `StraightStroke.cs`, `RoadPlanLimits.cs`.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde.
