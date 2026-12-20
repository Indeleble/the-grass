# Historia 066: Un trazo que se cruza a sí mismo hace nodo

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista (tras la 058 y antes de la 065)
> **Capa**: Simulación (topología del plano)
> **Tipo**: Lógica
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-20

## Contexto
**Origen**: la validación visual automática (064) reprodujo `complex_figure_eight`, y el diagnóstico `production/informes/diagnosticos/diagnostico-trazados-complejos-2026-12-20.md` (sesión r501, solo lectura, causa probable) dice que `PlanCrossings` solo compara cada trazo con los ejes de los OTROS (`src/Simulation/Roads/RoadPlanTopology.cs:131` y `:264-281`), así que el cruce de un trazo consigo mismo no da nodo; y el `DistinctBy` de `:146` borraría la segunda pasada por ese nodo aunque se encontrara. Un trazo abierto en forma de α hoy sale construible sin nodo en su cruce. Es un caso no cubierto de CA-H038-4 (solo habla de dos trazos que se cruzan) y de CA-H040-1/CA-H038-2 (I9).
**Qué hace**: busca los cruces de un trazo con sus propios tramos no contiguos (a más de un ancho, sin contar los vecinos del mismo quiebro ni el redondeo) y pone un nodo en cada uno, igual que entre trazos distintos, sin que el `DistinctBy` borre la segunda pasada.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada); ADR-0016 D4. Orden de ejecución: **058 → 066 → 065 → 067**; la 066 va antes que la 065, porque si no la 065 trataría la α como «se solapa consigo mismo» en vez de hacer nodo.

## Criterios de aceptación
- [ ] CA-H066-1: la pajarita `(0,0)→(40000,20000)→(40000,0)→(0,20000)→(0,0)` mm (cerrada) y su variante abierta en α (sin el último punto) dan un nodo en su cruce, con las dos pasadas del trazo por él (test sin Godot en `RoadPlanTopologyTests`; fallo inicial: 0 nodos de cruce).
- [ ] CA-H066-2: un trazo que solo se acerca a sí mismo sin cortarse NO da nodo (queda para la 065); un quiebro y su redondeo no se toman por cruce.
- [ ] CA-H066-3: con dos trazos que se cruzan y uno que además se cruza consigo mismo, cada cruce da un nodo y el `DistinctBy` no pierde ninguna pasada.
- [ ] CA-H066-4: los tests de 038/040/057 siguen en verde; hash del día 1 sin cambios (`b8dd4e089ab7259d` a las 12:00).

## Archivos
Producción (1, a recontar contra `main`): `src/Simulation/Roads/RoadPlanTopology.cs`.

## Fuera de alcance
Dibujar los anillos mínimos que hoy no salen (067); la tira que pasa cerca de sí misma sin cortarse (065); el imán al propio plano (043).

## Dependencias
- Depende de: 058 integrada. Va en cadena con la 065 en una sola sesión (mismo módulo).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (basta el punto del día 1).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
