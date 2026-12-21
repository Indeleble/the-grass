# Revisión previa a integrar: sesion/r579-045 (historia 045, imán en el valle)

> **Revisor**: sesión r580-previa-045 (solo lectura, Opus) · **Fecha**: 2026-12-21
> **Diff**: `main...sesion/r579-045` (07196b59..26058274, 9 commits)

## Filtro sin modelo
- `tools/comprobar-premisas.ps1` sobre los 4 archivos de código de la rama: sin hallazgos.
- `tools/comprobar-deuda.ps1 -Rama sesion/r579-045`: la rama no toca deuda abierta.
- Batería: último registro de la principal `production/informes/baterias/2026-12-19-bateria-b.md` (anterior a la rama); la ficha anota el verde rápido de la sesión tras `efe0dc2e` y las lentas de `Content`, `Session` y `SimCli`. No se repite aquí (solo lectura).

## Comprobado sin defecto
- **CA-H045-1**: `RoadToolNode` crea `RoadMagnetCursor` (con el `RoadMagnet` de la 043) y pasa `ResolveAt` a `RoadToolInput`; `Frame` solo pide el punto si cambian cursor, pose, versión del plano, red (por referencia: `PublishedRoadNetwork` es clase), estado del imán o Trazar. Con todo quieto no reserva memoria (test con `GC.GetAllocatedBytesForCurrentThread`); el lado Godot de `ShowMagnet` usa solo structs. Sin cursor, sobre un control o fuera de la ventana: nada.
- **CA-H045-2**: `RingRadiusM` = máx(mín(px·m/px, `max_snap_distance_m`), `min_node_spacing_m`), medido en el punto enganchado; los 4 casos de frontera en test. «Acércate» sin anillo: razonable.
- **CA-H045-3**: Alt mantenido anula el enganche también en el clic (`ResolveAt` usa `IsOn`); I alterna; `ToolSelector.Exit` restaura el imán (`RestoreSafeguards`); perder el foco suelta Alt. `controls.jsonc`: `AltLeft`/`AltRight` en `inputs`, contexto `draw` nivel 4 solo en `roads_draw`, I sin conflicto con otra asignación del perfil; el validador de la base sigue en verde.
- Arquitectura: `Game` no nombra `Simulation.Geometry` (lo vigila el test de arquitectura); textos solo por claves del catálogo; los valores del dibujo son técnicos del greybox, comentados; los del imán salen de `drawing.jsonc` y de las reglas de caminos.
- Godot: hijos creados en `_Ready` y liberados con el árbol; `ImmediateMesh` y materiales son `RefCounted`; se desuscribe de `GodotInputAdapter` en `_ExitTree`; el marcador solo redibuja cuando cambia lo mostrado. `GuiGetHoveredControl` no tapa el valle: los `Control` a pantalla completa llevan `mouse_filter = 2`, salvo el diálogo modal (correcto que oculte el imán).
- TDD: cada `feat` con lógica tiene su `test(...)` antes (07196b59 → 1fab1c40, 5b0bbc08 → b87760dc, f76dfe71 → efe0dc2e); el fallo inicial anota aserciones. `fd49da87` y `120ccc81` son cableado de Game sin lógica propia.
- Decisiones propias de la ficha: razonables todas (5 archivos en vez de 4, dentro del tope; nombres `draw`, `magnet_toggle`, `magnet_suspend`; ancho del camino de tierra para el anuncio, como la 040).

## Hallazgos

**m2 (menor, ABIERTO, arreglar en la rama)**: `src/Presentation/Tools/RoadMagnetCursor.cs:63` y `src/Game/Tools/RoadToolNode.cs:137`. `MagnetCameraPose` solo guarda posición y dirección. Escenario: el jugador redimensiona la ventana (Win+flecha) o cambia el campo de visión sin mover el ratón ni la cámara; cambian los píxeles de cada candidato y los m/px, pero `Frame` no vuelve a pedir el punto: el anillo y el anuncio («prolongar», «T») son los de antes y un clic sin mover el ratón puede enganchar otra cosa (el clic sí resuelve al momento). Eso contradice el anuncio «antes del clic» de la 044. Arreglo: añadir a la pose el alto de la vista en píxeles y el campo de visión; test: misma pose con otro alto → vuelve a pedir.

**m3 (menor, ABIERTO, arreglar en la rama)**: `src/Presentation/Tools/RoadMagnetCursor.cs:180` y `:232`. La suspensión se resuelve con los modificadores exactos de la pulsación de Alt (`ActionResolver.TryResolveExact` compara `binding.Modifiers != press.Modifiers`). Escenario: el jugador tiene Ctrl o Mayús pulsado y después pulsa Alt → `KeyPress("AltLeft", …, Ctrl)` no casa con la asignación sin modificadores y el imán sigue enganchando. En un teclado español, Alt derecha es AltGr y Windows la envía con Ctrl izquierdo: la decisión «Alt izquierda y derecha suspenden» no se cumple con la derecha. Contradice `interfaz/camara-y-controles`, línea 161 («Alt no es un modificador: mantenerlo es un estado»). Arreglo: guardar o resolver las teclas mantenidas sin modificadores (`press with { Modifiers = KeyModifiers.None }` en el gesto `Hold`); test: Alt con Ctrl → `IsOn` falso.

**m4 (menor, ABIERTO, trivial)**: `data/game/controls/controls.jsonc:28` dice «rule 16»; en la especificación, la línea 161 está dentro de la regla 15 (contextos y niveles), y la 16 es la asignación en `data/`. Corregir el comentario a «rule 15» (la ficha arrastra el mismo número desde su redacción; lo corrige la principal si quiere).

**m1 (menor, DESCARTADO, motivo)**: `RoadMagnet.Resolve` (043) y `MagnetAnnouncement.Of` (044) reservan memoria en los fotogramas en que el cursor se mueve. No es código de esta rama y la 045 cumple lo que su criterio puede pedir: con todo quieto no reserva nada y solo resuelve cuando algo cambió. La reserva por tramo ya está aceptada en la ficha de la 044 («Coste», línea 94) con destino en la medida de la 046 (CA-H046-4, cursor en movimiento, ≤ 2 ms p95), que abre historia si se pasa. No se abre otra.

## Pendiente que no es hallazgo
- CA-H045-4 (captura): sigue `Implementada`; los pasos de la ficha bastan para tomarla. Que la mire con el relieve: el anillo no tiene `NoDepthTest` y, con 48 lados y hasta 5 m de radio, en pendiente puede hundirse entre vértices.

## Repaso tras los arreglos
Solo lo cambiado para m2, m3 y m4: test antes, commits aparte.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 3
