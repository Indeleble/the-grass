---
titulo: Premisas de la cola render 020a, 023b-2, 023c y herramientas 079b, 079
sistema: produccion
estado: borrador
fecha: 2026-12-23
relacionados:
  - production/stories/render-del-terreno-y-camara/historia-020a-faldon-y-borde-del-mapa.md
  - production/stories/herramientas-de-trazado/historia-079-el-plano-manda-un-tramo-por-cada-par-de-nodos.md
  - production/informes/decisiones-2026-12-23-capturas.md
---

# Premisas de la cola (r681, solo lectura, contra `main` en `bb8ae57a`)

No se ha ejecutado `dotnet` ni Godot. Todo está leído del código y de las fichas.

## Resumen
| Historia | ¿Se puede empezar? | Archivos | Bloqueo real |
|---|---|---|---|
| render 020a | **Sí, ya** | 3 (4 con el sombreador) | Ninguno. 019b-3, 028b-2 y 036 están en `main` |
| herramientas 079b | **Sí, ya** | 2 (+1 test) | Ninguno de código. La excepción de la regla 11 **ya está escrita** (ver 3.c) |
| render 023b-2 | Tras la 020a | 4 | Solo orden: comparte `ValleyView.cs` (y el sombreador si la 020a lo toca). 023b-1 ya integrada |
| render 023c | Tras la 023b-2 (parte con test, antes) | 4 | La 023b-2 para ver algo; la 018b-2a ya está integrada |
| herramientas 079 | Tras integrar y limpiar la 079b | 4 (5 si se saca `TangentBranch`) | La 079b (regla 6 de integrar) |

## 1. Render 020a
- Premisas OK: `terrain_surface.gdshader:59` (`_background_mode = 1u`) y `:421` siguen donde dice la ficha; `MapSkirt.cs` no existe; `Terrain3DView.cs` y `ValleyView.cs` existen. No he vuelto a comprobar `:548-551` (normales): la propia ficha las deja «por confirmar con captura».
- Lo de 036 que bloqueaba ya está: `TerrainBlockImages.cs` en `main`.
- **¿Resuelve el agua fuera del mapa?** **No.** El faldón excluye el agua por escrito (ADR-0017 D6, ficha «Reglas»). La lámina es `src/Game/Water/water_surface.gdshader` + `WaterSurfaceView.cs`, ningún archivo de la 020a. Al dibujar suelo más allá del borde, la lámina que sobresale se verá **más** contra el faldón, no menos. Son hallazgos distintos: el de la lámina es el CA-H026-4 (026 no aceptada).
- **Propuesta (sin editar fichas):** añadir a «Fuera de alcance» de la 020a «agua fuera del mapa: hallazgo 1 de `decisiones-2026-12-23-capturas.md`, lo cierra la historia de arreglo de la r679» y exigir en CA-H020a-1 que las capturas de borde se repitan con la lámina visible, para que el usuario vea los dos efectos separados.
- Cuidado de solape: `r679-diagnostico-agua` y `r680-fichas-terreno` están abiertas; si el arreglo del agua toca `ValleyView.cs`, va en serie con la 020a.

## 2. Render 023b-2 y 023c
- **023b-2** (Bloqueada): la ficha dice «espera a 023b-1 y 020a». 023b-1 está integrada (`2bdb34aa`, previa APROBADA `df1d72a8`). Queda **solo la 020a, y es de orden, no técnico** (mismo `ValleyView.cs`). Si la 020a no toca el sombreador, la 023b-2 puede empezar en cuanto la 020a integre. Ficha pide `godot-shaders-specialist` y capturas del usuario.
- **023c** (Bloqueada): la 018b-2a ya está integrada (`73c66296`), así que ese bloqueo caducó y la ficha lo cita como «en curso»: **ficha desfasada**. Bloqueo vivo: la 023b-2 para CA-H023c-4 (captura visible). CA-H023c-1, -2, -3 y -5 (`ValleyRoadField`, `ValleyTerrainFeed`, `RoadFieldTile` sin LINQ, con tests de Presentation) **no dependen del sombreador**; solo el cableado en `ValleyView.cs` choca. Propuesta: dejar a la 023c empezar por esos tres archivos mientras la 023b-2 va, y montar `ValleyView` al final.
- 023d sigue Bloqueada (052b y 023c).

## 3. Herramientas
### a) 079b
`CurveNodeContact.cs` no existe (sin commits). Premisas de la ficha (`RoadPlanEvaluator.cs` `Touch` ~`:469`) no recomprobadas línea a línea: la sesión las cuenta al empezar. Deuda ligada: TD-533 (simetría con la red), ya anotada.
### b) 079 y el anillo (`anillos.png`)
- Causa: `RoadPlanGraph.Ring` (`RoadPlanTopology.cs:189-200`) da `min_ring` si `PairOf` de una pieza tiene sus dos nodos iguales. Hoy el ensamblador manda **un tramo por lado entre puntos anclados**: un trazo que vuelve a su ancla de inicio es una sola pieza con `first == second`. Las curvas no cuentan porque son arcos *dentro* del tramo, no nodos.
- **¿La 079 lo resuelve?** Probablemente **sí en el caso de la captura** (quiebros redondeados): al partir en nodos de curva salen ≥ 3 piezas con pares distintos y `min_ring` desaparece. Pero **ningún criterio lo comprueba**: CA-H079-1..9 hablan de 3 tramos, cruces y nodos, no de un trazo cerrado. El revés de la medalla: un anillo sin ningún nodo generado (p. ej. cierre con una sola pieza) debe seguir dando `min_ring`.
- **Criterio propuesto (CA-H079-10, test de Simulation/Presentation antes que la implementación):**
  > Un trazo que termina en su propio nodo de inicio («Cerrar anillo»), con al menos tres nodos distintos tras partirlo (p. ej. tres quiebros de 90° redondeados, o uno solo: recta, arco, recta, más el cierre), se ensambla en tramos con pares de nodos distintos y es **Construible**, sin `min_ring`; la red resultante tiene el anillo con sus nodos de curva. Con la forma de `anillos.png` (cuatro quiebros y un cruce consigo mismo cerca del cierre) el resultado es Construible o, si no, el único motivo es el que dé el cruce (`overlap`, `node_spacing`), nunca `min_ring`. Y a la inversa: un trazo cerrado que tras partirlo queda con menos de tres nodos distintos sigue dando `min_ring` con su texto. Aserción que falla hoy: `min_ring` (1 pieza, `first == second`).
  Añadir a CA-H079-9 (captura) «el anillo de `anillos.png` se construye».
- Si ese test sigue dando `min_ring` con la 079 hecha, la causa estaría en cómo se normaliza el nodo de cierre (ancla propia) y habría que añadir `RoadPlanTopology.cs` a los archivos de la 079 (5.º archivo, aún ≤ 5).
### c) Excepción de la regla 11 que espera la 079b
**Ya no espera nada: está escrita.** El commit `25ba069d` («regla 11, excepción del nodo generado junto a un cruce», cambio admin del 2026-12-22 con decisión del usuario) añadió el texto en `especificacion.md:251`. La ficha 079b (y el estado de la 079) dicen «pendiente de que la principal añada la excepción»: **desfasado**; basta pasar la 079b a `Lista` sin pendiente. No hace falta pedir permiso de nuevo.
Texto en la especificación, y en lenguaje llano: *cuando el programa redondea una curva y su primer punto cae muy cerca de un cruce, se mantiene ese punto; el roce de la banda del camino con el camino cruzado en ese punto no se cuenta como solape, porque esa parte ya está dentro del tramo que llega al cruce. Cualquier otro roce con ese camino sigue siendo solape. Si el punto queda a menos de 2 m del cruce, el plano se rechaza por separación de nodos, igual que junto a un nodo ya construido.*
Duda menor (para la principal): la excepción dice «cruce del trazo con otro camino (o consigo mismo)»; los casos T y simétrico de CA-H079b-1/1b encajan, el de una rama cruzada ya construida y redondeada no (TD-533).

## Orden y paralelismo
1. **En paralelo ya:** 020a (render: `Terrain3DView`, `ValleyView`, `MapSkirt`) ‖ 079b (Simulation: `RoadPlanEvaluator`, `CurveNodeContact`). Sin archivos comunes.
2. Cuando integre la 020a: 023b-2 (render). Cuando integre la 079b: 079 (Presentation/Tools + `SectionEnds`), en paralelo con la 023b-2: no comparten archivos.
3. 023c tras la 023b-2 (su parte con test puede ir antes).
4. 020b tras la 020a (mide GPU: máquina en reposo).
- Cada rama pasa revisión independiente antes de integrar; render exige `godot-shaders-specialist` y capturas del usuario (la 020a, la 023b-2 y la 023c no se cierran en lote sin su aceptación).
