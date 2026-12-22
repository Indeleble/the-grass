# Revisión previa: sesion/r587-046b (historia 046b, el fantasma en el valle)

> **Revisor**: sesión r590-previa-046b (solo lectura, Opus) · **Fecha**: 2026-12-22 · **Repaso**: `67f68e1e..7de43376`, 2026-12-22
> **Diff**: `main...sesion/r587-046b` (4 commits, `2110c555..e59a0e38`); 5 archivos de producción (3 Presentation, 2 Game) y 3 de test.

## Filtro sin modelo
- `tools/comprobar-premisas.ps1`: sin hallazgos.
- `tools/comprobar-deuda.ps1 -Rama sesion/r587-046b`: la rama no toca archivos ni carpetas con deuda abierta.
- Batería: el último registro (`production/informes/baterias/2026-12-19-bateria-b.md`) es anterior a este código; vale la rápida de la sesión (Presentation 2212/2212, Simulation 9015/9015). No he ejecutado dotnet.

## Lo comprobado sin hallazgo
- **TDD**: `test(...)` (`2110c555`) antes que las dos `feat(...)`. Los rojos son de aserción salvo los 4 de `ChangingPiecesTests`, que dan `NotImplementedException` en un esbozo que compila. Ese esbozo se acepta: el método no tiene ningún valor útil que devolver y los 4 pasan a verde por su comportamiento. CA-5 falla por la aserción en los dos lados (29,5 y −30,5).
- **Test corregido tras el rojo** (`…ReservesNoMemory`): el arreglo lee `Ghost` antes de empezar a medir, como el juego en cada fotograma, y la ventana medida sigue incluyendo `Frame` y `Ghost`. No debilita el test, lo acerca a lo que pasa en el juego: antes medía el clasificado inicial, no un fotograma quieto. Sigue comprobando que solo hay un corte.
- **CA-1 y `Follow(null)` fuera de Trazar**: `RoadToolNode._Process` llama siempre a `ShowMagnet` y de ahí a `Frame`. Fuera de Roads/Draw, `inputs.Cursor` vale null, así que `Resolved` es null, se llama a `Follow(null)` y `Cut` queda en null. Lo prueban los dos casos de `Frame_OutOfDrawing_LeavesNoGhost`. El corte del fantasma es síncrono dentro de `Follow`, y por eso el anuncio lee el fantasma del mismo fotograma; si es de otro punto, `FittedPlan.Of` lo descarta (comprueba `points[^1] == point`).
- **Fotograma con el cursor quieto**: `Frame` compara un `record struct` y vuelve, `Ghost` está en caché y el nodo compara referencias. `[.. marks, ghost.Mark]` solo se crea cuando hay cambio. El test mide 0 B.
- **Godot**: los materiales son campos de vida igual a la del nodo, hay un solo `ImmediateMesh` con `ClearSurfaces` y dos mallas desplazadas al origen común (`shift`). El caso de las dos vacías no rompe nada. `GD.PushWarning` avisa una vez por cada fallo distinto.
- **CA-5 contra el evaluador**: el anuncio llama a `rules.Limits.CheckAngles` (la misma función de la simulación) con ramas de `AxisBranch.Of` y `StopsOf` sobre el trazo ajustado del ensamblador. Es como lee el evaluador una unión, y el umbral sale de los datos de prueba (±0,5° de 30°).
- **CA-2 (lógica)**: `ChangingPieces.Split` comparte vértices y borde, y una pieza con clase no se tapa. Lo cubren sus 4 tests.

## Hallazgos

### M1 (medio): `FittedPlan.AlongTheClosest` lee las ramas de otro trazo en una T sobre el trazo en curso
`src/Presentation/Tools/MagnetAnnouncement.cs:379-395` y `:375`. El imán da `PlanSpan` también sobre los tramos del trazo en curso, con `Stroke = null` (`RoadMagnet.cs:209,264`). Si ese trazo no tiene anclas intermedias, el ensamblador lo deja en una sola sección: la del clic (`RoadPlanAssembler.cs:85-101`). Esa sección no está en `placed`. `AlongTheClosest` busca entonces la sección más cercana entre las demás, sin distancia máxima (`int.MaxValue`) y sin mirar `result.Stroke`, y devuelve siempre 2 ramas. La única guarda es que haya el mismo número de ramas (2 == 2), así que las ramas del sitio se cambian por las de otra calle.
**Escenario**: un plano con un trazo terminado A a 40 m. El trazo en curso B tiene los puntos (0,0), (20,0) y (20,20), y el cursor engancha el tramo (0,0)-(20,0) de B para cerrar una T sobre sí mismo. `CheckAngles` recibe las dos mitades de A, con su origen en el pie sobre B, junto a la rama nueva. El anuncio dice «no se puede unir» o «T» según el ángulo con A, no con B. Antes de esta rama se leía bien sobre el trazo dibujado. Con un trazo terminado puede pasar lo mismo si otra sección queda más cerca que la propia: el pie junto a un quiebro redondeado, cerca de una unión del plano.
**Arreglo propuesto**: tomar solo las secciones de `result.Stroke`. Si `Stroke` es null (el trazo en curso), tomar la parte de la sección del clic que contiene el pie, o volver a `drawn`. Además, poner una tolerancia de distancia en lugar de `int.MaxValue`. Va con un test en rojo: una T sobre el trazo en curso con un trazo terminado cerca, cuyo anuncio sea el mismo que sin él.

### m1 (menor, pasa a deuda): el muestreo del eje está duplicado
`MagnetAnnouncement.cs:452-467` (`SpanCrosses.AxisOf(Stroke)`) es una copia línea por línea de `RoadPlanTopology.SampleAxis` (`src/Simulation/Roads/RoadPlanTopology.cs:65-78`, `internal`). Si una de las dos cambia (otro muestreo de ADR-0016 D3), el anuncio deja de coincidir con el evaluador sin que falle ningún test. Hacerla pública sería el 6.º archivo, así que no bloquea esta rama. **Destino**: que la principal anote una deuda EXACTA en `MagnetAnnouncement.cs` y `RoadPlanTopology.cs`, que se dispare con la próxima historia que toque cualquiera de los dos. Mejor aún, si el arreglo de M1 cabe, añadir un test que compare los dos muestreos sobre un trazo con arcos.

### m2 (menor, no es defecto de la rama): colores y alfa del fantasma en el código
`src/Game/Tools/PlanDrawing.cs:34,49` (`GhostBorderAlpha = 0.35f`, `ChangingColour`, rayas de `PatternOf`). Siguen lo que ya hay: todos los colores, sombras y patrones del dibujo del plano (`AdjustedColour`, `NotBuildableColour`, `BorderShade`, `PatternShade`…) están en el código desde la 038/059, ninguno en `data/`. Son lo mismo que TD-519 (`PivotMarker.cs`): presentación en greybox a la espera de la historia de colores de la interfaz. Sí incumplen la letra de «sin números de diseño en el código», pero no más que el resto del archivo, y la decisión va marcada con `[PREGUNTA]`. **Destino**: que la principal amplíe TD-519, o anote otra deuda, con `src/Game/Tools/PlanDrawing.cs` y el mismo disparador. Moverlos ahora solos dejaría el archivo a medias.

### m3 (menor, descartado): `MagnetAnnouncement.cs` tiene 395 líneas y 5 clases
Ninguna clase pasa de unas 300 líneas y todas son del mismo anuncio. **Motivo**: está dentro de los umbrales de `.claude/rules/codigo.md`. Se recomienda sacar `FittedPlan` a su propio archivo cuando se arregle M1, si el arreglo cabe en el presupuesto; si no, en la próxima historia que lo toque.

## Pendiente que no es hallazgo
CA-H046b-3 (medida) y CA-H046b-4 (captura), y la parte visual de CA-2: los anota la ficha. El coste por encima del presupuesto lo aceptó el usuario el 2026-12-22 (076).

## Repaso de los arreglos (2026-12-22, `67f68e1e..7de43376`)
- **M1, cerrado.** El test `…StrokeInProgress_WithAFinishedStrokeNearby…` (`67f68e1e`) va antes que el arreglo y su rojo es de aserción (`Expected TJunction, Actual CannotJoin`). Reproduce el escenario del hallazgo con un trazo terminado a 60 m. `FittedPlan.AlongTheClosest` (`src/Presentation/Tools/FittedPlan.cs:63-83`) cumple el arreglo propuesto: con `Stroke` null no busca y vuelve a `drawn`; con un trazo, solo toma las secciones cuyos dos extremos son puntos de ese trazo (`IsASideOf`, `:113-114`), y como mucho a media anchura del eje ajustado (`ClosestPointOnAxis`, cuyo máximo es inclusivo). Si el pie queda a más de media anchura del arco, junto a un quiebro muy redondeado, vuelve al sitio dibujado: es lo que había antes de la rama y es seguro. Con dos trazos que compartan los dos extremos, la tolerancia sigue eligiendo el más cercano. Nada que objetar.
- **m1, cerrado.** `RoadPlanTopology.SampleAxis` pasa a público (`RoadPlanTopology.cs:65`) con la guarda de null. El cuerpo es el mismo que el de la copia borrada, así que el anuncio no cambia. La clase ya era `public`: entra en la lista de `ArchitectureTests` como `AxisBranch`, y lo que le queda público (`Resolve`, `SampleAxis`) son funciones puras de un plano. El test que comparaba los dos muestreos ya no hace falta, porque solo hay uno.
- **m3, cerrado.** `FittedPlan` está en su propio archivo; se ha movido sin cambios aparte de los de M1 y m1.
- **m2, descartado.** El motivo está en el hallazgo (TD-519); la principal amplía la deuda con `src/Game/Tools/PlanDrawing.cs`.
- Hay 7 archivos de producción, uno por encima del tope de 6. El usuario lo sabe por el prompt del repaso y no lo cuento como hallazgo de código. Los arreglos van en commits `fix` y `refactor` separados, y las evidencias de la ficha coinciden con el diff.

Veredicto: APROBADA
Hallazgos abiertos: 0
