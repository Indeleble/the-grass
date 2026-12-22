# Historia 046b: El camino fantasma en el valle

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista (decisión del usuario del 2026-12-22: sale ya con el exceso de coste anotado; lo arregla la 076)
> **Capa**: Presentación
> **Tipo**: UI
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-22

## Contexto
**Origen**: partición de la 046 (recuento del 2026-12-21: 7 archivos). La lógica está en la 046a (integrada). Especificación `interfaz/herramientas-de-trazado`, regla 11 «Camino fantasma» y Requisitos visuales; ADR-0016 D6/D8 y ADR-0017 D9 (aprobados).

## Criterios de aceptación
Los de la sección «Partición» de la ficha 046, con sus mismos números:
- [ ] CA-H046b-1: `RoadToolNode` entrega el punto resuelto al modelo cada fotograma; fuera de `Roads`/`Draw` llama `Follow(null, red)`, con test.
- [ ] CA-H046b-2: `PlanDrawing` dibuja `Ghost.Pieces` mientras hay fantasma, con borde más tenue; las piezas `ChangesExisting` como «existente que cambia» (ADR-0017 D9); `GhostFailure` se avisa una vez.
- [ ] CA-H046b-3: la malla del fantasma se mide en el valle (≤ 1 ms por fotograma); se anotan los números.
- [ ] CA-H046b-4 (captura, la revisa el usuario): con un camino construido, el cursor cruzándolo, acabando en él y pasando cerca de un nodo; semilla anotada.
- [ ] CA-H046b-5: el anuncio lee la rama sobre el trazo ajustado del fantasma (`RoadPlanAssembler`, `AxisBranch.StopsOf`) y la rama nueva con la primitiva real hasta el cursor; test con el quiebro redondeado y la rama a ±0,5° de `union_angulo_min_grados` (cierra P3 de la previa r570).

## Archivos
Producción: 4 (5 si «existente que cambia» va como clase en `PlanMarkClass.cs`): `src/Presentation/Tools/RoadMagnetCursor.cs`, `src/Presentation/Tools/MagnetAnnouncement.cs`, `src/Game/Tools/RoadToolNode.cs`, `src/Game/Tools/PlanDrawing.cs`.

## Dependencias
- Depende de: 046a y 045 (integradas); de la 076 salvo que el usuario acepte el exceso de coste.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
