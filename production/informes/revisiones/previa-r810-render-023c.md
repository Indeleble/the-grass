# Revisión previa: r810-render-023c (`main...sesion/r810-render-023c`, `5928c77f`)

> **Fecha**: 2026-12-25 · **Sesión**: r813 (solo lectura, sin `dotnet`, Godot ni subagentes) · **Pasada**: 2.ª (la 1.ª, sobre `0df02d4c`, salió con 4 hallazgos: commit `3aae45a7`)

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

## Filtro sin modelo
- `comprobar-historia -Rama`: 2 historias (023c y 023c-2), sin problemas. `comprobar-deuda -Rama`: solo TD-534 (EXACTA), con destino.
- `comprobar-premisas` no se ha pasado: solo mira `Simulation` y `ModApi`, que la rama no toca.
- `git merge-tree` con `main` (`d1a4c4fa`): sin conflictos. Lo que ha entrado en `main` no toca los archivos de los caminos. Árbol de la rama limpio.
- El verde es el que declara la ficha (Presentation 2 487, Simulation 9 552): aquí no se ha ejecutado ninguna prueba del proyecto.

## Hallazgos de la 1.ª pasada, repasados

**1 · medio · un camino largo en diagonal tardaba segundos en verse. CERRADO** (`28ed3b10`).
- `RoadFieldTracker` y `RoadFieldTile.Generate` usan ahora la misma prueba por segmento, `RoadFieldSquare.IsReachedBy` (`RoadFieldTile.cs:27`): cajas más banda a lo largo del segmento.
- Traducida a Python y comparada con la fuerza bruta (250 segmentos al azar, incluidos puntos sueltos, rectos y bordes exactos de trozo): 1 758 trozos descartados comprobados, **ninguno tenía camino**. En 44 casos acepta un trozo que resulta vacío; es lo que avisa su comentario y solo gasta un turno.
- Calculado para una diagonal a 45°, a 60 fps y 2 trozos por fotograma:

| Largo | Trozos antes | Trozos ahora | Tiempo antes | Tiempo ahora |
|---|---|---|---|---|
| 200 m | 25 | 13 | 0,2 s | 0,1 s |
| 500 m | 144 | 34 | 1,2 s | 0,3 s |
| 1 000 m | 529 | 67 | 4,4 s | 0,6 s |
| 2 000 m | 2 025 | 133 | 17 s | 1,1 s |

- La tesela se crea con la primera muestra que tiene camino: un trozo vacío ya no reserva nada, ni siquiera los aceptados de más.

**2 · menor · la igualdad con la definición no tenía test. CERRADO** (`1b810c3c`).
- `Generate_ObliqueOverlappingRoads_IsTheFieldOfTheDefinition` compara todas las muestras de 9 trozos con una referencia escrita aparte (otra fórmula de distancia), con caminos oblicuos, solapados, de varios anchos, de un punto y no dibujados, en los dos órdenes.
- La ficha dice que se comprobó que falla al estropear `Range` y el empate de `Offer`.

**3 · menor · comentario falso en `ValleyTerrainFeed.TakeRoads`. CERRADO**: ahora dice lo que hace `StepPublication.Merge`.

**4 · menor · límite de 2 ms (p99) sin medir y sin destino. CERRADO**: lo recoge la historia nueva 023c-2 (`Lista`, 2 archivos), con la medida en reposo y contra el terreno real.

## Lo que se pidió mirar, sobre el código final
- **Resultado de la tesela sin LINQ: el mismo.** En la 1.ª pasada, 400 casos al azar idénticos entre el algoritmo antiguo y el nuevo. Los arreglos no cambian la distancia ni la regla del empate; solo descartan antes segmentos que no alcanzan el trozo y muestras que no están dentro del margen.
- **Coste por fotograma sin red nueva**: una comparación de referencia por publicación y una cola vacía. Sin `DrawnIn`, `Update` ni `CommitTiles`.
- **Coste al llegar una red**: el marcado mira la caja de cada segmento; en el peor caso (una diagonal de todo el mapa) son unas 15 600 pruebas de aritmética simple, una sola vez.
- **Reservas**: 0 B sin red nueva y 0 B en trozos sin camino, con test. Con red nueva se copian los ejes una vez y cada tesela subida reserva unos 21 KB, con el tope de 2 por fotograma.
- **Trozos sin borrar**: no los hay.
  - El rastreador marca los trozos del tramo anterior y los del nuevo con la misma prueba que crea las teselas, así que todo trozo que tuvo tesela se vuelve a marcar.
  - La bomba genera con las secciones más recientes, también para los que esperaban, y llama a `RemoveTile` si no queda camino.
- **TDD y alcance**: `test` antes que `feat` y antes que `fix`; los 4 fallos iniciales de los arreglos son por aserción. 5 archivos de producción, los de la ficha.
- `ReachWith` y `RoadFieldReach` se han quitado sin dejar usos; su test se fue con ellos y la ficha lo explica.

## Queda apuntado (no se puede ahora)
- Capturas de CA-H023c-4: las tiene que aceptar el usuario. La de cancelar (CA-H023c-3) espera a que la interfaz cancele.
- Medida de los 2 ms (p99): historia 023c-2, con la máquina en reposo y la 023c integrada.
- TD-534 (faldón, `ValleyView.cs`): historia render 041, `Lista`.
- Forma real de las uniones y unión con tramo curvo: 023d (CA-H023c-7 y CA-H023c-8), bloqueada por herramientas 052b.

## Para la principal, al integrar
- Épica: la fila 023c pasa a `Implementada` y falta la fila de la 023c-2 (`Lista`, tras la 023c, en serie con 041 y 020b por `ValleyView.cs`).
- `hallazgos-abiertos.md`: cerrar el 5 y el 12 de r295 y J1. H11 apunta a CA-H023c-4 y debe apuntar a CA-H023c-8 (023d).
