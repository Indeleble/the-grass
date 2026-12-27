# Historia 101: Donde dos zanjas sin confirmar se cruzan, el plano no se ve más oscuro

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Bloqueada (r970: `StandardMaterial3D` no permite la técnica; falta elegir otra, ver «Bloqueo»)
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

**El defecto sigue** (r970, sobre `89f7eb284`, con 097, 149 y 149b integradas): `production/informes/evidencias/herramientas-de-trazado-101/00-antes-zanjas.png` (zanjas de 8 m: cruce en X, trazo que se cruza a sí mismo y fantasma sobre el plano). El relleno solapado pasa de RGB 91,157,226 a 89,165,240, y el fantasma monta su trama sobre el plano. `00-antes-caminos.png` es la referencia de caminos.

## Bloqueo (r970)
El criterio 1 no se cumple: `BaseMaterial3D` no permite **leer y escribir** la plantilla en el mismo material. `set_stencil_flags` de Godot 4.7 se queda con uno de los dos (`scene/resources/material.cpp`, rama `4.7-stable`; el texto de esa función se leyó resumido, no literal). Probado en el juego: con `Read | Write`, `NotEqual` y referencia 1, los píxeles de muestra son idénticos a los de «antes». El cambio se descartó.

`[PREGUNTA]` Qué técnica usar (recomendada: A):
- **A. `ShaderMaterial` para los rellenos del plano de terreno**, con `stencil_mode read, write, compare_not_equal, 1;` y las clases por `render_priority` (no construible primero). El pipeline de Forward+ admite las dos máscaras a la vez (leído en `scene_shader_forward_clustered.cpp`); **no probado**. Tiene que reproducir color, trama, escala de UV (149b) y atenuado. Producción: 3 archivos y un `.gdshader`.
- **B. Partir las bandas en polígonos sin solape** (la alternativa del «Enfoque»).
- **C. No hacerla** y aceptar el tono en los cruces.

**Para quien la retome:**
- Hoy el contorno del plano de terreno queda casi todo tapado por el relleno (los dos a prioridad -3): en `00-antes-zanjas.png`, la fila y=200 tiene un solo píxel de borde; con los rellenos a -4..-7 salen cuatro. La especificación pide «un solo borde».
- Al dibujar los rellenos antes que los contornos se ven los **bordes interiores** en los cruces y quiebros. El criterio de captura pide «sin borde interior» y «Fuera de alcance» deja la unión de contornos para otra historia: hay que decidirlo antes de repartirla.
- El fantasma, de clase desconocida, quedaría por debajo del plano donde se solapan (solo se vería su contorno).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Presentación pura: se verifica con captura.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
