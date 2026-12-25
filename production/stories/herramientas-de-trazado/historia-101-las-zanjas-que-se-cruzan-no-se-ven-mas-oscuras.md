# Historia 101: Donde dos zanjas sin confirmar se cruzan, el plano no se ve más oscuro

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista (tras la 098; solo si su captura muestra el solape)
> **Capa**: Presentación (Game)
> **Tipo**: Visual
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24 (r743)

## Contexto
**Origen**: la 098 dibuja una pieza por trazo sobre la línea. Hoy una celda que comparten dos trazos se dibuja una sola vez (`TrenchMarks.cs:67-73`, `claimed`); con bandas exactas, donde dos trazos se cruzan, uno pasa sobre sí mismo o el fantasma monta sobre el final del plano, las piezas se solapan y la transparencia se suma.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), «Plano sobre el terreno» (transparencia constante, un solo borde) y «Cortes y rellenos» («si se superponen patrones, gana el de la clase más grave»).
**Pruebas**: CA-97 (captura).
**Requisitos**: TR-trazado-007.
**ADR**: ADR-0017 (aprobado), D9.
**Ensamblados**: Game · **APIs de Godot**: `StandardMaterial3D` (plantilla o prioridad de dibujo)

### Qué hay hoy (leído en el código, `9c472de5`)
- (r788, contra `af97825f`) Los materiales del plano ya no están en `PlanDrawing` sino en `PlanMaterials` (`src/Game/Tools/PlanMaterials.cs:99-110`; `PlanDrawing.cs:139-146` los aplica): cada clase es un `StandardMaterial3D` translúcido (`Transparency = Alpha`, sin culling): dos triángulos sobre el mismo píxel se mezclan dos veces. En caminos no pasa porque la simulación parte el plano en piezas que no se solapan (`RoadPlanPieces`); terreno no tiene esa partición.

## Enfoque
`[PREGUNTA: aplicada la recomendada: por dibujo, no por geometría]` El relleno del plano de terreno se dibuja de modo que cada píxel se mezcla una sola vez (plantilla del material, o la técnica equivalente que proponga `godot-shaders-specialist`), con las clases en orden de gravedad para que gane la más grave. Alternativa: partir las bandas en polígonos sin solape (recorte de polígonos en Presentation o reutilizar la partición de caminos), que es más código y más frágil con bandas casi paralelas.

## Criterios de aceptación
- [ ] Antes de escribir código se comprueba en la documentación de Godot 4.7 (context7) que la técnica existe en `StandardMaterial3D` y no cambia el dibujo de caminos; si no, la sesión para y lo dice (no se improvisa la alternativa).
- [ ] Captura (la revisa el usuario): dos zanjas que se cruzan en X, una que se cruza a sí misma, el fantasma en un quiebro cerrado y, si la 100b está integrada, una zanja ensanchada a mitad (dos trazos que comparten el punto de unión, con las piezas solapadas junto a él). Qué debe mirar: el cruce tiene el mismo tono que el resto, sin borde interior; si una es no construible, en el cruce se ve su rayado.
- [ ] El plano de caminos y su fantasma se ven igual que antes (captura de comparación) y `PlanDrawing` no reconstruye la malla más veces que hoy.
- [ ] Revisión de `godot-shaders-specialist` antes de pasar a `Implementada` (`.claude/rules/sesiones.md`, «Sombreadores y materiales»).
- [ ] Sin ventana no se puede cerrar: se anota en la ficha y queda `Implementada` con «qué debe mirar».

## Archivos
Producción: 2-3 (≤ 5).
- src/Game/Tools/PlanMaterials.cs (el material del relleno)
- src/Game/Tools/PlanDrawing.cs (un parámetro para el plano de terreno)
- src/Game/Tools/TerrainToolNode.cs (solo si hay que pasar ese parámetro; tras la 097 puede ser `TrenchOverlay.cs`)

## Fuera de alcance
El borde interior del cruce como geometría (un solo contorno de la unión): si la captura lo pide, historia nueva con la alternativa de partir polígonos.

## Dependencias
Depende de: 098. La 095 (`PlanDrawing.cs`) ya está en `main`; la 096 no toca ese archivo. Si toca el nodo (`TerrainToolNode.cs`), en serie con 096, 097, 088e2 y 092: mejor tras 095-097.

## Deuda
Pasar `tools/comprobar-deuda.ps1` al empezar.

## Qué cambia en el hash, la huella y el soak
Nada: solo dibujo.

## Evidencias
**Tipo**: Visual · **Exigido**: capturas revisadas por el usuario y revisión del especialista.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Presentación pura: se verifica con captura.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
