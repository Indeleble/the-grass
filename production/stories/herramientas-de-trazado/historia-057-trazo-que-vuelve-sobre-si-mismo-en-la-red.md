# Historia 057: Un trazo que vuelve sobre sí mismo no pierde vértices al construirse

> **Épica**: herramientas-de-trazado · **Estado**: Bloqueada (038 integrada) · **Capa**: Núcleo (caminos, sin Godot) · **Tipo**: Lógica · **Estimación**: S-M (Opus; cambia el estado de la partida y su hash)
> **Origen**: aviso de la sesión r434 al arreglar n2 de `production/informes/revisiones/previa-r434-caminos-038.md`. El test de propiedad de la 038 (400 trazos, `Random(434)`) halló que `RoadPlanJunctions.SubAxis` y `AddSplitRoad` situaban un punto por el vértice **más cercano del eje**, y en un trazo que vuelve sobre sí mismo la red perdía vértices (arreglado en la 038 solo para las piezas del plano). El mismo patrón sigue en `BuildRoadHandler.cs:150-164`, `EditRoadHandlers.cs:267-268` y `RoadPlanJunctions.NodesAlong`.
> **Especificación**: `interfaz/herramientas-de-trazado` (aprobada), `logistica/caminos` (aprobada) · **ADR**: ADR-0016 (aprobado)

## Criterios de aceptación
- [ ] CA-H057-1: si un trazo vuelve sobre sí mismo (C→A→B→A→D, o C→A→B→E con E entre A y B) y se parte justo en esa vuelta, el manejador de construcción (`BuildRoadHandler`) conserva todos los vértices del trazo: el eje guardado de cada parte, concatenado, es el trazo original (test que falla hoy por aserción).
- [ ] CA-H057-2: lo mismo para las ediciones que parten un tramo (`EditRoadHandlers`, `:267-268`) y para `RoadPlanJunctions.NodesAlong`.
- [ ] CA-H057-3: se sitúa cada punto por su **índice** en el eje (o por la posición a lo largo del eje), nunca por el más cercano; un test de propiedad determinista (semilla fija, trazos de 3 a 6 puntos sobre una rejilla pequeña, incluyendo colineales e invertidos) exige que construir y volver a leer da el mismo eje.
- [ ] CA-H057-4: la partida de SimCli del día 1 no cambia (no hay trazos así en la partida base); si cambia, la principal lo mide y renueva la línea base. Un guardado anterior carga igual (test de compatibilidad).

## Archivos
Producción: 3 previstos (`src/Simulation/Roads/BuildRoadHandler.cs`, `EditRoadHandlers.cs`, `RoadPlanJunctions.cs`); recontar contra `main` tras integrar la 038.

## Dependencias
Depende de: 038 (integrada). Va antes de la 052 (publicar las piezas de la red) porque ésta lee la red construida.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (la principal mide el hash del día 1)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
