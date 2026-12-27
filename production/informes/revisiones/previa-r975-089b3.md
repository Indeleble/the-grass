# Revisión previa: `sesion/r975-089b3` (historia 089b3)

Revisor: r977, solo lectura, 2026-12-27. Diff `main...sesion/r975-089b3`, punta `3f6c9a797`. Sin compilar ni pasar tests: build, formato y rápidas son los que declara la ficha. Pasados sin modelo: `comprobar-historia.ps1`, `comprobar-deuda.ps1` y `comprobar-premisas.ps1` (copia del worktree de r975), los tres sin hallazgos.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 2
Deuda solucionable pendiente: 0 (aparte de los dos hallazgos, que se arreglan en la rama)

Los dos son menores. La zanja no cambia y no he encontrado ninguna excepción posible.

## Hallazgos
1. **Menor. Con dos vértices, lo trazado puede desaparecer entero** (`src/Presentation/Tools/TrenchMarks.cs`, `Ghost`; `src/Presentation/Tools/TrenchSight.cs`, `TakeDrawing`).
   - Tras el primer clic se ve la línea hasta el cursor. Al hacer el segundo, el cursor está sobre el vértice nuevo: `SimplePieces.Of([A, B, B])` no cubre nada, el fantasma sale vacío y la línea se borra hasta que se mueve el ratón. Pasa igual con el cursor alineado con los dos vértices.
   - Si el cursor sale del suelo o pasa por el panel, tampoco queda nada: el trazo no llega al área mínima y `WouldKeep` lo quita del dibujo. Una zanja de dos puntos sí se sigue viendo.
   - El usuario decidió la línea para que el primer clic se viera; aquí falla por el mismo motivo. El test `AGhostThatCoversNothing_IsEmpty` fija el vacío en los casos de dos vértices, pero CA-4 solo lo pide con un vértice y el cursor encima.
   - **Arreglo**: en `Ghost`, si el área tiene dos vértices o más y no cubre nada, dibujar la banda del ancho mínimo por los puntos puestos. Cambiar antes los dos casos `(2, …)` del test. Que se vea también sin cursor es opcional: si no se hace, anotarlo en la ficha para mirarlo en la 089b.
2. **Menor. Comentario de test que ya no es cierto** (`tests/Presentation.Tests/Tools/TrenchSightTests.cs`, sobre `WithAnotherSubTool_TheGhostGoes`).
   - Dice «the ghost is only of the excavation», y desde esta historia también hay fantasma al rellenar. Lo que prueba es que el de una zanja se va con otra subherramienta.
   - **Arreglo**: corregir el comentario.

## Comprobado al leer
- **CA-1 y CA-2**: las piezas salen de `SimplePieces` con la clase de su parte. Los cortes interiores se recorren en sentidos opuestos y no entran en `Border`; el hueco queda fuera.
- **Partes y marcas alineadas**: `TrenchSight` filtra con `WouldKeep`, igual que `TerrainPlanController.Strokes`, así que cada parte de la respuesta cae en su trazo. En la zanja equivale al filtro anterior (dos puntos o más).
- **CA-3**: solo se ocultan las piezas del área en curso; sus textos y las áreas terminadas siguen. La clase recordada se borra al terminar, descartar o deshacer hasta que el área no se conserva, y no pasa a la siguiente.
- **CA-5**: la cota previa usa la misma función que pone el primer vértice, así que no salta al hacer clic. El texto es el mismo objeto mientras no cambia, y se rehace al cambiar de idioma.
- **CA-6 y CA-7**: «calculando» se dice con cualquier subherramienta de terreno; desde Caminos sigue «pendiente». El plano se arma con `TerrainTool.PlanOf`, sin copia. En `TrenchSightTests` solo cambia el test que nombra CA-6.
- Sin cambios no se recalcula el fantasma ni el dibujo.
- Tres archivos de producción, sin Godot ni números de diseño. Test antes que implementación y fallo inicial con aserciones.

## Límites aceptados, no son hallazgos
- **Relevo entre fantasma y piezas**: el nodo pide el dibujo antes que el fantasma y cada malla llega por su lado, así que al entrar o salir el cursor pueden verse las dos, o ninguna, durante algún fotograma. No se puede juzgar sin verlo: mirarlo al jugar la 089b.
- **Aún no se ve en el juego**: `TerrainTool.Fill` lo monta la 089b (CA-3), y las capturas son suyas.

## Para la principal
- **089b**: con un relleno pendiente y Excavar elegido, el fantasma de la zanja ya no sale, pero el nodo seguiría escribiendo ancho y profundidad junto al cursor (`TerrainToolNode.FollowCursor`). Conviene añadirlo a sus criterios; `TerrainToolNode.cs` está fuera del alcance de esta rama.
- Los dos arreglos parecen caber en la vía corta (menos de 20 líneas, solo Presentation), aunque el primero cambia comportamiento: lleva su test antes.
