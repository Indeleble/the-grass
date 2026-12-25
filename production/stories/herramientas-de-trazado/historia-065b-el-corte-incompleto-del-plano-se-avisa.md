# Historia 065b: El corte incompleto del plano se avisa

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-25)
> **Rama**: sesion/r523-065b
> **Capa**: Presentación (triangulación y su aviso)
> **Tipo**: Lógica + Visual
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-21 (r523: implementada; captura pendiente). Antes: 2026-12-20 (r507: nace de partir la 065; su CA-H065-2 pasa a CA-H065b-1 y su CA-H065-6 a CA-H065b-2, con el mismo texto)

## Contexto
**Origen**: el mismo que la [065a](historia-065a-las-tiras-que-pasan-junto-a-si-mismas-se-parten.md): captura `caminosmal4` (usuario, 2026-12-20) y diagnóstico `production/informes/diagnosticos/diagnostico-triangulo-sin-relleno-2026-12-20.md` (sesión r492).
- `EarCutter.Cut` (`src/Presentation/Tools/PlanPieceMesh.cs:362-387`) se atasca con un contorno no simple y devuelve los triángulos que salieron, sin error, así que no salta «The plan could not be cut into pieces» (`RoadToolNode.cs:91-99`).
- Ese aviso solo ve el corte en piezas (`PiecesFailure`), no la triangulación, que corre en la lane de `PlanDrawing`.
- La 065a quita la causa que ve el usuario (la tira que pasa junto a sí misma); esta hace que, si otra causa deja un contorno no simple, se diga en vez de callarse.

**Qué hace**: un corte incompleto de la triangulación se informa en vez de callarse.

**Especificación**: `interfaz/herramientas-de-trazado` (aprobada); ADR-0016 D4.

## Criterios de aceptación
- [x] CA-H065b-1 (antes CA-H065-2; `PlanMeshFailureTests`: `ARingThatIsNotSimple_GivesAFailure`, `…_AlsoFromTheCache`, `…_WithoutTheCache` y `ASimpleRing_GivesAllItsTriangles_AndNoFailure`): si `EarCutter.Cut` termina con menos de `n − 2` triángulos para un anillo de `n` vértices (`_left > 3` tras el bucle, `PlanPieceMesh.cs:371-384`), la malla lo dice: `PlanMesh` lleva un campo nuevo `Failure` (texto, nulo si el corte es completo; nombre provisional) y `PlanMeshCache.OfCancellable` lo rellena en vez de devolver la malla parcial callada. **No lanza** (previa r508, S1).
  - Por qué no basta con lanzar: la triangulación no pasa por `PlanMarkModel.CutOf` (que solo envuelve `RoadPlanPieces.Of`, `PlanMarkModel.cs:257-276`), sino por la lane de `PlanDrawing` (`PlanDrawing.cs:49-50`, `:128-133`). Y `PreviewLane.Run` se traga cualquier excepción y devuelve `null` (`ThreadPreviewExecutor.cs:202-214`): `TryCollect` daría falso, `DrawMesh` no se llamaría y quedaría la malla anterior sin aviso.
  - `PlanDrawing.DrawMesh` (`:135`) dibuja la malla parcial y, si `Failure` no es nulo y es distinto del último avisado, da `GD.PushWarning("The plan could not be cut into pieces: …")`, el mismo texto que `RoadToolNode.ReportCutFailure` (`RoadToolNode.cs:95-102`); vuelve a nulo cuando llega una malla sin fallo. Así `RoadToolNode.cs` no cambia.
  - Test en `Presentation.Tests` con un anillo no simple en forma de ocho, de 6 vértices, que la sesión elige: `Failure` no es nulo. El **Fallo inicial** anota la aserción que falla (hoy no hay fallo que leer y salen menos de 4 triángulos).
  - Otro test: un anillo simple de 6 vértices da 4 triángulos y `Failure` nulo (no regresión).
  - El aviso de `PlanDrawing` (Godot) no lleva test xUnit: se comprueba en la revisión leyendo `DrawMesh` y con la captura de CA-H065b-2.
- [x] CA-H065b-2 (**captura revisada por el usuario el 2026-12-21** con `caminosmal5.png`, en `main` con 065a y 065b: el triángulo sale con el relleno entero, sin huecos, y la salida de Godot no da «The plan could not be cut into pieces»; el plano sale rojo por otros motivos, nodos demasiado juntos, que cubre la 069. Criterio original: la sesión r523 no puede tomarla desde el worktree; qué debe mirar: el triángulo de `caminosmal4.png` redibujado con la 065a en `main` sale con relleno entero, sin huecos, y la salida de Godot no da «The plan could not be cut into pieces: …» al trazarlo; antes CA-H065-6; captura, la revisa el usuario o el escenario automático de la 064): el triángulo de `caminosmal4.png` con relleno. Necesita la 065a integrada, que es la que parte la tira.

## Archivos
Producción: 2, recontados contra `main` (r507, y de nuevo tras las previas r508 y r509). Reales (r523): los mismos 2; test nuevo `tests/Presentation.Tests/Tools/PlanMeshFailureTests.cs`.
- src/Presentation/Tools/PlanPieceMesh.cs (`EarCutter.Cut`, `PlanMesh.Failure` y `PlanMeshCache`: informar del corte incompleto)
- src/Game/Tools/PlanDrawing.cs (`DrawMesh`, `:135-149`: avisa del `Failure` una vez por malla; entra por S1 de la previa r508)
- Fuera: `RoadToolNode.cs` (el aviso lo da `PlanDrawing`). Si la sesión ve que hace falta (por ejemplo, para unir los dos avisos o para `PlanStateDump`), cabe: serían 3; se anota el motivo en la ficha.
- Fuera: `PlanMarkModel.cs` (no ve la triangulación; su `ReasonKeys` es de la 065a).

## Fuera de alcance
Partir la tira y la razón nueva del evaluador (065a); fusionar el solape como unión (otra épica); el imán y los cruces con lo construido (042-046).

## Evidencias
**Exigido**: test xUnit antes que la implementación en CA-H065b-1, con **Fallo inicial** (la aserción que falla) y **Verde final**. CA-H065b-2 queda pendiente de captura.

**Fallo inicial** (r523, con la firma `PlanMesh.Failure` siempre nula):
`dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~PlanMeshFailureTests" -m:1`
```
Con error ...PlanMeshFailureTests.ARingThatIsNotSimple_GivesAFailure_WithoutTheCache
   Assert.NotNull() Failure: Value is null
Con error ...PlanMeshFailureTests.ARingThatIsNotSimple_GivesAFailure_AlsoFromTheCache
   Assert.NotNull() Failure: Value is null
Con error ...PlanMeshFailureTests.ARingThatIsNotSimple_GivesAFailure
   Assert.NotNull() Failure: Value is null
Pruebas totales: 4  (ASimpleRing_GivesAllItsTriangles_AndNoFailure pasa: es la de no regresión)
```
Corrección del test (commit aparte, antes de la implementación): el primer ocho (lóbulo horario de 2 vértices) llegaba a `_left == 3`, que la implementación daba por completo; pero sus 3 últimas esquinas giran en sentido horario y ese triángulo se descartaba: salían 3 triángulos de 4, sin aviso (era el defecto M1 de la previa r524, no un corte entero con solapes). Se cambió por un ocho con el lóbulo horario de 4 vértices, que deja 4 esquinas horarias sin oreja (`_left = 4`). Repetido contra el código anterior (implementación apartada): los mismos 3 fallos `Assert.NotNull() Failure: Value is null` (líneas 29, 43 y 49) y 1 correcta.

**Verde final** (commit `6d1995db`):
- `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~PlanMeshFailureTests|…PlanPieceMesh|…PlanMeshCache|…PlanTriangulation|…PlanMarkModel" -m:1`: 80 correctas, 0 con error.
- `dotnet test TheGrass.sln --filter "Category!=Slow"`: Presentation 2032 y Simulation 8917 correctas, 0 con error; lentas de `Presentation.Tests.Tools`: 4 correctas. Build sin warnings (hook) y `dotnet format --verify-no-changes` limpio en los archivos tocados.
- SimCli Release `--seed 1 --days 1`: `hash day=1 time=12:00 total=b8dd4e089ab7259d` (sin cambios).
- `tools/comprobar-premisas.ps1`: sin hallazgos. `tools/comprobar-deuda.ps1` (archivos al empezar y `-Rama` al final): sin deuda abierta.

**Arreglo M1 de la previa r524** (`22d31400` test, `70fc499f` fix):
- Fallo inicial: `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~PlanMeshFailureTests" -m:1`
```
Con error ...ARingThatIsNotSimple_EndingOnAClockwiseTriangle_GivesAFailure(name: "ShortEight")
   Assert.NotNull() Failure: Value is null
Con error ...ARingThatIsNotSimple_EndingOnAClockwiseTriangle_GivesAFailure(name: "BowTie")
   Assert.NotNull() Failure: Value is null
Con error: 2, Superado: 9, Total: 11
```
- No regresión: `ASimpleRing_GivesNoFailure` con L, peine, flecha cóncava, cuadrado con vértices alineados en los lados y triángulo: pasa antes y después.
- Verde final (`70fc499f`): filtro `PlanMesh|PlanPiece|EarCut|PlanDrawing`, 36 correctas; `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Presentation 2039 y Simulation 8917 correctas, 0 con error; SimCli Release `--seed 1 --days 1`: `12:00 total=b8dd4e089ab7259d` (sin cambios).

**Decisiones propias**:
- `PlanEars` (`PlanPieceMesh.cs`, `internal readonly record struct`): las orejas de un anillo y si el corte llegó al final (`_left < 3`, o `_left == 3` con el último triángulo no girado). La caché guarda `PlanEars`, así que un anillo incompleto sigue diciendo su fallo cuando sus orejas salen de la caché (test `…_AlsoFromTheCache`).
- `Failure` lo rellena `PlanMeshBuilder` (lo comparten `PlanPieceMesh.Of` y `PlanMeshCache.OfCancellable`), con el texto del primer anillo que falla: «a piece of N vertices is not a simple polygon and was only partly cut into triangles». `PlanMesh.Failure` es un parámetro opcional al final del registro (nulo por defecto).
- El último triángulo con `_left == 3`: plano (vértices alineados) no cuenta como fallo; girado (`Cross < 0`) sí, porque faltan triángulos (CA-H065b-1: «menos de `n − 2`»). Un polígono simple nunca acaba en un triángulo girado. (Corregido tras la previa r524, M1: antes se daba por completo todo `_left <= 3`.)
- Los anillos no simples de los tests: el ocho de lóbulo horario de 4 vértices (se atasca con `_left = 4`), y la pajarita de 4 vértices y el ocho corto (acaban en un triángulo girado). Un anillo no simple que se corta entero con `n − 2` triángulos solapados sigue sin avisarse: cumple la letra del criterio (no faltan triángulos) y queda fuera de él.

## Revisión de código
Autorrevisión r523 (filtro sin modelo antes: premisas y batería rápida en verde). Falta la revisión independiente previa a la integración.
- `PlanDrawing.DrawMesh` (`src/Game/Tools/PlanDrawing.cs:136`): avisa antes de dibujar; la malla parcial se dibuja igual. Con el mismo texto que `RoadToolNode.ReportCutFailure` y la misma regla (avisa al cambiar, vuelve a nulo con una malla entera). Un trabajo cancelado o con excepción no llega a `DrawMesh` (`TryCollect` falso) y no toca `_reportedFailure`. Sin reservas por fotograma: solo se llama al recoger una malla.
- Menor, aceptado: `_ExitTree` no pone `_reportedFailure` a nulo, así que el mismo fallo tras cerrar y abrir la herramienta no se repite; es lo mismo que hace `RoadToolNode`. Menor, aceptado: dos fallos distintos con el mismo número de vértices seguidos se avisan una vez.
- `PlanPieceMesh.cs`: cambio de tipo de `earsOf` en 3 sitios, sin lógica nueva en el corte; `Cut` sigue por debajo de 30 líneas.
- Sin defectos abiertos.

## Dependencias
- Depende de: **065a integrada** (la captura de CA-H065b-2 solo sale con relleno con la tira ya partida; y así no hay dos ramas a la vez sobre el plano). La 065a depende a su vez de la cadena 066 → 067.
- Orden completo: **066 → 067 → 065a → 065b → 063**. La **061** va después de la 065a y puede ir en paralelo con esta (no comparten archivos).
- **En serie con la 063** (comparten `PlanDrawing.cs`, previa r508 S1): no van en paralelo. `[PREGUNTA: aplicada la recomendada: la 065 antes que la 063]`; tras el partido, esta va antes que la 063.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (no cambia: solo presentación).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-25 (cierre en lote) · **Evidencias**: 2026-12-25-bateria.md (commit f39cc591), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Lista A del plan de cierre; el usuario dice Cierra (2026-12-25)
