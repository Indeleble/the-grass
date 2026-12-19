# Análisis: dibujo y trazado de caminos tras la prueba del usuario

> **Estado**: borrador · **Fecha**: 2026-12-19 · **Sesión**: r413-historias-caminos (solo documentos, sin compilar) · **Base**: `main` en `a79dbf7d`
> **Origen**: capturas `caminomal.png` y `caminomal2.png` del usuario: cinta recta por trazo, esquinas en punta, borde interior que se cruza (triángulo claro), cruces sin unión, hueco y muesca en V donde dos tramos se tocan, sin imán ni respuesta del enganche.

## 1. Qué existe ya (para no duplicar)
- **La forma de las uniones existe en la simulación, pero no sale de ella.** `JunctionBuilder` y `CompoundJunction` (geometría 010, 011, 018; caminos 005 y 028, Hechas) hacen la plataforma con esquinas redondeadas, las tiras, los quiebros de 2 ramas y las uniones compuestas (U2). Solo las usa el evaluador: `RoadPlanJunctions.FindCauses` (`src/Simulation/Roads/RoadPlanJunctions.cs:131-154`) las construye para causas y cota y las descarta. `PlanEvaluation` no lleva geometría y `PublishedRoadNetwork` (`src/Simulation/Publication/PublishedRoadNetwork.cs:38-55`) solo nodos, tramos y ejes. La red no guarda las piezas (ficha render 022, línea 19).
- **Curvas y redondeo existen, sin usar en la herramienta.** `CurveModes.FromTangent/ThreePoints` (geometría 004), `StrokeFitting` (006) y `Biarc.Fillet.Round` (redondear un quiebro). `RoadPlanAssembler` (`src/Presentation/Tools/RoadPlanAssembler.cs:25-39`) manda polilíneas rectas, modo `Straight`, sin anclas: no redondea los quiebros que pide `pruebas.md` I6 y CU-05, y el imán (`ToolOptions.Magnet`) no lo lee nadie.
- **El plano**: `PlanDrawing` (018a-1, Implementada) es un `TriangleStrip` por trazo con normales medias (`src/Game/Tools/PlanDrawing.cs:91-105`, `170-175`): de ahí el cruce del borde interior y las puntas. Nada de fantasma (ADR-0016 D6, ADR-0017 D9) tiene historia.
- **Render**: 022 Hecha, pero calcula el campo sobre **eje + ancho** (`[PREGUNTA: aplicada la recomendada]` de su línea 21): los caminos construidos saldrán con extremos redondos y uniones sin plataforma, distintos del plano. 023a Hecha. 023b y 023c Bloqueadas.
- **Qué bloquea hoy a la 023b**: (a) la 028b-2 (mismo sombreador, mismo `Terrain3DView` y `ValleyView`) sigue `Implementada`: capturas sin revisar por el usuario, CA-H028b-3 y 4 sin captura, hallazgos serios 1 y 2 de `hallazgos-abiertos.md` «en curso» y CA-H028b-6 (p99 ≈ 7 ms) a la espera del arreglo de la 031/037; el `godot-shaders-specialist` ya la revisó (2026-12-18). (b) La 023b tiene 6+ archivos con el contrato del campo (aprobado el 2026-12-19) y no pasa a `Lista` hasta que la principal cree 023b-1 y 023b-2. (c) Al terminarla, su propia revisión del especialista. La 023c espera a la 023b.
- **Herramientas-de-trazado** no tenía ninguna historia de imán, guías, anuncio, piezas del plano, fantasma, quiebros ni modo curva (tabla, `production/epics/herramientas-de-trazado.md:39-99`).

## 2. Cómo se perdieron
- `production/epics/geometria-compartida.md:8` dejó «el fantasma, la consulta, las guías y el imán» para «la épica de Presentación de las herramientas», y `:34` dijo que TR-trazado-007 (dibujo del fantasma) «es de Presentación»; `:63` dejó sin historia el coste del fantasma («herramienta de caminos»).
- Esa épica se creó el 2026-12-14 solo con las **bases** (D114, `herramientas-de-trazado.md:5`) para probar caminos cuanto antes; su inventario («Qué capa de interfaz existe hoy», líneas 10-22) no tiene fila para imán, guías, piezas ni fantasma, así que nada avisaba de que faltaban.
- La 018a-1 puso «fantasma con imán» en «Fuera de alcance» (línea 40) sin historia de destino; la 022 aplicó «eje con ancho mientras la red no guarde las piezas» sin abrir la historia que las guarde.
- Honestamente: un traspaso entre épicas sin fila de seguimiento, y un greybox que se tomó por el dibujo final. Propuesta: que `tools/comprobar-epicas.ps1` o `/create-stories` exijan que todo «Fuera de alcance» y todo «va en la épica X» tenga una historia o una fila en X.

## 3. Fichas nuevas (production/stories/herramientas-de-trazado/)
| # | Historia | Ensamblado | Tipo | Estado | Depende de |
|---|---|---|---|---|---|
| 038 | [Las piezas de un plano de caminos (tramos, quiebros y uniones)](../../stories/herramientas-de-trazado/historia-038-piezas-de-un-plano-de-caminos.md) | Simulation | Lógica | Bloqueada (criterios de núcleo: `qa-tester`) | — |
| 039 | [Los quiebros del modo recto se redondean con el radio mínimo](../../stories/herramientas-de-trazado/historia-039-quiebros-redondeados-con-el-radio-minimo.md) | Simulation + Presentation | Lógica | Lista | — |
| 040 | [El plano se dibuja con las piezas de la simulación](../../stories/herramientas-de-trazado/historia-040-el-plano-se-dibuja-con-las-piezas.md) | Presentation + Game | UI | Bloqueada (038, 039) | 038, 039 |
| 041 | [La parte ajustada se ve con su forma original y su motivo](../../stories/herramientas-de-trazado/historia-041-la-parte-ajustada-a-la-vista.md) | Presentation + Game | UI | Bloqueada (039, 040) | 039, 040 |
| 042 | [Los parámetros del imán y de las guías, en datos](../../stories/herramientas-de-trazado/historia-042-parametros-del-trazado-en-datos.md) | Content (datos) | Datos | Bloqueada (permiso de `data/game/tools/`) | — |
| 043 | [El imán: punto resuelto y anclas a nodos y tramos](../../stories/herramientas-de-trazado/historia-043-iman-punto-resuelto-y-anclas.md) | Presentation | Lógica | Bloqueada (042) | 042 |
| 044 | [El anuncio antes del clic](../../stories/herramientas-de-trazado/historia-044-anuncio-antes-del-clic.md) | Presentation | Lógica | Bloqueada (043) | 043 |
| 045 | [El imán en el valle: anillo del radio real, anuncio y Alt](../../stories/herramientas-de-trazado/historia-045-iman-en-el-valle.md) | Game | UI | Bloqueada (043, 044) | 040, 043, 044 |
| 046 | [El camino fantasma hasta el cursor, con sus uniones con lo construido](../../stories/herramientas-de-trazado/historia-046-fantasma-hasta-el-cursor-y-uniones-con-lo-construido.md) | Presentation + Game | UI | Bloqueada (040, 045) | 038, 040, 043, 045 |
| 047 | [Modo curva: tangente y de tres puntos](../../stories/herramientas-de-trazado/historia-047-modo-curva-tangente-y-de-tres-puntos.md) | Presentation | Lógica | Lista | — |
| 048 | [El modo curva en el valle: teclas, panel y arco a la vista](../../stories/herramientas-de-trazado/historia-048-modo-curva-en-el-valle.md) | Game | UI | Bloqueada (047, 040) | 040, 041, 047 |
| 049 | [Guías de alineación (lógica)](../../stories/herramientas-de-trazado/historia-049-guias-de-alineacion-logica.md) | Presentation | Lógica | Bloqueada (042, 043); no prioritaria | 042, 043 |

Las filas, con la ruta `../stories/…`, van a una sección nueva «Trazado bien dibujado y con imán (análisis 2026-12-19)» de la épica (la escribe la principal). Archivos compartidos en serie: `RoadToolInput.cs` y `RoadPlanAssembler.cs` (039, 043, 047, 049); `RoadToolNode.cs` y `PlanDrawing.cs` (040, 041, 045, 046, 048); `tools.po` (041, 044, 048, 049 y los de la épica); `ValleyView.cs` (040, 045 y los de render); `controls.jsonc` (045, 048).

## 4. Orden recomendado (lo visible primero)
1. **038** (Opus; pide antes la revisión de criterios de `qa-tester`) y **039** en paralelo (no comparten archivos); pedir ya el permiso de la 042.
2. **040 → 041**: el plano se ve bien (curvas, plazas redondeadas, sin solapes). Es lo que el usuario vio mal.
3. **Caminos construidos con la misma forma**: propuesta P-1 (abajo) y, tras cerrar la 028b-2, 023b-1/023b-2 → 023c con los criterios de la sección 6.
4. **Curva**: 047 → 048.
5. **Imán**: 042 → 043 → 044 → 045 → 046 (fantasma y uniones con lo construido).
6. **Guías**, no prioritarias: 049 y la propuesta P-3.

## 5. Decisiones del usuario abiertas
- **D-1. Remate del extremo libre** de un camino: recto (como lo construye hoy la simulación) o redondo (como lo pinta hoy la 022 y como lo espera el usuario en `caminomal.png`). No lo fija ninguna especificación ni el prototipo (sus criterios excluyen los extremos, README línea 36). Redondo cambia la huella en celdas: pasa por `/propagate-design-change` de `logistica/caminos`. Aplicada la recomendada en CA-H038-8: recto.
- **D-2. Permiso** para la carpeta `data/game/tools/` (042).
- **Ya resueltas, no se preguntan**: las dos `[PREGUNTA]` del prototipo de uniones (plataforma en ladera inclinada, U1; uniones cercanas fusionadas, U2: `logistica/caminos`, regla 1, líneas 80-81) y las 2, 3 y 7 del de alineación (A1 a A4, `herramientas-de-trazado`, regla 11, líneas 232-239; `revisiones.md` línea 460). Sigue abierto solo usar las guías en Pasarela y en mover un nodo («propuesta sin probar», regla 11).
- **Recomendadas aplicadas en las fichas** (confirmar): 038-8 extremo recto; 039-3 quiebro sin sitio = No construible `min_radius` (no se borra el clic); 039-6 los puntos de control pasan al inicio y fin del arco; 040-1 la unión toma la clase más grave de sus ramas; 042 archivo propio y nombres de clave; 044 claves `tools.snap.*`; 046 la red llega por la 045; 047-1 modo libre fuera; 047-2 primer tramo en tangente = recta.

## 6. Propuestas sin ficha (no había más números reclamados)
- **P-1. La red publicada lleva las piezas** (ADR-0016 D3: polígonos derivados, reconstruidos al cargar; ADR-0017 D7: el campo se calcula desde el contorno de las piezas): `RoadNetwork` deriva las piezas con la función de la 038 y `PublishedRoadNetwork` las expone por trozo; test «reconstruido = incremental». Épica de caminos o de herramientas (013a); ≤ 4 archivos de Simulation.
- **P-2. Remate redondo de los extremos libres**, solo si el usuario lo elige en D-1: propagación a `logistica/caminos` y una historia de la 038 (piezas y huella).
- **P-3. Guías en el valle** (dos fichas): líneas de `guide_visible_length_m` con desvanecimiento, icono y candado por guía, referencia resaltada y teclas Z, Y, K, Mayús (`GuideLines.cs`, `RoadToolNode.cs`, `controls.jsonc`); y el campo de texto propio de J (`GuideValueField.cs`, `RoadToolNode.cs`, `controls.jsonc`).
- **Criterio para la 023c** (lo añade la principal): «CA-H023c-7: tras P-1, `RoadFieldTile` calcula la distancia al contorno de las piezas publicadas, no al eje con su ancho; una unión de 3 ramas, un cruce X y un quiebro al radio mínimo se ven con la misma forma que en el plano de la 040 (captura lado a lado)». Y el remate de los extremos, el que decida D-1.
- **Criterio para la 023b-2**: «una tesela de prueba con una plataforma de unión de esquinas redondeadas (radio 2 m) se pinta sin escalones en las esquinas (captura ampliada)».
