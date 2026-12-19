# Análisis: dibujo y trazado de caminos tras la prueba del usuario

> **Estado**: borrador · **Fecha**: 2026-12-19 (corregido el mismo día tras la revisión previa) · **Sesión**: r413-historias-caminos (solo documentos, sin compilar) · **Base**: `main` en `a79dbf7d`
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

## 3. Fichas (production/stories/herramientas-de-trazado/), corregidas tras la revisión previa
Filas listas para pegar (la principal) en una sección nueva «Trazado bien dibujado y con imán (análisis 2026-12-19)» de `production/epics/herramientas-de-trazado.md`, cambiando `../../stories/` por `../stories/` (aquí van relativas al informe para que los enlaces se validen):

| # | Historia | Ensamblado | Tipo | Estado | Depende de |
|---|---|---|---|---|---|
| 038 | [Las piezas de un plano de caminos (tramos, quiebros y uniones)](../../stories/herramientas-de-trazado/historia-038-piezas-de-un-plano-de-caminos.md) | Simulation | Lógica | Bloqueada (criterios de núcleo: `qa-tester`) | — (en serie con 039 por `RoadPlanEvaluator.cs`) |
| 039 | [Los quiebros del modo recto se redondean con el radio mínimo](../../stories/herramientas-de-trazado/historia-039-quiebros-redondeados-con-el-radio-minimo.md) | Simulation + Presentation | Lógica | Lista | — |
| 040 | [El plano se dibuja con las piezas de la simulación](../../stories/herramientas-de-trazado/historia-040-el-plano-se-dibuja-con-las-piezas.md) | Presentation + Game | UI | Bloqueada (038, 039) | 038, 039 |
| 041 | [La parte ajustada se ve con su forma original y su motivo](../../stories/herramientas-de-trazado/historia-041-la-parte-ajustada-a-la-vista.md) | Presentation + Game | UI | Bloqueada (039, 040) | 039, 040 |
| 042 | [Los parámetros del imán y de las guías, en datos](../../stories/herramientas-de-trazado/historia-042-parametros-del-trazado-en-datos.md) | Content (datos) | Datos | Lista | — |
| 043 | [El imán: punto resuelto y anclas a nodos y tramos](../../stories/herramientas-de-trazado/historia-043-iman-punto-resuelto-y-anclas.md) | Presentation | Lógica | Bloqueada (042, 050) | 042, 050 |
| 044 | [El anuncio antes del clic](../../stories/herramientas-de-trazado/historia-044-anuncio-antes-del-clic.md) | Presentation | Lógica | Bloqueada (043) | 043 |
| 045 | [El imán en el valle: anillo del radio real, anuncio y Alt](../../stories/herramientas-de-trazado/historia-045-iman-en-el-valle.md) | Game | UI | Bloqueada (040, 043, 044) | 040, 043, 044 |
| 046 | [El camino fantasma hasta el cursor, con sus uniones con lo construido](../../stories/herramientas-de-trazado/historia-046-fantasma-hasta-el-cursor-y-uniones-con-lo-construido.md) | Presentation + Game | UI | Bloqueada (040, 045) | 038, 040, 043, 045 |
| 047 | [Modo curva: tangente y de tres puntos](../../stories/herramientas-de-trazado/historia-047-modo-curva-tangente-y-de-tres-puntos.md) | Presentation | Lógica | Partida | en 050 y 051 |
| 048 | [El modo curva en el valle: teclas, panel y arco a la vista](../../stories/herramientas-de-trazado/historia-048-modo-curva-en-el-valle.md) | Game | UI | Bloqueada (051, 040, 041) | 040, 041, 051 |
| 049 | [Guías de alineación (lógica)](../../stories/herramientas-de-trazado/historia-049-guias-de-alineacion-logica.md) | Presentation | Lógica | Bloqueada (042, 043); no prioritaria | 042, 043 |
| 050 | [El plano de la herramienta guarda arcos y anclas, y deshace por clic](../../stories/herramientas-de-trazado/historia-050-el-plano-guarda-arcos-y-anclas.md) | Presentation | Lógica | Lista | — (en serie con 039 por `RoadPlanAssembler.cs`) |
| 051 | [Modo curva: opciones, curva tangente y gesto de tres puntos](../../stories/herramientas-de-trazado/historia-051-modo-curva-opciones-y-gesto.md) | Presentation | Lógica | Bloqueada (050) | 050 |
| 052 | [La red de caminos publicada lleva las piezas de sus uniones](../../stories/herramientas-de-trazado/historia-052-la-red-publicada-lleva-las-piezas.md) | Simulation | Lógica | Bloqueada (038; criterios de núcleo: `qa-tester`) | 038 |
| 053 | [Las guías en el valle: líneas cortas, icono, candado y teclas](../../stories/herramientas-de-trazado/historia-053-guias-en-el-valle.md) | Game | UI | Bloqueada (049, 045); no prioritaria | 045, 049 |
| 054 | [El valor escrito de una guía (J y su campo de texto)](../../stories/herramientas-de-trazado/historia-054-valor-escrito-de-una-guia.md) | Game | UI | Bloqueada (053); no prioritaria | 053 |

Archivos compartidos en serie: `RoadPlanEvaluator.cs` (038 y 039); `RoadPlanAssembler.cs` (039 y 050); `RoadPlanController.cs` (039 y 051); `RoadToolInput.cs` (043, 049 y 051); `RoadToolNode.cs` (040, 045, 046, 048, 053 y 054); `PlanDrawing.cs` (040, 041 y 046); `PlanMarkModel.cs` (040, 041 y 046); `tools.po` (041, 044, 048, 049 y los de la épica); `ValleyView.cs` (040, 045 y los de render); `controls.jsonc` (045, 048, 053 y 054); `BaseGameContent.cs` (042 y 018b-1b).

## 4. Orden recomendado (lo visible primero)
1. **039** (Lista) y, tras el `qa-tester`, **038** (Opus): en serie por `RoadPlanEvaluator.cs`, la 039 primero. **042** (Lista, permiso concedido) y **050** (Lista) pueden ir a la vez que ellas (no comparten archivos con la 038; la 050 va en serie con la 039 por el ensamblador).
2. **040 → 041**: el plano se ve bien (curvas, plazas redondeadas, sin solapes). Es lo que el usuario vio mal.
3. **Caminos construidos con la misma forma**: **052** (P-1) y, tras cerrar la 028b-2, 023b-1/023b-2 → 023c con los criterios de la sección 6.
4. **Curva**: 050 → 051 → 048.
5. **Imán**: 042 y 050 → 043 → 044 → 045 → 046 (fantasma y uniones con lo construido).
6. **Guías**, no prioritarias: 049 → 053 → 054.

## 5. Decisiones del usuario
- **D-1. Remate del extremo libre: RECTO** (decisión del usuario, 2026-12-19), como lo construye hoy la simulación. CA-H038-8 lo fija; la 040 lo pide en la captura. P-2 (remate redondo) queda descartada.
- **D-2. Permiso para la carpeta `data/game/tools/`: CONCEDIDO** (decisión del usuario, 2026-12-19). La 042 pasa a `Lista`.
- **Ya resueltas, no se preguntan**: las dos `[PREGUNTA]` del prototipo de uniones (plataforma en ladera inclinada, U1; uniones cercanas fusionadas, U2: `logistica/caminos`, regla 1, líneas 80-81) y las 2, 3 y 7 del de alineación (A1 a A4, `herramientas-de-trazado`, regla 11, líneas 232-239; `revisiones.md` línea 460). Abierto: las guías en Pasarela y en mover un nodo («propuesta sin probar», regla 11; fila B a `pasarelas` en el Destino de `alineacion-trazado`).
- **Recomendadas aplicadas en las fichas** (confirmar): 039-3 quiebro sin sitio = No construible `min_radius` (no se borra el clic); 039-6 los puntos de control pasan al inicio y fin del arco; 040-1 la unión toma la clase más grave de sus ramas; 041-3 un solo motivo `min_radius` para Ajustada y No construible, con texto neutro; 042 archivo propio; 044 claves `tools.snap.*`; 046 la red llega por la 045; 051-1 modo libre fuera; 051-2 primer tramo en tangente = recta; 053 Y y Z por letra (QWERTZ); intersección de dos guías no adoptada («una sola guía gana»).

## 6. Propuestas y criterios para otras épicas
- **P-1 → ficha 052** (en esta épica: continúa la 013a, y `caminos` está congelada).
- **P-2**: descartada por D-1.
- **P-3 → fichas 053 y 054.**
- **Modo libre** (trazo libre en la herramienta): sin ficha; la 051 lo deja fuera y la CA-H049-5 se aplaza hasta él. Fila pendiente para la épica (la escribe la principal): «Modo libre en la herramienta: arrastre o clic y clic, ajuste con `StrokeFitting` (geometría 006 y 021), y la regla A2 de la paralela en libre (antes CA-H049-5)».
- **Criterio para la 023c** (lo añade la principal): «CA-H023c-7: tras la 052, `RoadFieldTile` calcula la distancia al contorno de las piezas publicadas, no al eje con su ancho; una unión de 3 ramas, un cruce X y un quiebro al radio mínimo se ven con la misma forma que en el plano de la 040 (captura lado a lado); los extremos libres acaban rectos (D-1)».
- **Criterio para la 023b-2**: «una tesela de prueba con una plataforma de unión de esquinas redondeadas (radio 2 m) se pinta sin escalones en las esquinas (captura ampliada)».
- **Destino de los prototipos**: `prototypes/geometria-uniones/README.md` y `prototypes/alineacion-trazado/INFORME.md` tienen ya su tabla `## Destino` (filas A salvo L8, B a la fila pendiente del modo libre, y L15, B a `pasarelas`).

## 7. Revisión previa (`previa-r413-historias-caminos.md`): qué se hizo con cada hallazgo
1. Serio, 047 con 6 archivos → partida en 050 (5) y 051 (3); 047 queda como índice con el recuento (también `PlanConfirmation.cs` y `RoadPlanController.cs`, que la revisión no contaba).
2. Medio, 043 → 2 archivos: guardar el ancla es de la 050 y el imán entra en `RoadToolInput` como parámetro opcional (lo conecta la 045). Prolongar un trazo propio, con `ToolPlan.Reopen` en la 050 (la especificación dice «lo prolonga»).
3. Medio, 038 → `RoadPlanEvaluator.cs` añadido; las aristas del borde salen en la salida pública (CA-H038-1) y `SharedVertexList` sigue `internal`; la 040 las lee de ahí.
4. Medio, criterios de la 038 → T a 30°, Y, 5 ramas, anillo, anchos y `lateral` en CA-H038-4; `ladera10` como test de que la cota no cambia la planta; hash de I7 en CA-H038-7; identificador estable en CA-H038-9; «150°» es el desvío.
5. Medio, nombres → los del glosario en 042, 043, 045 y 049; `min_node_spacing_m` global y validador cruzado dentro de `DrawingToolBinding.cs`.
6. Medio, 041 → `min_radius` (CA-10), sin código nuevo; texto neutro para las dos clases.
7. Medio, 039 → la clase la da el evaluador (`RoadPlanLimits.cs` añadido: quiebro sin arco = `min_radius`); precedencia ángulo → sitio (170° da `junction_angle`).
8. Medio, destinos → fichas 052, 053 y 054 y tablas `## Destino` de los dos prototipos.
9. Menor, dependencias → 038 ya no «desbloquea 039» (en serie por el evaluador); 045 espera también a 040; 048 a 051, 040 y 041.
10. Menor, CA-H049-5 → aplazado con su motivo hasta el modo libre; en su lugar se prueba la paralela bloqueada o escrita con temblor.

Ninguno se descarta.
