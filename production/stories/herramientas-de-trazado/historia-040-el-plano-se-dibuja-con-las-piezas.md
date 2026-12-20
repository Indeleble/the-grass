# Historia 040: El plano se dibuja con las piezas de la simulación

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Bloqueada (espera a 038 y 039)
> **Capa**: Presentación
> **Tipo**: UI (lógica en Presentation con test; dibujo con captura)
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-19

## Contexto
**Origen**: análisis `production/informes/revisiones/analisis-caminos-2026-12-19.md`. `PlanDrawing.DrawStrip` (`src/Game/Tools/PlanDrawing.cs:91-105`) hace un `TriangleStrip` por trazo desplazando cada muestra media anchura según la dirección media de sus vecinas (`SideOf`, líneas 170-175): en un quiebro cerrado el borde interior se cruza consigo mismo (triángulo más claro por doble transparencia), el exterior sale en punta, dos trazos que se cruzan se pintan uno encima de otro y dos tramos que se tocan dejan hueco y muesca. Es el greybox de la 018a-1, que no tenía piezas que dibujar.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), Requisitos visuales «Plano sobre el terreno»: «la simulación entrega tramos y uniones como polígonos que no se solapan … Se rellenan con una transparencia constante y un solo borde por polígono, de modo que las uniones no se ven más oscuras que los tramos y no hay huecos»; regla 3 («en una unión se raya el polígono de la unión»).
**ADR**: ADR-0017 (aprobado) D9 (malla dinámica con las piezas del plano: vértices `Mm2` compartidos, índices por pieza, clase por pieza; milímetros a `float` relativos a un origen local; altura de `TerrainHeightSampler` más un desplazamiento técnico; se reescribe solo cuando cambia la versión del plano); ADR-0016 (aprobado) D4 y D6.
**Ensamblado**: Presentation y Game · **APIs de Godot**: `ImmediateMesh` o `ArrayMesh`

## Criterios de aceptación
- [ ] CA-H040-1: `PlanMarkModel` da, por parte del plano, sus piezas (las de la 038 sobre los trazos redondeados de la 039) con su clase; una unión toma la clase más grave de las partes que llegan a ella. `[PREGUNTA: aplicada la recomendada: la regla 3 da a la unión su propio estado, pero el evaluador aún da clases por tramo; hasta que dé partes de unión, la más grave de sus ramas]`
- [ ] CA-H040-2: un triangulador sin Godot (nombre provisional `PlanPieceMesh`, en Presentation) convierte cada contorno en triángulos en metros relativos a un origen local: la suma de sus áreas es la del polígono (± tolerancia) y ningún par de triángulos de la partición se solapa, así que la transparencia es constante (sin el triángulo claro de `caminomal2.png`). Test antes que la implementación.
- [ ] CA-H040-3: el borde se dibuja una vez por arista exterior de la partición, con las aristas del borde que entrega la 038 en su salida pública (CA-H038-1; `SharedVertexList` es `internal` y no se nombra desde `Presentation`): entre dos piezas vecinas no hay línea ni hueco.
- [ ] CA-H040-4: `PlanDrawing` dibuja esas piezas con el material y el patrón de su clase (los de la 018a-2) y una etiqueta por parte; se reconstruye solo al cambiar la versión del plano o el resultado, nunca por fotograma, y sin reservar memoria por fotograma.
- [ ] CA-H040-5: los quiebros se ven como curvas del radio mínimo (039), los cruces de dos trazos como una sola plataforma con esquinas redondeadas y la unión en T sin muesca; ninguna esquina exterior en punta.
- [ ] CA-H040-6 (captura, la revisa el usuario): el trazado de `caminomal2.png` repetido (zigzag con quiebros de 30° a 150° y dos trazos que se cruzan), cerca y lejos, con la semilla anotada, en `production/informes/capturas/2026-MM-DD-herramientas-040-*`. Si la sesión no puede tomar capturas, lo anota y la historia queda `Implementada` con la lista de abajo.

**Qué debe mirar el usuario en la captura**: que ninguna esquina tiene punta ni el borde interior se cruza (sin zonas más claras); que el cruce de dos trazos se ve como una plaza pequeña redondeada, del mismo tono que los tramos; que donde dos tramos se tocan no hay hueco ni muesca en V; que el plano sigue apoyado en el terreno sin flotar; y que los extremos libres acaban rectos (decisión del usuario D-1, 2026-12-19: extremo recto).

## Archivos
Producción: 5, recontados contra `a79dbf7d`.
- src/Presentation/Tools/PlanMarkModel.cs (piezas por parte)
- src/Presentation/Tools/PlanPieceMesh.cs (nuevo: triangulación y borde, sin Godot)
- src/Game/Tools/PlanDrawing.cs (dibuja triángulos por clase en lugar de una tira por trazo)
- src/Game/Tools/RoadToolNode.cs (pasa las reglas de caminos al modelo; `RoadToolSetup`)
- src/Game/Valley/ValleyView.cs (`RoadToolSetupOf`, `ValleyView.cs:130-139`: añade las reglas `game.Session.RoadPlanning.Rules`; permiso P-S, D128)

## Fuera de alcance
Silueta original y etiqueta de lo ajustado (041); fantasma hasta el cursor y uniones con lo construido (046: aquí el lector de la red es uno vacío); el dibujo de los caminos construidos (render 023b y 023c).

## Evidencias
**Exigido**: test xUnit antes que la implementación para CA-H040-1 a 3 (Presentation); captura revisada por el usuario para CA-H040-5 y 6 (presentación pura).

## Dependencias
- Depende de: 038 y 039; 018a-2 (Implementada: materiales por clase).
- En serie por `ValleyView.cs` con render 020, 023b, 023c y 026 y con 018b-1b; por `RoadToolNode.cs` y `PlanDrawing.cs` con 041, 045 y 046.
- Desbloquea: 041 y 046.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
