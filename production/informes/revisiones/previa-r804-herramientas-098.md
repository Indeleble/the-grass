# Revisión previa: r804-herramientas-098 (`main...sesion/r804-herramientas-098`, `9393409f`)

> **Fecha**: 2026-12-25 · **Sesión**: r805 (solo lectura, sin `dotnet` ni subagentes) · **Pasada**: 1.ª

Veredicto: CON DEFECTOS
Hallazgos abiertos: 4
Deuda solucionable pendiente: 2

Método: lectura del código y un port a Python (temporal, fuera del repo) de `Outline`, del troceo de lados y del corte en triángulos, con trazos al azar de 2 a 20 m de ancho. Mide el algoritmo portado, no el binario: cada arreglo empieza por su test en C#.

## Hallazgos
1. **Medio. Un trazo casi recto pierde el anillo único y se dibuja entero por piezas solapadas** (`StrokeBand.cs`, `Fits`). El vértice interior, redondeado a 1 mm, cae a veces una fracción de milímetro antes del inicio de la cuerda, y `onAfter >= 0` no lo tolera. Ejemplo con 2 m: (18450, 44724), (17755, 42646), (9982, 19453), quiebro de 0,035°. Con 2 m falla en torno al 50 % de los quiebros de 0,003°, el 25 % de los de 0,03° y casi ninguno desde 0,1°; con más ancho, menos. Un solo quiebro así oscurece el trazo entero y le pone bordes internos. Incumple CA-H098-2 (ahí un anillo cabe).
   Arreglo probado en el port: admitir en `onAfter` 2 mm por detrás del inicio (`-2 · longitud`). De 500 trazos casi rectos, los partidos bajan de 185 a 0, todos simples y triangulados enteros. Test: el ejemplo y un barrido de quiebros de 0,002° a 0,6°.
2. **Medio. En el dibujo por piezas, un triángulo de cierre muy fino no se triangula entero** (`StrokeBand.cs`, `Outline`, filtro `DoubleArea > 0`). Con ancho de más de 4 m sus lados se trocean cada 2 m, los puntos redondeados coinciden y `PlanMesh.Failure` avisa. Ejemplo con 8 m: (36619, 30586), (29506, 33698), (24250, 35998), (-2744, 47804), (-26221, 57468), (-47017, 66047), (-67232, 74390). Falla con esquinas exteriores a 1-2 mm (6 y 10 m de ancho) y hasta 4 mm (20 m). Incumple CA-H098-3b. El arreglo del 1 no lo cierra: basta un quiebro cerrado o un lazo en otro punto del trazo.
   Arreglo: no dar como pieza los triángulos de cierre finos; el umbral de 2 mm de `AddOuter` no llega para 20 m. Test en `TrenchMarksTests` con quiebro casi recto más lazo, a 8 y 20 m.
3. **Menor. La banda se sale del mapa** (`TrenchMarks.cs`, `BandOf`). Las celdas se recortaban a la rejilla; `Outline` no. Un trazo junto al borde, o su fantasma, se dibuja hasta medio ancho (10 m con 20 m) fuera del mapa, flotando a la altura de la última celda (`TerrainHeightSampler.HeightAt` satura). La ficha no lo decide.
   Arreglo: recortar al rectángulo del mapa. Las piezas de `Polygons` son convexas y se recortan sin casos raros, si se admite que ahí se vea por piezas; si no, recortar el anillo.
4. **Menor. Comentarios que contradicen el código** (`StrokeBand.cs`). `Predicates` define izquierda y antihorario vistos en el mapa, con +Z al sur: producto vectorial negativo. `Outline`, `Anticlockwise`, `DoubleArea`, `Chord.At`, `Chord.Turn`, `SingleRingOf` y los comentarios previos de `Chord` y `BevelTo` llaman así a lo contrario: el anillo del test de la L va en horario en el mapa. El dibujo sale bien porque Presentation usa el signo positivo. Corregir todos a la vez y decir qué signo es. De paso: la línea 35 mide 135 caracteres, y la ficha dice «Producción: 4» y lista 5.

## Deuda solucionable
- **TD-213, parte de `JunctionOverlap`** (EXACTA, S; su disparador es tocar `JunctionLimits.cs`): merece archivo propio y ahora la usa también `StrokeBand`. La ficha solo justifica `BranchAxis`, que ya saca `r691-079b`; esa rama no toca `JunctionLimits.cs`. Moverla en un `refactor(...)` aparte. Sería el sexto archivo de producción: según «Antes de integrar» 3, va como arreglo en la rama.
- **`SingleRingOf`** pasa de 30 líneas (lo admite la ficha): sacar el paso de un quiebro a su función.

## Queda apuntado (no se puede ahora)
- Piezas solapadas más oscuras (cruces, lazos, quiebros cerrados, fantasma): historia 101. TD-534: historia render 041. TD-214 y TD-244: piden medir, y aquí no se compila.

## Comprobado y conforme
- `Cells` y `Polygons` no cambian: comando, huella y hash iguales. `Outline` solo la llama Presentation.
- En unos 1900 trazos con anillo único del port: siempre simple, triangulado entero y con la misma cobertura que `Polygons`.
- Clases, marcas, avisos y caché, iguales. `CellOutline` retirado sin restos. Test antes que implementación; refactor aparte.
- `comprobar-premisas` y `comprobar-historia`, limpios; `git merge-tree` con `main`, sin conflictos. El verde es el que declara la ficha.
