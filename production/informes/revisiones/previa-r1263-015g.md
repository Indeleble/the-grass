# Revisión previa de `sesion/r1263-015g` (obras hidráulicas 015g, el fondo lo decide el terreno)

Fecha: 2026-12-31 · Sesión: r1267-revision-015g (independiente, solo lectura, Opus) · Rango: `main...e9a74a3df` (6 commits)

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

(Repaso de r1270-repaso-015g sobre `1b0c49103`, al final. La primera ronda, sobre `e9a74a3df`, dio «con defectos» con 3 hallazgos menores; lo que sigue es su texto.)

**La regla está bien hecha y en el juego funciona.** Los tres hallazgos son menores y caben en una ronda corta: una línea de código con su test, otro test y un comentario. No vale la vía corta, porque el primero toca lógica de `src/Simulation`.

## Hallazgos

### m1 · menor · la punta alta de un trazo que cruza un hueco no ve una boca pedida por quien llama
- **Dónde:** `src/Simulation/Preview/DitchPlanEvaluator.cs:130-131` (`HighEndOf`).
- **Causa:** solo mira las bocas que salen del corte (`first.OpensAtStart`, `last.OpensAtEnd`). `StretchOf` (`:159-160`) conserva además las que ya trae el perfil, y en ellas la acequia corre por la orilla. `HighEndOf` toma ahí la celda baja.
- **Escenario** (reproducido): celda 0 a 9,10 m con boca pedida, orilla a 10,00, hueco en la celda 4, punta este a 9,80 y toma 0,3. La punta alta es la oeste (orilla a 10,00), pero la toma va a la acequia este. Incumple «en una boca, con el de la orilla».
- **Hoy no ocurre en partida:** `DitchPlanController` manda siempre las dos bocas a falso.
- **Arreglo:** contar también `trace.Profile.OpensAtStart` si el corte empieza en la cara 0, y lo mismo al final. Test antes, con ese escenario en los dos sentidos.

### m2 · menor · ningún test cubre que en un empate pierda el sentido que no se puede construir
- **Dónde:** `src/Simulation/Preview/DitchDirection.cs:56-57` (`CostOf`), decisión propia 3 de la ficha.
- **Comprobado:** al quitar esa condición, los 103 tests de `DitchPlanEvaluatorTests` siguen en verde.
- **Por qué importa:** un sentido rechazado por hondo tiene `Excavated` 0, así que ganaría el empate y dejaría en rojo una acequia que sí se puede hacer.
- **Arreglo:** un test con las puntas iguales, una hondonada junto a una y una loma en medio, que solo pase del tope viniendo desde la hondonada; en los dos sentidos.

### m3 · menor · un comentario sigue hablando de la primera cara
- **Dónde:** `src/Simulation/Preview/DitchPlanEvaluator.cs:15`, `IntakeDepthUnits` de `DitchTrace`: «the bed of the first face».
- `DitchTrace` es el trazo como se dibujó; la toma es ahora la de la cara del lado alto. La rama ya corrigió los otros dos (`DitchOptions`, `PlanStroke`).

## Tests anteriores que cambió la sesión: ninguno esconde un defecto

| Test | Cambio | Juicio |
|---|---|---|
| `Confirm_SendsOneCommand…` | Renombrado; un trazo cuesta arriba | Lo pide la ficha |
| `AReopenedStroke_IsSentAsItIsSeen` | Reabrir por el arranque ya no invierte | Correcto: es llano y gana la celda de menor índice |
| `TooDeep` | Loma en medio, no un escalón | Correcto: con el escalón, desde el lado alto ya se puede hacer |
| `ARaisedIntake_SavesATrace…` | Subida entre dos puntas iguales | Correcto: conserva las cifras de 1,6 y 1,4 m |
| `GivesTheGroundAndTheBed…` | El arranque sube 0,1 m en vez de bajar | Correcto: mismas comprobaciones |
| Barridos de `Cuts`, `Holes` y `Mouths` | Aceptan los dos sentidos | Algo más flojos: `Cuts` ya no mira el orden de las acequias. Lo suple el barrido de abajo |

## Comprobado
- **Barrido propio, no guardado en la rama:** 6.000 trazos (rectas, arcos y varios tramos) sobre terreno irregular, la mitad con río, con y sin toma. 6.453 acequias construibles, 448 trazos partidos y 596 empates de altura. A→B da lo mismo que B→A en trazo, soleras, caras, bocas, toma y motivos. Ninguna empieza por el lado bajo, sube el fondo ni pasa por dentro de un hueco; una sola toma por trazo; el manejador acepta todos los comandos.
- **Dar la vuelta es exacto:** los vértices de los arcos y las celdas del recorrido salen iguales en los dos sentidos (`ArcSampling`, `ChannelWalker`).
- **Presentación:** nadie en `src/Presentation` ni `src/Game` lee las soleras contando desde el arranque dibujado. Un problema lleva la vista a la punta alta de la acequia, no al primer punto dibujado; el trazo señalado es el correcto.
- **Coste en el peor caso** (llano, los dos sentidos; trazo de 72 m, Debug): 0,48 ms, y 0,62 con toma. No preocupa.
- **Manejador, guardado y formato del comando:** sin cambios de comportamiento; `RunGrounds` y `Excavated` solo los lee la vista previa.
- **Pasado aquí:** 857 de simulación (`Preview`, `HydraulicWorks` y arquitectura) y 1.714 de `Presentation.Tests`, `Tools` sin lentas, en verde. `comprobar-antes-de-revisar -SinCompilar`, `comprobar-historia` y `comprobar-deuda`: limpios.
- **No repetido:** la batería rápida completa y SimCli con río; sus cifras son las de la ficha.
- **TDD:** `c5b4c1e65` y `f8a4d6375` (tests) van antes que `b42dcf396`; el refactor va aparte. Fusión con `main` sin conflictos de texto.

## Decisiones propias de la sesión
Las cinco son razonables. La 2 es lo que dice la regla 3. **La 1 (toma en un trazo que cruza un hueco con las puntas iguales) sigue siendo pregunta para el usuario**; recomiendo aceptarla. No bloquea.

## Repaso (r1270-repaso-015g, 2026-12-31, Opus) · `e9a74a3df..1b0c49103` (3 commits)
- **m1, cerrado** (`16e3fdf20`): `HighEndOf` mira las bocas ya resueltas de cada acequia, también las pedidas. Donde el corte abre pero el terreno no baja al hueco, la celda baja y la orilla dan lo mismo: no cambia nada más.
- **m2, cerrado** (`a54a513df`): `Evaluate_EndsAtTheSameHeight_StartsAtTheOneThatCanBeBuilt`, en los dos sentidos.
- **m3, cerrado** (`16e3fdf20`): el comentario habla ya del lado alto.
- **Hallazgos nuevos:** ninguno. El test va antes que el arreglo.
- **Pasado aquí:** 904 de simulación (`Preview`, `HydraulicWorks` y arquitectura, sin lentas) en verde. Al deshacer a la vez los arreglos de m1 y la condición de m2 fallan solo sus 6 casos (4 y 2) de 109. `comprobar-historia` y `comprobar-deuda`: limpios. Fusión con `main` sin conflictos.
- **No repetido:** la batería rápida completa y SimCli con río; sus cifras son las de la ficha.
- **Sigue para el usuario, no bloquea:** la decisión propia 1 (toma en un trazo que cruza un hueco con las puntas iguales).
