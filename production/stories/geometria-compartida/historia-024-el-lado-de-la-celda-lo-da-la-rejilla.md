# Historia 024: El lado de la celda lo da la rejilla

> **Épica**: geometria-compartida
> **Estado**: Lista
> **Capa**: Simulación (geometría)
> **Tipo**: Lógica (refactor)
> **Estimación**: XS
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-22

## Contexto
**Origen**: TD-142 y TD-182 (disparador cumplido). `GridResolve.CellSizeMm` es público (`src/Simulation/Geometry/GridResolve.cs:11`) y `StepGeometry.cs:33` conserva su propia copia. ADR-0008 D1 (aprobado): el lado lo da la rejilla.

## Criterios de aceptación
- [ ] CA-G024-1: `StepGeometry` usa la constante de `GridResolve` (y la diagonal derivada de ella); no queda otra copia en `src/Simulation/Geometry`.
- [ ] CA-G024-2: los tests existentes de `StepGeometry` pasan sin cambios y el hash del día 1 no cambia.

## Archivos
Producción: 1 (`src/Simulation/Geometry/StepGeometry.cs`); recontar al empezar.

## Fuera de alcance
Convertir el lado de la celda en un dato de `data/`.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde.
- [ ] Refactor en commit aparte.
