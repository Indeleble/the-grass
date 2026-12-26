# Revisión previa: r864-fichas-cierre (fichas, sin código)

> **Fecha**: 2026-12-26 · **Sesión**: r865 (solo lectura, sin `dotnet` ni subagentes) · **Segunda pasada**: `673ffcd8..e727c762`

Veredicto: CON DEFECTOS

Hallazgos abiertos: 7

Deuda solucionable pendiente: 0

## Primera pasada: H1 a H11, cerrados
H1 (excepción del usuario y épica `edicion-de-caminos`), H2 y H3 (134/134b y 135/135b, recuentos correctos), H4, H5, H6 (140 a 142 y filas), H7, H8, H9, H10 (143 y CA-133-5) y H11. `comprobar-epicas.ps1`: sin desfases. Las `[PREGUNTA]` no se cuentan.

## Criterios de núcleo (lo que se pide a `qa-tester`)
137: comprobables salvo N2. 138: falta el resultado esperado (N4). 143: N3 y N4. CA de códec, hash y guardado, bien.

## Hallazgos nuevos
**N1 · serio · CA-133-6 y CA-133-8, confirmar en orden de marcas cambia lo que se borra.** CA-6 solo cubre «tramo ya cubierto por un nodo marcado», no el orden inverso ni dos nodos vecinos. Unión con ramas A, B y C: marcar A y después el nodo envía `DeleteSegment(A)` y `DeleteNode`; al llegar este quedan dos tramos, así que se rechaza (CA-137-5) o, con la 138, **une B y C con un recto** en vez de borrarlos, distinto de lo que dijo el diálogo. Igual con dos uniones vecinas marcadas (el tramo común baja el grado de la segunda). Con la 143, además, borrar A funde B y C y sus ids mueren: las marcas siguientes caen en silencio por CA-9.
Arreglo: criterios de que lo confirmado es exactamente lo rayado, en cualquier orden (p. ej. marcar un nodo absorbe las marcas de sus tramos y los nodos se envían antes, o un solo comando con la lista), con test de los tres casos; contar con la 143.

**N2 · medio · CA-133-5 y CA-137-3, `BeingReplaced` sí se puede eliminar.** `RoadEliminations.CanEnd` (`EditRoadHandlers.cs:336-337`) lo admite salvo pasarela u obra nueva que no suelta su orden, `End` cancela esa obra, y caminos lo dice (`especificacion.md:256`). La 133 cita `CanEnd` como motivo del rechazo y la 137 lo rechaza mientras CA-1 pide «como `DeleteSegment`». Además, el tramo viejo y su obra nueva están vivos a la vez en el mismo nodo: «tramos vivos» clasifica un extremo en reemplazo como nodo de dos ramas, y una unión cuenta de más.
Arreglo: seguir `CanEnd` (solo se rechaza `Dismantling`, pasarela terminada u orden que no se suelta), decir cómo cuenta un par viejo/obra nueva y añadir criterio con tramo en reemplazo.

**N3 · medio · CA-143-3, «un nodo de curva no se une» anula CA-143-1.** La única definición en la simulación es geométrica (`RoadPlanJunctions.cs:312-316`: dos ramas del mismo ancho que giran como mucho un giro suave). El caso principal, quitar la rama de una T sobre un camino recto, deja justo un nodo así: CA-1 pide unir y CA-3 lo prohíbe. La especificación (`:296`) no exceptúa las curvas.
Arreglo: quitar CA-3 o definir «nodo de curva» de forma que no cubra ese caso, con test de ambos.

**N4 · medio · CA-138-1 y CA-143-1, resultado sin definir.** (a) Dos tramos de **caminos distintos** que se tocan extremo con extremo: «del mismo camino» no dice cuál, ni si se unen. (b) El recto de la 138 sigue otro trazado: no dice si nace construido o con orden de obra, quedando los viejos `BeingReplaced` (como `MoveNodeHandler.Retire`). (c) En la 143, un tramo `Built` y otro `Cut`: no dice el estado del unido. Sin eso el test no sabe qué afirmar.
Arreglo: fijar los tres en criterios (con `[PREGUNTA]` donde sea decisión).

**N5 · medio · 142, faltan archivos de Presentation.** Sus cinco son de `Game` y `.po`. El panel se une a `RoadToolFeed` (`RoadToolSession.cs:22-28`) y su estado pasa por `ActivePanelSource`/`PanelPlanState`. Que en Editar Confirmar, Deshacer, Rehacer, Descartar, los botones activos y la cuenta de tramos salgan de las marcas es lógica de `Presentation` (con test), y ni la 133 (el alimentador solo «le pasa las publicaciones») ni la 140 la recogen. Son al menos 7.
Arreglo: partir, con una historia de lógica antes de la 142.

**N6 · menor · 141 y 142, confirmaciones.** CA-140-5 hace que Intro confirme las marcas y el diálogo llega en la 142: si la 141 conecta Intro, borra sin diálogo en el estado intermedio. Y CA-142-1 no pide la confirmación de «Descartar» (regla 7).
Arreglo: Intro se conecta en la 142 (o se integran juntas) y criterio de Descartar.

**N7 · menor · CA-131-3, nodo de dos caminos.** Con un nodo de unión compartido seleccionado, «el camino seleccionado» no está definido: el clic sobre un tramo de cualquiera de ellos puede ser CA-3 o CA-4.
Arreglo: decir que cuentan todos (o cuál) y su caso de test.

## Para la principal (fuera de la rama)
- `hallazgos-abiertos.md`: r417 H4 y r357 m10 con las fichas nuevas, al integrar.
- herramientas 112 dice estar bloqueada por `r691-079b`, ya sin reclamo ni worktree: revisarla.
