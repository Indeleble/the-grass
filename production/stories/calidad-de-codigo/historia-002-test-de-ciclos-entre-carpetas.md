# Historia 002: Un test prohíbe ciclos nuevos entre carpetas

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-A1)
> **Estado**: Hecha (2027-01-02)
> **Capa**: Base
> **Tipo**: Lógica (solo tests)
> **Estimación**: M
> **Rama**: sesion/r1362-calidad-002
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: medida 3 del usuario (2027-01-01). 21 carpetas de `src/Simulation` se usan en círculo y nada impide que el círculo crezca.
**Qué hace**: un test calcula qué carpeta usa a cuál, busca los círculos y los compara con una lista de cruces aceptados que solo puede encoger.
**Especificación**: N/A (calidad interna) · **ADR**: ADR-0011 y ADR-0016 (aprobados) · **Ensamblado**: Simulation.Tests · **APIs de Godot**: ninguna

## Criterios de aceptación
- [x] CA-H002-1: la carpeta de un tipo es la de su archivo, no la de su `namespace` (`GameStatus/` declara `Session`). Dos niveles donde los hay: `World/Terrain`, `Settlers/Needs`. — `Folder_IsThatOfTheFileUpToTwoLevels, Folder_OfAType_IsNotItsNamespace`
- [x] CA-H002-2: se cuenta el uso real de tipos, también sin `using` (nombres parciales como `Saving.SaveMode`), y no los que solo salen en comentarios. — `Use_OfATypeWithoutUsing_IsCounted, Use_ThatDoesNotNameTheType_IsCounted, Use_OfAnExtensionMethod_IsCounted, Use_InACommentOrAText_IsNotCounted, Sources_AreBoundWithoutErrors`
- [x] CA-H002-3: un cruce nuevo dentro de un círculo hace fallar el test, que nombra las dos carpetas y los archivos. — `NewUse_InsideACircle_FailsNamingFoldersAndFiles, Use_InOneDirectionOnly_IsNoCrossing`
- [x] CA-H002-4: `folder-cycles-baseline.txt` tiene una línea por cruce del círculo con su número de archivos. Más archivos que los apuntados falla; un cruce apuntado que ya no está en ningún círculo también falla y se borra. — `Baseline_*`
- [x] CA-H002-5: cubre también las carpetas de `src/Presentation` y de `src/Game`, cada ensamblado por separado. — `Folders_MakeNoCircleBeyondTheBaseline`
- [x] CA-H002-6: la búsqueda de círculos se prueba con grafos de ejemplo: sin círculo, de dos, de tres y dos círculos separados. — `Cycles_AreTheFoldersThatReachEachOther`

## Archivos
Contados sobre el código (2027-01-01), **0 de producción**. De test:
- tests/Simulation.Tests/Architecture/FolderCyclesTests.cs (nuevo)
- tests/Simulation.Tests/Architecture/FolderGraph.cs (nuevo)
- tests/Simulation.Tests/Architecture/folder-cycles-baseline.txt (nuevo)
- tests/Simulation.Tests/Architecture/BaselineLines.cs (nuevo; lectura de líneas común con la lista de tamaños)
- tests/Simulation.Tests/Architecture/CodeSizeScanner.cs (usa `BaselineLines`)

## Fuera de alcance
Deshacer los círculos (023 a 036, 049 y 050). Ordenar las carpetas por capas según `capas.md`: un cruce en un solo sentido no lo para este test.

## Dependencias
Depende de: 001 (trae Roslyn a los tests).
Desbloquea: 023 a 036, que borran líneas de la lista.

## Evidencias
**Exigido**: test, con fallo inicial por aserción.
**Fallo inicial**: `dotnet test tests/Simulation.Tests -m:1 --filter "FullyQualifiedName~FolderCyclesTests"`, con `FolderGraph` solo en firmas:
```
NewUse_InsideACircle_FailsNamingFoldersAndFiles [FAIL]  Assert.Equal() Failure: Values differ
Use_OfATypeWithoutUsing_IsCounted(...) [FAIL]  Assert.Contains() Failure: Item not found in collection
Folder_IsThatOfTheFileUpToTwoLevels(...) [FAIL]  Assert.Equal() Failure: Strings differ
Baseline_UseThatIsNoLongerInACircle_FailsAskingToDeleteTheLine [FAIL]  Assert.Single() Failure: The collection was empty
Cycles_AreTheFoldersThatReachEachOther(...) [FAIL]
```
**Verde final**: `dotnet test TheGrass.sln -m:1 --filter "Category!=Slow"`: 4226 + 12774 pasan, 0 fallan (1 omitido). `dotnet test tests/Simulation.Tests -c Release --filter "Category=Slow&FullyQualifiedName~Architecture"`: 6 pasan. Lista inicial: 136 líneas (Simulation 127, Presentation 5, Game 4). `dotnet format --include tests/Simulation.Tests/Architecture/` sin cambios; en toda la solución avisa de `Roads/FootbridgeAccessTests.Hillside.cs:146`, que esta rama no toca.

**Arreglos de la revisión** (`previa-r1362-calidad-002`, 4 hallazgos). Fallo inicial, 9 casos por aserción:
```
Use_ThatDoesNotNameTheType_IsCounted(...) [FAIL] (6)  Assert.Contains() Failure: Item not found in collection
MoreUse_SaysWhatToDoWhenAFileChangedFolder(...) [FAIL] (2)  Assert.Contains() Failure: Sub-string not found
UseThatClosesACircle_SaysThatTheOldOnesStay [FAIL]  Assert.All() Failure: 2 out of 2 items in the collection did not pass.
```
Verde: rápidas de la solución, 4226 + 12786 pasan, 0 fallan (1 omitido); `Architecture` en Release con las lentas, 620 pasan. La lista pasa a 137 líneas (Simulation 128): entra `Publication -> Resources` y suben 15 cifras por medir mejor, sin cambios en `src/`.

## Decisiones propias
- [PREGUNTA: aplicada la recomendada] Un cruce con menos archivos que los apuntados también falla y da la línea nueva, como en la lista de tamaños (001).
- Un `var` cuenta como uso del tipo inferido, con sus elementos y argumentos.
- Usar un miembro cuenta como uso del tipo que lo declara, y `new()` como uso del tipo creado. Límite: no cuentan los tipos que solo pasan por una expresión (`a.M(b.C)` no usa el tipo de `C`), ni los indexadores, operadores y conversiones, que no escriben nombre.
- Los archivos de la raíz de un ensamblado forman la carpeta `(root)`; más de dos niveles se agrupan en el segundo.
- Un tipo parcial repartido en varias carpetas cuenta para todas, también si se usa desde una de ellas (`Use_OfAPartialTypeInSeveralFolders_CountsTheOthersEvenFromOneOfThem`, que fija lo que ya hacía).
- `Sources_AreBoundWithoutErrors` es `Slow` (unos 29 s); ignora CS8795 (cuerpos que escribe un generador).
- `Game` se enlaza sin las referencias de Godot y sin comprobar errores: los nombres de sus tipos se resuelven igual. Límite: se perdería una extensión sobre un objeto de Godot, un miembro al que se llega por él o un `var` que venga de él; está escrito en `FolderCyclesTests`.

## Revisión de código
Autorrevisión de la sesión, commit `757cd3e96`: sin código de producción, Godot ni datos; test antes que implementación; métodos y clases dentro de los límites. Sin defectos abiertos conocidos. Revisión independiente `previa-r1362-calidad-002` (commit `e3c24dabd`): CON DEFECTOS, 2 medios y 2 menores; los cuatro arreglados en la rama, falta el repaso.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2027-01-02 (cierre en lote) · **Evidencias**: 2027-01-02-bateria-b.md (commit 31b8430a8), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Aceptado por el usuario (2027-01-02): tareas internas, no visibles
