# Historia 002: Un test prohíbe ciclos nuevos entre carpetas

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-A1)
> **Estado**: En curso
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
- [ ] CA-H002-1: la carpeta de un tipo es la de su archivo, no la de su `namespace` (`GameStatus/` declara `Session`). Dos niveles donde los hay: `World/Terrain`, `Settlers/Needs`.
- [ ] CA-H002-2: se cuenta el uso real de tipos, también sin `using` (nombres parciales como `Saving.SaveMode`), y no los que solo salen en comentarios.
- [ ] CA-H002-3: un cruce nuevo dentro de un círculo hace fallar el test, que nombra las dos carpetas y los archivos.
- [ ] CA-H002-4: `folder-cycles-baseline.txt` tiene una línea por cruce del círculo con su número de archivos. Más archivos que los apuntados falla; un cruce apuntado que ya no está en ningún círculo también falla y se borra.
- [ ] CA-H002-5: cubre también las carpetas de `src/Presentation` y de `src/Game`, cada ensamblado por separado.
- [ ] CA-H002-6: la búsqueda de círculos se prueba con grafos de ejemplo: sin círculo, de dos, de tres y dos círculos separados.

## Archivos
Contados sobre el código (2027-01-01), **0 de producción**. De test:
- tests/Simulation.Tests/Architecture/FolderCyclesTests.cs (nuevo)
- tests/Simulation.Tests/Architecture/FolderGraph.cs (nuevo)
- tests/Simulation.Tests/Architecture/folder-cycles-baseline.txt (nuevo)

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
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
