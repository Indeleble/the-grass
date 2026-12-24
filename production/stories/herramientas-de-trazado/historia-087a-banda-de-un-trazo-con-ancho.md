# Historia 087a: La banda de un trazo con ancho: sus celdas

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: Hecha (2026-12-24)
> **Capa**: Base (geometría compartida)
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r701-trazado-087a
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-23 (r701: implementada; falta revisión independiente)

## Contexto
**Origen**: decisión del usuario del 2026-12-23 (la zanja se traza como un camino). Lo que de verdad se reutiliza de los caminos para pasar de «polilínea con ancho» a celdas es `RoadPlanSurface` (`src/Simulation/Roads/RoadPlanSurface.cs:45-58` y `:90-110`): un rectángulo por cuerda del eje, unido con las celdas que cruza el eje (`PathFootprint.Cells`, ADR-0016 D4), para que una banda más estrecha que la celda no tenga huecos. Está escrito como privado de caminos; esta historia lo saca a `Geometry` para que la zanja (087) y el muro libre (088d) lo usen (su dibujo, 088b3, dibuja las celdas de `Cells`) sin depender de `Roads`.
Diferencia con un camino: los quiebros de un camino se redondean con su radio mínimo (historia 039) y los rectángulos ya se tocan; los de la zanja son vivos en H3 (ver «Fuera de alcance»), y entre dos rectángulos queda una cuña abierta en el lado exterior del quiebro. La banda de la zanja la cierra con un triángulo (unión «biselada»).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 18 (modo lineal: polilínea con ancho) y 19 (el ancho del trazo es el del fondo); «Requisitos visuales» (lo que se dibuja es lo que se excava, D37).
**Pruebas**: ninguno propio; sostiene CA-59c (087) y CA-56c (088c).
`[PREGUNTA: aplicada la recomendada (H1 de la previa r684): el ancho de la zanja es múltiplo de la celda (mínimo y paso de 2 m, ver 088a), así que lo elegido es lo que se cava, y se dibujan las celdas efectivas y no la banda de ancho exacto. Confirmado por el usuario el 2026-12-23 y propagado a la especificación (ancho_trazo_min_m 1 → 2 m): ver `production/informes/cambios-de-diseno/2026-12-23-ancho-minimo-zanja.md`]`
**Requisitos**: TR-trazado-010.
**ADR**: ADR-0016 (aprobado), D2 (milímetros enteros), D4 (celdas de un trazo) y D5 (resolución a celdas).
**Ensamblado**: Simulation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `7ce90638`)
- `RoadPlanSurface.Rectangles(axis, halfMm)` (privado, `RoadPlanSurface.cs:91-110`), `CellsOf(runs, shape)` (`:71-78`) y `PathFootprint.Cells(polygons, axes, cellsX, cellsZ)` (`src/Simulation/Geometry/PathFootprint.cs:18`).
- La celda mide 2 m (`GridResolve.CellSizeMm = 2000`).

## Criterios de aceptación
- [x] Refactor (commit `refactor(...)` aparte, sin test nuevo): `StrokeBand.Rectangles(axis, widthMm)` en `src/Simulation/Geometry/StrokeBand.cs` es el código que hoy es privado de `RoadPlanSurface`, que pasa a llamarlo; todos los tests de caminos siguen en verde sin cambiarlos.
- [x] (`Polygons_AtABend_CloseTheOuterSideWithATriangle`, `Cells_AtABend_IncludeTheOuterCornerCell…`) `StrokeBand.Polygons(axis, widthMm)` da los rectángulos y, en cada quiebro, el triángulo que cierra el lado exterior (vértice del eje y las dos esquinas exteriores de los rectángulos). Test antes que la implementación (aserción que falla: en una L de 10 + 10 m y 4 m de ancho, la celda de la esquina exterior está en `StrokeBand.Cells`).
- [x] (`Cells_OfAStraightStroke…`, `Cells_AreInAscendingOrderWithoutRepeats`, `Cells_OutsideTheMap_AreCutOff`; ver la corrección de «dos o tres» en Evidencias: con la media celda de 2 m una recta de 4 m da siempre dos filas) `StrokeBand.Cells(axis, widthMm, shape)` = `PathFootprint.Cells(Polygons, [axis])`, en orden ascendente y sin repetidas: una recta de 2 m de ancho sobre celdas de 2 m tiene una o dos filas de celdas según el desfase del eje, sin huecos (un test por desfase); una de 4 m, dos o tres; lo que cae fuera del mapa se recorta. **Estas celdas son lo que se excava y lo que se dibuja** (088b3): la banda de ancho exacto no se dibuja.
- [x] (`Cells_OfADegenerateAxis_AreNone`, `AWidthThatIsNotPositive_Throws`) Eje degenerado: un eje con menos de dos puntos distintos da sin celdas, sin excepción; un ancho ≤ 0 lanza `ArgumentOutOfRangeException`.

## Archivos
Producción: 2 (≤ 5).
- src/Simulation/Geometry/StrokeBand.cs (nuevo)
- src/Simulation/Roads/RoadPlanSurface.cs (refactor: usa `StrokeBand.Rectangles`)
Tests: `tests/Simulation.Tests/Geometry/StrokeBandTests.cs` (nuevo).

## Fuera de alcance
- Quiebros redondeados y curvas en la zanja (como los caminos: radio mínimo, modo curva): `[PREGUNTA: aplicada la recomendada: quiebros vivos con bisel en H3; las curvas de la zanja, después, con su radio en datos]`. Fila pendiente propuesta en la épica (ver informe r683).
- Uniones de una zanja con otra o con una acequia.

## Deuda
- `comprobar-deuda.ps1`: ninguna EXACTA. CARPETA de `Geometry/`: TD-142 (el lado de la celda compartido; `StrokeBand` usa `GridResolve.CellSizeMm`, no añade otro), TD-182 y TD-183 (de otros archivos; sus disparadores no se cumplen aquí). CARPETA de `Roads/`: TD-467, TD-481, TD-494, TD-530 (no tocan `RoadPlanSurface`).

## Qué cambia en el hash, la huella y el soak
Nada: el refactor no cambia ninguna celda de los caminos y lo nuevo no lo usa la simulación todavía. Sin soak.

## Dependencias
- Depende de: nada.
- Desbloquea: 087, 088b3, 088d.
- En paralelo con: 086, 088a y 088b0.
- Alcance recortado tras la previa r684: el contorno con test de polígono simple (`Outline`) sale de esta ficha; el contorno de las celdas lo calcula 088b3. En serie con cualquier historia que toque `RoadPlanSurface.cs`.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial**: `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~StrokeBandTests"` sobre las firmas de `StrokeBand.Polygons` y `Cells` con `throw new NotImplementedException()` (commit `test(...)`). Fallan los 11 casos con `System.NotImplementedException : The method or operation is not implemented.` (p. ej. `Cells_AtABend_IncludeTheOuterCornerCellThatTheRectanglesLeaveOut`, `Polygons_AtABend_CloseTheOuterSideWithATriangle`); el último, `AWidthThatIsNotPositive_Throws`, falla con `Actual: typeof(System.NotImplementedException)` en vez de `ArgumentOutOfRangeException`.
**Refactor previo** (commit `refactor(...)`, sin test nuevo): `dotnet test --filter FullyQualifiedName~Roads`: 892 pasan, 0 fallan, sin cambiar ningún test de caminos.
**Verde final**: `StrokeBandTests` 11 de 11. Batería rápida (`dotnet test TheGrass.sln --filter "Category!=Slow"`): Simulation.Tests 9188 pasan (1 omitido previo), Presentation.Tests 2297 pasan, 0 fallan; build sin warnings; `dotnet format --verify-no-changes` limpio; `comprobar-premisas.ps1` sin hallazgos. Deuda: solo CARPETA (sin disparador cumplido).
**Corrección de los tests tras el primer verde**: mis expectativas de filas del criterio 3 estaban mal. Con celdas de 2 m, una recta de 4 m da siempre 2 filas, no «dos o tres»: el borde del rectángulo es abierto por un lado y la fila del eje ya está dentro de la banda. Con 2 m da 1 o 2 según el desfase. Los tests fijan esos valores y comprueban que cada fila es contigua (sin huecos).

## Revisión de código
Autorrevisión de la sesión (sin subagentes): `comprobar-premisas.ps1` sin hallazgos; sin Godot, sin azar ni tiempo; geometría en enteros (`Exact`); sin valores de diseño en el código. Sin sugerencias pendientes. Decisiones propias: el bisel se omite si las dos cuerdas son paralelas (los rectángulos ya se tocan); las cuerdas de longitud cero se saltan antes de buscar quiebros; `StrokeBand.Cells` devuelve `CellIndex[]` ascendente. La revisión independiente previa a integrar queda para la principal.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A: sin cambio de celdas ni de hash)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-24 (cierre en lote) · **Evidencias**: 2026-12-24-bateria.md (commit 61e283c5), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: usuario, 2026-12-24: cierra las de logica y datos con las decisiones de las sesiones tal como estan; acepta cerrar con hallazgos abiertos de la epica que no afectan a estas historias
