# Revisión previa INDEPENDIENTE: r874-rejilla-014 (2026-12-26)

Hecha por r877, de solo lectura, en tres pasadas. **No he compilado ni ejecutado tests**: los resultados de tests y tiempos que cito son los de la ficha. Las estimaciones mías van marcadas como tales.

- 1.ª pasada: `git diff main...sesion/r874-rejilla-014` (`3710730b`..`c8a6fb86`). Tres hallazgos (H1, H2, H3).
- 2.ª pasada: `c8a6fb86..4ec3d445`, los arreglos. H1, H2 y H3 cerrados; quedaba H4, nacido del arreglo de H1.
- 3.ª pasada: `4ec3d445..8b1556d5` (`fa1c5d9a`, `8b1556d5`). H4 cerrado; sin hallazgos nuevos.

Filtro sin modelo (2.ª pasada): `comprobar-premisas.ps1` sobre `World/Terrain` y `Entities` de la rama, sin hallazgos. No lo he repetido en la 3.ª: solo cambian comentarios, una condición, un test y la ficha.

## Cerrados

- **H1 (coste del lote pequeño): cerrado** (`8efa1416`). El tramo de unas 4 celdas vuelve a `Set` celda a celda. Según la ficha, 4 valores nuevos sobre 10 000 filas pasan de 79 a 0,14 µs (antes de la rama, 0,07). El lote grande que no mueve filas tampoco copia la tabla, y la teoría de 4 y 64 valores lo vigila por memoria reservada.
  - `SetEach` devuelve las mismas celdas, en el mismo orden y sin repetir, que `Merge`. Un lote vacío va por `SetEach`, así que `Merge` nunca lee `batch[0]` de un lote vacío.
  - La propiedad aleatoria pasa a lotes de hasta 100 cambios y recorre las dos vías (estimación mía).
- **H2 (`Append`): cerrado** (`517ce614`). `ReserveRow` recupera la condición de `main`, y `Grow(Count + 1)` da la misma capacidad que antes. La ficha anota la medida: sobrecoste de `Append` con `bool`, de 14,6 % a −3,4 %.
- **H3 (test de arquitectura): cerrado** (`f79399ae`). Solo se excluyen los `get_`, y hay un doble con `set` interno y otro que solo lee.
- **H4 (texto y condición desfasados): cerrado** (`fa1c5d9a`, `8b1556d5`).
  - CA-H014-1 describe las dos vías, y el comentario de la clase de test también.
  - El lote de `Apply_ABatch_MergesIt…` da de alta o baja 10 filas, así que fusiona de verdad. He repasado a mano la tabla y las celdas esperadas; cuadran, con una fila antes y otra después del lote.
  - El comentario falso de `ObstacleRiseRow.cs` está quitado.
  - Sin la condición `changed.Count > 0`, el resultado es el mismo: con celdas repetidas que se anulen, `ReplaceFrom` reescribe las mismas filas y se devuelve una lista vacía. El editor rechaza esas repeticiones.
  - En `TerrainGridEditing.cs` el comentario dice ahora que `Separates` queda abierto a otros, como hace el test de arquitectura.
- **TDD:** los dos commits `test(...)` (`1d65dd83`, `1a773af5`) van antes de los arreglos, con fallo inicial por aserción.

## De la 1.ª pasada, sin cambios

- **Determinismo y orden de aplicación: correcto.** Entrada en orden canónico, tabla ordenada por celda, sin colecciones sin orden, azar ni reloj. Hash y guardado leen las mismas filas.
- **Deudas:** TD-344, TD-346 y TD-348 pagadas. TD-117 sigue en «Espera» (`Compact` no cambia).
- **TD-342: no necesita historia.** Su disparador se ha cumplido (generacion-del-mapa 020 `Hecha`), pero la consecuencia es despreciable: unas 3000 filas y pocos milisegundos, una vez por partida nueva (estimación). El resultado no depende del orden.

## Pendiente de la principal, no es hallazgo

- Batería completa y soak corto de la tanda. La ficha solo comprueba el día 1 a las 12:00 (`1622e6deff71784a`), no las 24:00.
- Al integrar: cerrar TD-344, TD-346 y TD-348, y descartar TD-342.

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0
