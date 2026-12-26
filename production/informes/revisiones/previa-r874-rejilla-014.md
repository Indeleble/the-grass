# Revisión previa INDEPENDIENTE: r874-rejilla-014 (2026-12-26)

Hecha por r877, de solo lectura, en dos pasadas completas. **No he compilado ni ejecutado tests**: los resultados de tests y tiempos que cito son los de la ficha. Las estimaciones mías van marcadas como tales.

- 1.ª pasada: `git diff main...sesion/r874-rejilla-014` (`3710730b`..`c8a6fb86`). Tres hallazgos (H1, H2, H3).
- 2.ª pasada: `c8a6fb86..4ec3d445`, los arreglos. H1, H2 y H3 cerrados; queda H4, nacido del arreglo de H1.

Filtro sin modelo (2.ª pasada): `comprobar-premisas.ps1` sobre `World/Terrain` y `Entities` de la rama, sin hallazgos.

## Hallazgo abierto (rutas y líneas de la rama en `4ec3d445`)

### H4 (menor). El arreglo de H1 deja texto y una condición que ya no se corresponden
Desde `8efa1416`, un lote que añade o quita hasta 8 filas se aplica celda a celda. No cambia ningún resultado.

| Dónde | Qué pasa | Arreglo propuesto |
|---|---|---|
| Ficha 014, CA-H014-1 (marcado) | Dice que el lote se aplica «en una sola pasada sobre la tabla (fusión)». Ya solo es así con más de 8 altas o bajas | Reescribir el criterio con las dos vías |
| `ObstacleRiseBatchTests.cs:11` y `:32-42` | El comentario de clase y `Apply_ABatch_MergesIt…` hablan de fusión, pero ese lote mueve 3 filas y va por `SetEach`. La fusión solo la ejercita la propiedad aleatoria | Ampliar el lote del test para que fusione, o renombrarlo; corregir el comentario |
| `ObstacleRiseRow.cs:66` | «Of a repeated cell every change counts, which can only tip the choice towards merging» es falso: cada cambio se compara con la tabla de antes. Celda ausente con (5, 0): cuenta 1 y en orden mueve 2 filas | Corregir o quitar. El editor rechaza las celdas repetidas, así que solo afectaría a la velocidad |
| `ObstacleRiseRow.cs:103` | `if (changed.Count > 0)` es siempre cierto: a `Merge` solo se llega con más de 8 cambios que dan de alta o de baja una celda | Quitar la condición |

## Cerrados

- **H1 (coste del lote pequeño): cerrado** (`8efa1416`). El tramo de unas 4 celdas vuelve a `Set` celda a celda. Según la ficha, 4 valores nuevos sobre 10 000 filas pasan de 79 a 0,14 µs (antes de la rama, 0,07). El lote grande que no mueve filas tampoco copia la tabla, y la teoría de 4 y 64 valores lo vigila por memoria reservada.
  - `SetEach` devuelve las mismas celdas, en el mismo orden y sin repetir, que `Merge`. Un lote vacío va por `SetEach`, así que `Merge` nunca lee `batch[0]` de un lote vacío.
  - La propiedad aleatoria pasa a lotes de hasta 100 cambios y recorre las dos vías (estimación mía).
- **H2 (`Append`): cerrado** (`517ce614`). `ReserveRow` recupera la condición de `main`, y `Grow(Count + 1)` da la misma capacidad que antes. La ficha anota la medida: sobrecoste de `Append` con `bool`, de 14,6 % a −3,4 %.
- **H3 (test de arquitectura): cerrado** (`f79399ae`). Solo se excluyen los `get_`, y hay un doble con `set` interno y otro que solo lee.
- **TDD:** los dos commits `test(...)` (`1d65dd83`, `1a773af5`) van antes de los arreglos, con fallo inicial por aserción.

## De la 1.ª pasada, sin cambios

- **Determinismo y orden de aplicación: correcto.** Entrada en orden canónico, tabla ordenada por celda, sin colecciones sin orden, azar ni reloj. Hash y guardado leen las mismas filas.
- **Deudas:** TD-344, TD-346 y TD-348 pagadas. TD-117 sigue en «Espera» (`Compact` no cambia).
- **TD-342: no necesita historia.** Su disparador se ha cumplido (generacion-del-mapa 020 `Hecha`), pero la consecuencia es despreciable: unas 3000 filas y pocos milisegundos, una vez por partida nueva (estimación). El resultado no depende del orden.

## Pendiente de la principal, no es hallazgo

- Batería completa y soak corto de la tanda. La ficha solo comprueba el día 1 a las 12:00 (`1622e6deff71784a`), no las 24:00.
- Al integrar: cerrar TD-344, TD-346 y TD-348, y descartar TD-342.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 1
Deuda solucionable pendiente: 0
