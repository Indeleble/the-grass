# Revisión previa INDEPENDIENTE: r874-rejilla-014 (2026-12-26)

Hecha por r877, de solo lectura, sobre `git diff main...sesion/r874-rejilla-014` (`3710730b`..`c8a6fb86`), una pasada completa. **No he compilado ni ejecutado tests**: los resultados de tests, SimCli y tiempos que cito son los de la ficha. Las estimaciones de coste mías van marcadas como tales.

Filtro sin modelo: `comprobar-premisas.ps1` sobre `World/Terrain` y `Entities` de la rama, sin hallazgos; `comprobar-historia.ps1`, sin problemas; `comprobar-deuda.ps1`, 4 exactas (TD-117, 344, 346, 348). Árbol de la rama limpio.

## Hallazgos (rutas y líneas de la rama)

| # | Gravedad | Dónde | Hallazgo |
|---|---|---|---|
| H1 | medio | `ObstacleRiseRow.cs:57-134` | El lote pequeño, el único que hay hoy en el juego, hace más trabajo que antes |
| H2 | menor | `ColumnStorage.cs:58-70` | `Append`, camino caliente de todas las tablas, lleva más código por fila y no se ha medido |
| H3 | menor | `TerrainEditorArchitectureTests.cs:75-78` | El test de TD-344 no ve un `set` interno, aunque su comentario dice que vigila todo cambio nuevo |

### H1. Coste del lote pequeño
- El único que sube cotas en producción es `ApplySegmentHandler.RaiseWalls` (`:194-212`), una vez por tramo terminado y con las celdas de ese tramo. Con `segment_size_m` = 4 y celdas de 2 m, son unas 4 celdas.
- `Merged` copia a una lista **todas** las filas desde la primera celda del lote hasta el final de la tabla (`:67`, `:102`). `ReplaceFrom` las borra y las vuelve a añadir una a una en las dos columnas (`:121-134`).
- Escenario: 10 000 celdas con muro y un tramo de 4 celdas al principio del mapa. Se reservan unos 80 KB y se reescriben 10 000 filas. Si solo cambia el valor, antes eran 4 búsquedas binarias y 4 escrituras. Si nada cambia, la lista se construye igual y se tira.
- La medida de CA-H014-4 (11,2 → 5,2 ms) es de 10 000 altas de golpe, un caso que hoy no se da. Estimo que lo perdido son decenas de microsegundos por tramo: poco, pero en sentido contrario al objetivo de la historia.
- Arreglo propuesto: fusionar solo la ventana entre la primera y la última celda del lote, y mover la cola en bloque una vez, solo si cambia el número de filas. Otra opción es fusionar desde el final, sin lista, como `FillStrata.MergeOnTop`. Añadir a la ficha la medida de un lote de 4 celdas sobre 10 000 filas, antes y después.

### H2. `Append` sin medir
- `Append` e `InsertAt` llaman a `ReserveRow`, que ahora pasa por `ReserveRows(1)`: dos operaciones `checked` y una comparación más por fila, y un método más grande, que el JIT puede dejar de integrar.
- El propio `Append` avisa (`:46-48`) de que un rodeo parecido lo encareció entre 1,5 y 2 veces (entidades 015).
- Arreglo propuesto: dejar `ReserveRow` como estaba y sacar el crecimiento a un método privado común. Si se prefiere mantenerlo, medirlo con `TablePerformanceTests` (ya compara con `DirectAppendStorage`) y anotarlo.

### H3. Hueco del test de arquitectura
- `IsSpecialName: false` excluye los `get` y también los `set`. Una futura propiedad `internal … { get; set; }` de `TerrainGrid` se podría escribir desde fuera del editor sin que el test fallara. Hoy no hay ninguna.
- Arreglo propuesto: excluir solo los `get_`.

## Determinismo y orden de aplicación: correcto
- **Orden de entrada.** `TerrainEditor.InCanonicalOrder` ordena por celda y unidades antes de `SetRises`. Dos elementos que empatan son idénticos, así que un `Array.Sort` no estable no influye.
- **Celda repetida.** Manda la última, como con `Set`. Se marca como cambiada si algún valor intermedio difiere, aunque acabe igual: es lo que hacía `Set`. Además, `CanApply` rechaza las repetidas.
- **Tabla resultante.** Queda ordenada por celda, con una fila por celda y sin subidas a 0. Hash y guardado leen las mismas filas en el mismo orden.
- **Cambios publicados.** `ReliefChanged` recibe las celdas en orden ascendente. Antes una repetida se anotaba dos veces; `TerrainChangeRecorder.Run` ordena y quita repetidas, así que lo publicado y las versiones no cambian.
- **Lote vacío o sin cambios.** No toca la tabla ni anota nada.
- **Fallo a medias.** `ReplaceFrom` reserva en las dos columnas antes de borrar. La lista es una copia, así que no lee memoria ya reescrita.
- **Carga.** Sigue con `Set`, en orden y sin anotar cambios.
- Sin `Dictionary`, `HashSet`, azar ni reloj en el código nuevo.

## Deudas que la rama dice pagar
- **TD-346: pagada** en su enunciado (el lote grande deja de ser n·m), con H1 por corregir.
- **TD-348: pagada.** `TerrainGrid.cs` queda en 191 líneas. He comparado lo movido a `TerrainGridEditing.cs`: solo cambian la cabecera y los comentarios. Va en su propio commit `refactor`.
- **TD-344: pagada**, con H3 por corregir. El test lee el IL de todos los tipos de `Simulation`, también lambdas e iteradores, y tiene su contraprueba (`Meddler`). `ILoadedWalkingClosures` queda fuera a propósito: es la vía estrecha de la carga (rejilla 013).
- **TD-117:** toca `ColumnStorage.cs`, pero trata de `Compact`, que no cambia. Sigue en «Espera».

## TD-342: no necesita historia
- **Disparador cumplido:** generacion-del-mapa 020 está `Hecha` y `TerrainHandOff.Of` entrega los afloramientos en el orden en que se colocaron, no por celda. `FillStrata.Push` desplaza filas de verdad.
- **Consecuencia despreciable (estimación):** con 1,5 afloramientos por km², 16 km² y como mucho 2000 m³ cada uno, salen unos 24 afloramientos de unas 125 celdas: unas 3000 filas. Son pocos milisegundos, una vez por partida nueva. La carga de un guardado llega en orden y no desplaza nada.
- **El resultado no depende del orden:** los afloramientos no se solapan y la tabla queda ordenada por celda.
- **Propuesta para la principal:** pasarla a descartada con este motivo, no dejarla en «Espera». Si algún día se toca `TerrainHandOff.cs`, basta con ordenar por celda en la misma expresión.

## Tests y proceso
- El commit `test(...)` va antes que el `feat(...)`, y el fallo inicial es por aserción.
- La propiedad de CA-H014-2 usa un modelo propio con semilla fija y cubre altas, cambios, bajas, valores iguales y repetidas.

## Pendiente de la principal, no es hallazgo
- Batería completa y soak corto de la tanda. La ficha solo comprueba el día 1 a las 12:00 (`1622e6deff71784a`, el mismo que anotan otras fichas de `main`), no las 24:00.
- Al integrar: cerrar TD-344, TD-346 y TD-348, y descartar TD-342.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 3
Deuda solucionable pendiente: 0
