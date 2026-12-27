# Revisión previa de `sesion/r918-148` (herramientas 148)

Fecha: 2026-12-27 · Sesión: r919-repaso · Alcance: `git diff main...sesion/r918-148` (`f80a63161`..`9308f9312`, 3 commits)

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

Los seis textos dicen la verdad en los dos idiomas, y el inglés y el español dicen lo mismo. Comparados con el código de `sesion/r913-140`, leyendo; no he compilado ni pasado tests (lo pide el encargo): el verde es el de la ficha.

## Filtro sin modelo
`comprobar-historia.ps1 -Rama` y `comprobar-deuda.ps1 -Rama`: sin avisos. Sin conflictos con `main`, árbol limpio, test antes que los textos.

## Cuándo sale cada motivo
| Clave | Sale cuando | ¿Cierto? |
|---|---|---|
| `two_branch_node` | Supr con un nodo de dos ramas seleccionado | Sí. Con el nodo seleccionado, un clic en uno de sus tramos ya elige el tramo. Un camino de un solo tramo cerrado sobre su nodo daría «dos tramos» sin serlo, pero no puede existir: lo impiden `min_ring` al construir y `HaveApartEnds` al unir (143) |
| `whole_road` | Supr con el camino entero seleccionado | Sí. Otro clic sobre él elige el tramo; junto a un nodo elige el nodo (regla 15) |
| `not_erasable` | Algún tramo afectado se está desmontando o es una pasarela terminada (también cortada o en reemplazo) | Sí. «Incluye» cubre el nodo con varios tramos y la obra que reemplaza a una pasarela |
| `pending_strokes` | Supr con algo en el plano de caminos | Sí. Lo ya confirmado y en cola no cuenta |
| `marks_pending` | En Trazar, un clic que pondría un punto o reabriría un trazo, con marcas | Sí, con la nota 1 |
| `nothing_there` | Supr sin selección y sin tramo bajo el cursor, o si lo seleccionado ya no está | Sí. Apuntar a un tramo sin nada seleccionado lo marca |

## Las dos preguntas del encargo
- **`not_erasable`, cierto hoy:** coincide con `RoadEditMarks.CanEnd` y con la simulación (`RoadEliminations.CanEnd`). Hoy apenas saldrá: ninguna herramienta construye pasarelas y nada pone un tramo a desmontarse. La simulación rechaza además obras que no se pueden cancelar, pero eso llega como orden rechazada, con el texto de la 147.
- **`marks_pending`, cierto cuando se conecte:** hoy no sale en el juego (lo cablea la 141).

## Notas (no son hallazgos de esta rama)
1. Entre la 141 y la 142, «confirma» no funcionará con marcas: Confirmar pide un diálogo que nadie escucha. Descartar y Deshacer sí (145), así que el jugador no se queda atascado. Lo cierra la 142 (CA-H142-2).
2. **Para la 142:** la pregunta de descartar (`tools.discard.question`, «Se perderá el plano que has dibujado») no será cierta con marcas, y ningún criterio suyo pide otro texto. Conviene añadirlo a CA-H142-5; los `.po` ya están en sus archivos.

## Criterios y decisiones
CA-H148-1 y CA-H148-2, cumplidos. Las cuatro decisiones propias son correctas, también no nombrar la tecla, que se puede reasignar.
