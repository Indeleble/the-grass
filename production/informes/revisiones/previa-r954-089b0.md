# Revisión previa: `sesion/r954-089b0` (historia 089b0)

Revisor: r956, solo lectura, 2026-12-27. Diff `main...sesion/r954-089b0`, punta `251f7d5d6`. Sin compilar ni pasar tests: build, formato, baterías y hash son los que declara la ficha. El hallazgo 1 se ha medido con un modelo en Python del corte (`SplitWhereTheyMeet`, misma aritmética entera y mismo orden de lados), no con el código C#.

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

## Repaso de los arreglos (r961, 2026-12-27, `251f7d5d6..6f31f0a28`)
Solo lectura, sin compilar: build, tests y hash son los que declara la ficha. El corte nuevo se ha medido con un modelo en Python de `CutWhereTheyMeet`, no con el código C#.
- **1, serio: CERRADO.** `SplitWhereTheyMeet` desaparece; `Of` usa `PlatformOutline.CutWhereTheyMeet`.
  - **Acaba siempre**: ya no hay bucle que repita el corte. Las paradas (vértices y cruces) se calculan una vez y cada lado se parte una vez por ellas. Después, `Plane` añade en cada vuelta un lado que no cruza ninguno, y de esos hay un número finito.
  - **Par-impar**: la función devuelve cada trozo tantas veces como se recorre. Quitar repetidos pasa a `Once`, que solo usa `Around`, con el mismo orden y resultado que antes. Cada lado sale como una cadena de su inicio a su final, así que el contorno sigue cerrado.
  - **Modelo**: los dos trazos del informe y 2400 al azar (franjas de 20 m × 12 mm, 100 mm y 1 m; 4 km × 12 mm; cuadrados de 8 mm a 4 km). Ningún trozo cruza ni toca a otro fuera de sus extremos, todos los vértices tienen grado par y unos 66 000 puntos a más de 2 mm de los lados dan la misma paridad que el trazo.
  - El trazo de (6, 6) da lista vacía: redondeado, cada trozo se recorre un número par de veces. Es correcto.
- **2, menor: CERRADO.** Queda un solo cruce, `CrossingOf`; la pajarita da (3, 3) en los dos sentidos. `Crossing` vuelve a `Meet` e `IsInside` es privado.
- **3, menor: CERRADO.** El test afirma que (10400, 7800) es el único vértice nuevo, y la superficie es exacta en los dos tests.
- **Tests**: antes que el arreglo (`5ab0e2828`), con tope de 30 s y fallo inicial anotado; refactors en commits aparte. `comprobar-historia.ps1`, sin problemas; `comprobar-deuda.ps1`, ninguna EXACTA.
- Sin hallazgos nuevos. Lo que sigue es la revisión original, de `251f7d5d6`.

## Hallazgos (cerrados; ver el repaso)
1. **Serio. Un área muy estrecha deja el juego colgado** (`src/Simulation/Geometry/SimplePieces.cs:48-68`, `SplitWhereTheyMeet`).
   - **Qué pasa**: cada pasada corta por los cruces, los redondea al milímetro y vuelve a buscar. Con lados casi paralelos, el redondeo tuerce los trozos y crea un cruce nuevo un poco más allá, pasada tras pasada. Es lo que ya advierte `PlatformOutline.Cut` (comentario: «the pieces would cross anew, a millimetre further each time»).
   - **Escenario** (mm): (6, 6), (20000, 8), (7, 7), (20015, 8). Son cuatro clics: dos en cada extremo de una línea de 20 m. En el modelo, los lados pasan de 4 a 1239 en 413 pasadas y sigue creciendo a 3 lados por pasada cuando se corta a los 20 s. Cada pasada es cuadrática.
   - **No hace falta que sea tan fina**: también falla un zigzag de 16 clics en una franja de 1 m de ancho: (857, 544), (20972, 938), (9, 229), (20141, 64), (16, 892), (20140, 328), (935, 590), (20086, 529), (552, 267), (20199, 407), (8, 556), (20286, 360), (265, 555), (20394, 894), (413, 542), (20541, 546). Salió tras 155 trazos al azar de esa forma que sí acabaron.
   - **Acaba en teoría** (cada corte reduce la caja del lado), pero tras un número de pasadas que puede acercarse a los milímetros del lado. No hay tope.
   - **Alcance**: hoy nadie llama a la función; la 089b1 la usará al terminar el trazo y la 089b3 al dibujarlo. No deben construirse encima antes del arreglo.
   - **Por qué no lo ven los tests**: los trazos al azar son cuadrados (20 m, 8 mm, 4 km), nunca largos y estrechos. Con esas formas el modelo acaba en 4 pasadas o menos y se desvía como mucho 1,03 mm.
   - **Arreglo**: cortar una sola vez como `PlatformOutline.Cut`: reunir vértices y cruces redondeados y partir cada lado por todos los puntos cuya celda atraviesa (`StopsOf` y `GoesThrough`). Conviene compartir ese código, pero `Cut` quita repetidos (`AddOnce`) y aquí hay que conservar cuántas veces se recorre cada trozo, por la regla par-impar. Un tope de pasadas no basta: dejaría cruces sin cortar, y `Faces` e `Inside` cuentan con que no los haya.
   - **Test antes**: los dos trazos de arriba y una tanda al azar de franjas largas y estrechas (20 m × 12 mm, 100 mm y 1 m), con `AssertWellFormed` y `AssertCovers`, y con tiempo máximo para que el fallo inicial no cuelgue la batería. Corregir después el comentario del bucle y el de coste de la clase.
2. **Menor. `CrossingPoint` repite `PlatformOutline.CrossingOf` con otro redondeo** (`SimplePieces.cs:104-113` frente a `PlatformOutline.cs:24`, misma carpeta).
   - La nueva redondea las mitades alejándose del inicio del primer lado, así que el resultado depende del orden y del sentido del trazo. La pajarita (0, 0), (5, 5), (5, 0), (0, 5), en mm, da el cruce en (3, 3), y recorrida al revés, en (3, 2). `CrossingOf` redondea siempre hacia el mismo lado.
   - No rompe CA-H089b0-8 (misma entrada, misma salida), pero hay dos reglas para el mismo cruce.
   - **Arreglo**: usar `CrossingOf`, que ya da `null` si no se cruzan. `JunctionOverlap.Crossing` puede volver a ser privado o integrarse de nuevo en `Meet`. Sale casi solo con el arreglo del 1.
3. **Menor. El test del hueco no comprueba el cruce que pide CA-H089b0-4** (`tests/Simulation.Tests/Geometry/SimplePiecesTests.cs`, `A_hole_is_left_out_and_the_cuts_are_shared_by_two_pieces` y `The_area_of_the_holed_trace_leaves_the_hole_out`).
   - Falta afirmar que (10400, 7800) es el único vértice de las piezas que no está en el trazo.
   - La superficie se acepta con ±1000 mm², pero ese cruce cae justo en el milímetro: debe ser 388 500 000 exactos.

## Comprobado y correcto (al leer)
- **Desbordes**: `Predicates.Cross` y `Dot` van en `checked`; el producto del cruce se hace en `Int128`; el cruce queda dentro de la caja del lado, así que la conversión a `int` es segura. En el mapa de 4 km sobra margen, también en la suma de `DoubleArea`. Fuera de rango lanza una excepción, no da un valor falso.
- **Determinismo**: puntos y lados ordenados por (X, Z); los `Dictionary` y `HashSet` solo se consultan, nunca se recorren; `OrderBy` es estable. Sin `double`.
- **Degenerados**: vértices repetidos, todo en línea, menos de tres vértices, lado de ida y vuelta: quedan sin lados o con paridad par y dan lista vacía. Si queda algún lado, encierra área, y siempre hay una cara exterior para `Inside`.
- **Caras, una vez cortado bien**: el giro de `Walk`, la paridad de `Inside` y el corte de `Cut` son coherentes. Cada corte parte una cara en dos, así que `Pieces` acaba. `Connect` siempre encuentra una pareja visible.
- **Refactor de `JunctionOverlap` y `StrokeBand`**: mismo comportamiento, en su propio commit.
- **Commits**: test, refactor, implementación y ficha, en ese orden; el fallo inicial es de aserción.
- **Scripts**: `comprobar-premisas.ps1` sobre `Geometry`, sin hallazgos; `comprobar-historia.ps1`, sin problemas; `comprobar-deuda.ps1`, ninguna EXACTA.

## Descartado
- `SimplePieces.cs` tiene 313 líneas; el umbral de 300 es orientativo y se refiere a la clase. Con el arreglo del 1 debería bajar.

## Para la principal
- La 089b1 y la 089b3 esperan a que esta rama esté limpia e integrada.
- El arreglo del 1 toca lógica de `src/Simulation`: va por la vía normal, no por la corta. Puede añadir `PlatformOutline.cs` a los archivos (4 de producción, dentro del tope); ya está dentro del reclamo de r954.
