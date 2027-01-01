# Revisión previa: r1331-muro-rotulo (herramientas-de-trazado 161)

> Primera pasada: `r1332-revision-161`, hasta `e6dd91988` · Repaso: `r1336-repaso-161`, `e6dd91988...33fe4f353` · Segundo repaso: `r1338-repaso-161`, independiente, `33fe4f353...726a51dee` · 2027-01-01

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0
Commit revisado: ea20f06a4

Repaso corto de la principal (2027-01-01, `726a51dee..ea20f06a4`): la búsqueda de pasarelas recorre por índice con el mismo resultado y sin reservar memoria; test antes (`e9fbcaaf9`). Cerrado el hallazgo menor.

Los dos hallazgos medios y la deuda del repaso anterior están cerrados. Queda uno menor, que introduce este arreglo: se reserva memoria en cada fotograma.

## Filtro
- `comprobar-antes-de-revisar` (`using` sobre `Presentation.Tests`), `comprobar-historia`, `comprobar-tests-aflojados` y formato de lo cambiado: sin avisos. `comprobar-deuda`: solo TD-513 (CARPETA), disparador no cumplido.
- `Presentation.Tests` en `726a51dee`: 4198 rápidas y 5 lentas de `Tools` (Release), todas en verde. Las de `Simulation` no se repiten: la rama no la toca.
- Fallo inicial repetido en `5f5de55fa` (test, anterior al arreglo `879ef685e`): 9 fallan y 178 pasan, como dice la ficha. No se ha abierto el juego.

## Hallazgo abierto
1. **[MENOR] `Hover` reserva memoria en cada fotograma, también con el cursor quieto.** `src/Presentation/Tools/RoadEditInput.cs:200` y `:208-221`.
   - Causa: `AimAt` llama siempre a `DeckOn`, que recorre la red con LINQ y copia el eje de cada pasarela (`ToArray`). Antes de este arreglo solo se miraban los tableros con una cara de muro bajo el cursor. Llega desde `RoadEditNode.Frame`, y `.claude/rules/game.md` prohíbe `new` y LINQ por fotograma. Además, el comentario de `Hover` («it only asks again when what it asks with changes») no vale para esta búsqueda.
   - Medido en Release con 1000 caminos y el cursor quieto: unos 0,5 KB por fotograma sin pasarelas, 6,6 KB con 20 y 31 KB con 100 (a 60 fotogramas por segundo, unos 1,9 MB/s). El tiempo es despreciable: menos de 50 µs. El efecto es basura para el recolector, no lentitud visible.
   - Arreglo, en el mismo archivo: recorrer `Sections` y el `Span` del eje con bucles, sin LINQ ni copias; o guardar el último resultado mientras no cambien la red, el rayo y el alcance. Con un test de que `Hover` repetido con el cursor quieto no reserva por pasarela.

## Cerrados del repaso anterior
- **1, Supr sobre una pasarela visible:** si el tablero está delante del suelo y de la cara, el camino se busca en ese punto del tablero y no se busca muro. Clic, resaltado y Supr usan el mismo punto. Los escenarios A y B son tests, y también el tablero contra el cielo y detrás de un suelo rasante.
- **2, regla 15:** se resalta lo que elegiría el clic, y nada con un muro delante (salida A). `RoadEditInputTests` y `RoadEditReasonTests` vuelven a ser los de `main`.
- **Deuda, `RoadEditSight.cs:65`:** el comentario vuelve a ser cierto, sin tocar el archivo.

## Apuntado, no cuenta como pendiente
- Donde un camino pasa por debajo de una pasarela, el clic elige el camino: es el orden de la regla 15 (pasarela, la última). `RoadEditSelection` no cambia en la rama.
- `RoadEditInput.cs` tiene 343 líneas, sobre las 300 orientativas. Se acepta: partirlo añadiría un séptimo archivo de producción.
- Pendiente del usuario: la captura de la 161 (la ficha ya pide la pasarela vista de lado) y la `[PREGUNTA]` de que el clic pueda elegir un camino tapado por un muro, que ahora no se resalta antes.
- 162 y 162-2 siguen como historias `Lista`. El defecto visto en la captura no se cierra hasta la 162-2.

## Para la principal
Faltan en la épica las filas de la 162 y la 162-2. «Revisión de código» de la 161 sigue en «Pendiente»: rellenarla al aprobar.
