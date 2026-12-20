# Revisión previa: sesion/r478-caminos-059 (historia 059)

> Revisor: r479-previa-r478 (solo lectura, Opus) · Fecha: 2026-12-20
> Diff: `git diff main...sesion/r478-caminos-059` (6 commits, 4c66ecb5..fb5e6bea), 2 archivos de producción.

## Filtro sin modelo
- `tools/comprobar-premisas.ps1 -Ruta src/Presentation/Tools`: sin hallazgos. `-Ruta src/Game/Tools`: sin hallazgos.
- `tools/validar-docs.ps1`: 1065 archivos, 0 errores, 0 avisos.
- Sin compilar ni pasar tests (verde de la ficha: Simulation 8846; Presentation 1918/1919, con el intermitente ajeno `CameraProjectionTests.VisibleGround_AllocatesNothing`).
- TDD: `test(...)` 4c66ecb5 y 235498ef van antes de `feat(...)` 3179676b; 183a6a92 solo pasa las medidas a `Slow`.

## Equivalencia de `EarCutter` con la 040 (comprobada leyendo el código; sin defectos)
- **Giro y orden:** `_ofPosition[at] = count-1-at` cuando el área es negativa es exactamente `ring.Reverse()`. Al quitar vértices, el orden de los que quedan no cambia, así que la posición original ordena igual que el índice de la lista de la 040.
- **Clave:** `PriorityQueue<int,(long Side,int At)>` con el comparador de `ValueTuple` (primero el lado y después la posición) es el mínimo de la 040 con `<` estricto, que se queda con la primera en caso de empate. Las claves vivas son únicas por posición. Un duplicado de `(s, at)` es inocuo: tras el corte, `_side[at] = -1` y se descarta.
- **Mismo triángulo:** `AddTriangle(_previous[at])` da (anterior, at, siguiente), como la 040. El último triángulo: con p<q<r vivos, `Math.Min` da p, `_next[p]=q` y `_next[q]=r`, que es el `ring[0..2]` de la 040 y el mismo `Cross` (p, q, r). Con 3 vértices de entrada, `_anyLeft = 0` es válido. Con menos de 3 devuelve `[]`, como la 040.
- **Revalidación (completa):** convexidad y lado solo dependen de los vecinos, y se vuelven a mirar los dos al cortar. Quitar un vértice no puede hacer que una oreja deje de serlo. Una esquina bloqueada solo puede pasar a ser oreja si se corta su bloqueador registrado (si se corta otro, el registrado sigue dentro). El filtro `_blocker[corner] == at && _next[corner] >= 0` descarta las entradas viejas de `_blocks`. `Look` no puede añadir a `_blocks[at]` mientras se recorre porque `at` ya ha salido de la rejilla.
- **«Dentro o sobre» y repetidos:** la exclusión va por posición, no por punto, como la 040, así que un punto repetido en otra posición sigue bloqueando. Los cóncavos y los colineales (aristas partidas a 1 m) también bloquean.
- **Enteros:** a 8 km los `Cross` y `SquaredDistance` quedan en ≤ 1,3·10¹⁴. `DoubleArea` desbordaría a partir de unos 70 000 vértices por anillo (70 km a 1 m), lo que es imposible en el mapa. La resta en `int` antes del cast ya estaba en la 040 y no importa a esta escala.
- **`PlanPointGrid`:** columna y fila son divisiones de numerador ≥ 0, monótonas. La caja del triángulo contiene todo punto dentro o sobre él, incluidos los que caen sobre una arista o coinciden con un vértice, así que su celda se recorre. Celdas ≤ 4·n, `int` sin desborde, y el bucle de `CellOf` termina (con 1×1 se cumple). El bloqueador encontrado no cambia el resultado.

## Caché y dibujo (sin defectos)
- `PlanMeshCache`: las orejas son una función pura de los puntos del anillo ya partido. La clave `PlanRing` compara por secuencia y las colisiones de hash se resuelven con `Equals`, así que **nunca sirve una malla vieja**. Las posiciones se traducen con el `_ring` de la reconstrucción en curso, así que también vale si los índices de vértice cambian (lo prueba `OneChangedPiece_…`). La clase no influye en las orejas. `HashCode` (con semilla por proceso) solo se usa para buscar, nunca para iterar ni para guardar. El intercambio `_kept`/`_used` deja solo los anillos del último dibujo, y con un plano vacío los libera.
- `PlanDrawing`: el modelo rehace `Marks` y `Pieces` juntos (`PlanMarkModel.Refresh`), así que `ReferenceEquals` solo se salta el cambio de idioma. `PlanPieceSet.Empty` compartido no deja restos. Nada por fotograma: `_Process` sigue saliendo por referencia. El relieve tampoco se volvía a muestrear antes salvo con nuevas marcas, así que no hay regresión.
- Tests: el de equivalencia compara contra una **copia literal** del corte de la 040 con `SequenceEqual` (mismos triángulos y en el mismo orden), en más de 1000 piezas con semilla 39, partidas y sin partir. Falla de verdad si `EarCutter` difiere. Pasar del plano entero contra 2 ms a una prueba de escala para CA-1 es honesto: CA-1 pide «no recorre todo el contorno», no un tiempo. La 040 da 2,26 en esa razón y la tolerancia es 1,5.

## Hallazgos

### M1 (medio): CA-3 se mide en un clic favorable; un clic que crea un tramo largo supera los 2 ms
`tests/Presentation.Tests/Tools/PlanTriangulationSpeedTests.cs:70-87`. El clic medido añade 20 m colineales al final del zigzag, así que solo vuelve a cortar el último tramo (y la junta del final). Con la caché, un clic vuelve a cortar **toda la pieza que cambia**.
- **Escenario:** con el plano vacío o tras un punto, el jugador hace clic a 600 m en línea recta. Sale una sola banda de unos 1200 vértices a 1 m, sin nada guardado.
- **Coste estimado:** según las propias medidas de la ficha, unos 2 ms. El plano entero en frío da 2,2 ms (1,8-2,4), y el clic medido (0,99 ms) incluye ya la construcción de la malla entera, así que el corte de 1340 vértices son unos 1,2-1,6 ms más.
- **Consecuencia:** el «0,99 ms por clic» de la ficha (Verde final y Desviaciones) no es el peor clic de un plano de 600 m.
- **Arreglo:** añadir al test el peor clic (un tramo recto nuevo de 600 m sobre la caché vacía) y anotar en la ficha su medida.
  - Si pasa de `BudgetMs`, CA-3 queda parcial: ficha honesta y decisión del usuario (aceptar, o la propuesta de hilos ya anotada), no un test rebajado.
  - Otra salida: optimizar más (por ejemplo, quitar la reserva de `_blocks ?? []` y el `ImmutableArray` intermedio por pieza) y volver a medir.

### m1 (menor): la equivalencia no cubre los contornos con vértices repetidos
`PlanTriangulationSpeedTests.cs:43` filtra `piece.Contour.Distinct().Count() == piece.Contour.Length`, porque `VerticesMm` de la malla elimina los repetidos y el oráculo ya no tendría el anillo. Producción sí corta anillos con un vértice repetido (contornos pellizcados, `PlanMeshBuilder.Add` en `src/Presentation/Tools/PlanPieceMesh.cs:185-195`). El razonamiento de arriba dice que son equivalentes (exclusión por posición), pero ningún test lo fija.
- **Escenario:** un trazo que se toca a sí mismo da una pieza con el mismo vértice dos veces. Un cambio futuro de `PlanPointGrid` que excluyera por punto en vez de por posición pasaría todos los tests.
- **Arreglo:** comparar `EarCutting.Of(points)` (interna) con `Story040EarCutting` sobre los **puntos del anillo** de cada pieza, sin filtrar los repetidos. El oráculo ya acepta una lista de puntos.

## No son hallazgos (decisiones o propuestas ya anotadas)
- **`BudgetMs = 2` solo en el test (`[PREGUNTA: aplicada la recomendada]`):** «sin números de diseño en el código» se refiere a producción, y ningún código de producción lee este valor. Un presupuesto de CPU que fija un ADR es un criterio de prueba, no balance. **Recomendación:** dejarlo en el test citando ADR-0016 D6 y retirar la `[PREGUNTA]`. Pero el texto de CA-3 dice «lo que fija `data/`», y cambiar el criterio es decisión del usuario o de la principal, no de la rama.
- **Tamaño:** `PlanPieceMesh.cs` tiene unas 560 líneas, pero la regla de `codigo.md` es por clase: `EarCutter` ~150, `PlanPointGrid` ~100, y los métodos ≤ 30 líneas con complejidad < 10. Separarlas en otro archivo ya está propuesto en la ficha.
- **`_blocks[at] ?? []`:** reserva una lista por vértice cortado, solo al reconstruir y nunca por fotograma. Se descarta como hallazgo (cubierto por la opción de optimizar de M1).
- **Ficha honesta:** captura PENDIENTE con lo que debe mirar el usuario. El intermitente ajeno está anotado y las desviaciones están explicadas.

Veredicto (previa): CON DEFECTOS
Hallazgos abiertos (previa): 2

## Repaso (r483-repaso-r478, 2026-12-20; solo `f99fdecc` y `cd6f3e4b`, leyendo, sin compilar)
- **M1, cerrado.** `AClickThatDrawsAStraightStrokeOf600M_…` (`PlanTriangulationSpeedTests.cs:84-101`) es `Slow`. Crea `after` fuera del cronómetro y usa una caché nueva en cada pasada, con solo `Empty` antes. Así mide la malla entera de un tramo recto nuevo sin nada guardado, que es el peor clic que describía M1. Hace una pasada de calentamiento y toma la mediana de 7. Su aserción es `median < BudgetMs`, y `BudgetMs = 2` cita ADR-0016 D6 y la decisión de la principal (`:21-23`). Las cifras de la ficha cuadran con el código: 1208 vértices que imprime el test, la tabla libre/12/24 hilos y las pasadas en uso normal.
- **m1, cerrado.** `RingOf` da un índice por posición, y `PlanMeshBuilder` deduplica por índice, no por punto. Por eso `VerticesMm` conserva el punto repetido y el oráculo de la 040 corta el mismo anillo. `GridStrokes_…` ya no filtra. `RingsWithAPointTwice_…` cubre una pieza pellizcada, una muesca y un espolón de ida y vuelta por pieza (semilla 39). Puede fallar de verdad: la ficha anota la mutación de `FirstIn` (excluir por punto), que lo hace fallar en «pinched» mientras `GridStrokes_…` sigue pasando.
- **Ficha.** CA-H059-3 está `[ ]` PARCIAL, con una tabla honesta y las dos opciones del usuario: (a) aceptar con la máquina libre, (b) la historia de hilos. Es una decisión pendiente, no un defecto de código, y no cuenta como hallazgo. Para pulir al cerrar, no es un hallazgo: el punto «Margen del clic» de Desviaciones y la línea del clic en Verde final conservan cifras de una pasada anterior (0,99 y 1,87 ms). No se contradicen con la tabla, que las abarca (favorable 1,1-2,1 ms).
- **Intermitencia.** Sí, los tres tests `Slow` de tiempo pueden fallar en la batería completa. xUnit ejecuta en paralelo las clases del ensamblado, y con otra sesión compilando a la vez ya se han medido 2,04-2,07 ms.
- **Propuesta sin rebajar el listón**, para la historia que resuelva CA-3, no para esta rama:
  - (1) Poner las clases de medida en una `[Collection]` con `DisableParallelization = true`, para que no compitan con los tests del propio ensamblado.
  - (2) Medir el tiempo de CPU del hilo en vez del reloj de pared, o tomar el **mínimo** de N pasadas en lugar de la mediana: la carga ajena solo suma tiempo.
  - (3) Si sigue habiendo ruido, añadir una medida base del mismo run (un corte de referencia fijo) y exigir a la vez la razón y el absoluto.
  - (1) y (2) mantienen los 2 ms absolutos.

Veredicto: APROBADA
Hallazgos abiertos: 0
