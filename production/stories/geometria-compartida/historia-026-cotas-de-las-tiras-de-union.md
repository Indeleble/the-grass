# Historia 026: Las cotas de las tiras de unión sirven para una malla

> **Épica**: geometria-compartida · **Estado**: Bloqueada (por la historia de la malla de caminos, que no existe todavía) · **Capa**: Base · **Tipo**: Lógica · **Estimación**: M
> **Origen**: tanda A18 de `triaje-deuda-y-errores-2026-12-24.md`. **Paga**: TD-304, TD-306, TD-441
> **Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), regla 1 («Plataforma en ladera») · **ADR**: ADR-0016 (aprobado), D4
> **Cambia la simulación**: no hoy.

## Comprobado en el código: hoy no hay error observable
El único consumidor de producción de `Geometry/JunctionElevation.cs` es `Roads/TerrainFollowingProfile.cs:410`, que usa la plataforma. `HeightOnStrip` y `VertexHeights` no los lee nadie fuera de la propia clase. Por eso no se escribe una historia `Lista`: se guarda lo que la malla tendrá que exigir.

## Criterios de aceptación (para cuando exista la malla)
- [ ] CA-H026-1 (TD-304): una tira más larga que su rampa tiene vértices donde la rampa acaba.
- [ ] CA-H026-2 (TD-306): en un tramo más corto que los dos cortes y las dos rampas, las dos uniones dan la misma cota en los vértices compartidos (`RoadPlanRamps.RampLength` ya reparte la rampa para el evaluador: usar la misma regla).
- [ ] CA-H026-3 (TD-441): en un tramo compartido, `HeightOnStrip` no acepta una distancia que ignora (se calcula del punto o se usa).

## Archivos (por recontar)
`Geometry/JunctionElevation.cs` y los que pida la malla.

## Dependencias
La historia de la malla de caminos; 033 (A10).

**Disparador**: el primer consumidor de `HeightOnStrip` o `VertexHeights` fuera de `Geometry/JunctionElevation.cs`. Quien escriba la historia de la malla de caminos enlaza esta ficha y lleva sus tres criterios. **Destino**: la fila de la malla de caminos en `production/epics/caminos.md`, que la principal crea al integrar y que enlaza esta ficha.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
