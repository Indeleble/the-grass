# Historia 101b: El relleno del plano sigue el relieve también por dentro

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-27)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-27 (r976)

## Contexto
**Origen**: H1 de la revisión previa de la 101 (`production/informes/revisiones/previa-r976-101.md`): donde el terreno es convexo, el suelo tapa trozos del relleno, porque `PlanPieceMesh` solo partía los lados del contorno y los triángulos cruzaban la banda entera. Es el m6 de `previa-r464-caminos-040.md`.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), «Plano sobre el terreno».
**Requisitos**: TR-trazado-007.
**ADR**: ADR-0017 (aprobado), D9.
**Ensamblados**: Presentation.

## Criterios de aceptación
- [ ] Ningún lado de un triángulo de la malla del plano es mayor que el paso de partición (más el redondeo al milímetro). En una pieza de más de unos 2 000 m² el paso interior crece con el área; el del contorno no.
- [ ] La malla sigue sin solapes ni vértices colgados, también entre piezas vecinas, y el borde no cambia.
- [ ] Una pieza grande (100 × 100 m o 300 × 300 m) no pasa de unos 10 000 triángulos más los de su contorno (H2), y se calcula en el hilo de la vista previa en menos de 100 ms.
- [ ] El refinado de una pieza tiene tope de puntos nuevos y se puede cancelar a medias (H4).
- [x] Captura `03` de la 101 repetida (la revisa el usuario): el relleno llega entero junto a la orilla.

## Archivos
- src/Presentation/Tools/PlanPieceMesh.cs
- src/Presentation/Tools/PlanRefinement.cs (nuevo)
- src/Game/Tools/RoadEditMarksDrawing.cs (H3)

## Fuera de alcance
La altura a la que flota el plano (`PlanDrawing`).

## Dependencias
Depende de: 101.

## Qué cambia en el hash, la huella y el soak
Nada: solo dibujo.

## Evidencias

**Fallo inicial** (r976): `NoSideOfATriangle_IsLongerThanACell("square")`: `Side (...) is longer than a cell`. `APieceThatIsNotSimple_IsLeftAsItsEars` y `ARingThatIsNotSimple_GivesAFailure_WithoutTheCache`: `OutOfMemoryException` (con `DOTNET_GCHeapHardLimit`; sin límite, el proceso de tests llegó a 78 GB).

**Verde final** (r976, `c3169cc91`): build sin warnings, `dotnet format --verify-no-changes` limpio, rápidas 3101 + 10804 superadas, 0 fallos, 1 omitida. Lentas de `Tools` en Release en verde.

**Coste** (Release, hilo de la vista previa): clic de 600 m, 48 ms (objetivo 100); clic sobre el plano de 600 m, 17 ms (medidas de antes de los arreglos). El área de 100 × 100 m, que daba 111 ms y 47 806 triángulos, queda bajo el objetivo (`ALargeAreaOf100M_IsMeshedInTheWorker_WithinItsObjective`). `PlanMeshCache` guarda el refinado de cada pieza. No está medida la subida en el fotograma.

**Arreglos H2-H4** (r976, `previa-r976-101.md`). Fallo inicial: tope, `Assert.False() Failure` (`PastItsCap`) y `No exception was thrown` (`ACancelledRefinement`); con un contorno de lados largos, `OutOfMemoryException` (no terminaba nunca). Áreas: `Range: (2500 - 10400) Actual: 47806`, `111,11 ms ... over 100 ms` y `TheSamePieces_AreNotRefinedAgain`: `Expected: 5 Actual: 0`. H3 es dibujo puro en `src/Game`, sin test. Verde final (`3053e3102`): build sin warnings, formato limpio, rápidas 3106 + 10804 (0 fallos, 1 omitida), lentas de `Tools` en Release 5 de 5.

**Captura**: `production/informes/evidencias/herramientas-de-trazado-101/03-despues-zanjas.png`. Captura `03` aceptada por el usuario el 2026-12-27. No se repite: sus piezas son mucho menores de 2 000 m², y su malla no cambia con los arreglos.

## Revisión de código
Pendiente de la revisión previa independiente.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-27 (cierre en lote) · **Evidencias**: 2026-12-27-bateria-e.md (commit 56c23eaf5), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: el usuario acepta las capturas de 085, 096, 097, 101, 101b, 149, 149b, 152 (con Terreno abriendose en Excavar) y 089b, y aprueba cerrar el lote de 20 (2026-12-27)
