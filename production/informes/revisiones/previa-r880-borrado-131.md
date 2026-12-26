# Revisión previa de `sesion/r880-borrado-131` (herramientas 131)

Fecha: 2026-12-26 · Sesión: r881-previa-r880 · Alcance: `git diff main...sesion/r880-borrado-131` (`6280c17e`, `5ae21870`, `648eece3`); repaso: `45a35a83`

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

## Filtro sin modelo
- `comprobar-premisas.ps1` (en el worktree de r880, primera pasada): sin hallazgos.
- `comprobar-historia.ps1` (ficha 131, primera pasada): sin problemas.
- `comprobar-deuda.ps1` (repasado con `RoadMagnet.cs` y `RoadEditSelection.cs`): sin deuda abierta.
- No se ha compilado ni pasado ninguna batería (lo pide el encargo). El verde y el fallo inicial son los que anota la ficha, anteriores a `45a35a83`: el refactor queda sin compilar en esta revisión.

## Hallazgos

### m1 · menor · distancia al cuadrado repetida · CORREGIDO (`45a35a83`)
- `RoadEditSelection` usa `RoadMagnet.SquaredDistance`, ahora `internal static`, y se borra la copia. Mismo cuerpo, así que no cambia el comportamiento; no quedan otras llamadas sin calificar.
- Commit `refactor(...)` aparte; `RoadMagnet.cs` reclamado por r880.

## Deuda solucionable pendiente
- Ninguna. No queda nada apuntado.

## Comprobado y sin hallazgo
- CA-H131-1 a 9: el código cumple cada uno y tienen casos en `RoadEditSelectionTests`, con sus fronteras (radio, radio + medio ancho, separación exacta, empates por id, cuatro estados finales).
- Orden del clic frente a la regla 15: nodo, tramo del camino seleccionado, otro camino, pasarela, nada.
- TDD: `6280c17e` trae el test con firmas que compilan, antes de `5ae21870`; la ficha anota aserciones que fallan.
- Arquitectura: solo lee `PublishedRoadNetwork`; sin Godot, sin valores de diseño en el código (radio, separación y tipo pasarela entran por `RoadEditRules`).
- Índice por trozo: los tramos en el borde de un trozo se registran en los dos lados, así que `SectionsAt` (consulta de un punto) no pierde ramas.
- `network.Section`/`Node` con la selección actual lanzan si el id no existe: hoy la red no quita filas (`RemoveSection` no tiene llamadas en `src/`) y soltar la selección que deja de estar viva es CA-H140-7.

## Para la principal (fuera de esta rama, no cuenta)
- Decisión «se borra por tramos y nodos» frente a las fichas 133 y 140: CA-H133-4 y su `[PREGUNTA]` 3 dejan borrar un camino entero, y la 131 selecciona el camino con el primer clic (regla 15). Además, con un camino seleccionado, Supr apuntando a un tramo corto (que el clic no puede seleccionar) marcaría el camino entero según CA-H140-3, no ese tramo. Conviene confirmarlo y ajustar 133/140 antes de darlas por `Lista`.
