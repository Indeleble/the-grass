# Historia 145: Lo que el panel muestra y hace con las marcas de borrar (sin Godot)

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **Estado**: Hecha (2026-12-27) · **Capa**: Presentación · **Tipo**: Lógica · **Estimación**: M
> **Origen**: previa r865, N5: era lógica de `Presentation` que no recogía ninguna ficha
> **Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobada), reglas 4, 6, 7, 8 y 15 · **ADR**: ADR-0016 (aprobado); ADR-0027 (aprobado)
> **Manifiesto de control**: 2026-12-12b · **Ensamblado**: Presentation · **Cambia la simulación**: no.

## Criterios de aceptación
- [x] CA-H145-1 (de quién son los botones): si solo hay marcas, Confirmar, Deshacer, Rehacer y Descartar actúan sobre las marcas; si solo hay trazos, sobre el plano; con los dos (un plano rechazado que vuelve) o con ninguno, manda la subherramienta: Editar, las marcas; las demás, el plano. `CanUndo`, `CanRedo` y `HasPlan` salen de la misma fuente.
- [x] CA-H145-2: con marcas, el estado del panel (`PanelPlanState`) da un resumen: número de tramos que se borran, sus metros y las uniones que desaparecen (nodos con tres o más ramas vivas que se quedan con menos de tres). Un tramo en reemplazo y su obra nueva cuentan como un tramo, con la longitud del viejo. Sale de los mismos tramos que se rayan y se envían. Tests: un tramo, una unión de tres, dos uniones vecinas y un reemplazo.
- [x] CA-H145-3: `Confirm()` con marcas no envía nada: pide el diálogo (un evento con el resumen). Solo aceptarlo envía; cancelarlo deja las marcas igual. Sin marcas, `Confirm()` hace lo de hoy.
- [x] CA-H145-4: si mientras el diálogo está abierto cambia lo marcado (una publicación mata un tramo), aceptar no envía y el diálogo se vuelve a pedir con el resumen nuevo.
- [x] CA-H145-5: descartar con marcas las quita todas; el panel lo sigue preguntando antes (regla 7), porque `HasPlan` es cierto.
- [x] CA-H145-6: una orden de borrado rechazada deja en el estado del panel la clave de la 147, no la de construir.
- [x] CA-H145-7: con la herramienta cerrada no se da nada de esto, como con el plano.

El `PanelPlanState` de caminos, con marcas o sin ellas (CA-2 y CA-6), lo compone `RoadToolFeed`; hoy lo hace `RoadToolSession.RoadsState()` (`src/Game`), que no está en los archivos de esta historia.

## Preguntas abiertas
- `[PREGUNTA: aplicada la recomendada]` Qué es «una unión que desaparece» y cómo cuenta un reemplazo (CA-2): la especificación no lo fija.

## Archivos (4)
`src/Presentation/Tools/`: `EraseSummary.cs` (nuevo), `RoadToolFeed.cs` (la subherramienta activa le llega por un parámetro opcional del constructor, así `ValleyView` no cambia hasta la 141), `ActivePanelSource.cs` (`PanelPlanState`), `RoadEditMarks.cs` (refactor).
Tests: `tests/Presentation.Tests/Tools/EraseSummaryTests.cs` (nuevo), `RoadToolFeedTests.cs`, `RoadToolFeedTests.Erase.cs` (nuevo), `ActivePanelSourceTests.cs`.

## Fuera de alcance
Conectar el estado en `RoadToolSession.RoadsState()` (142); pintar el panel y el diálogo y sus textos (142); los textos del rechazo (147).

## Dependencias
133 y 147.

## Rendimiento
Sin impacto esperado: el resumen se calcula solo cuando cambian las marcas o la red publicada.

## Evidencias
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~EraseSummary|FullyQualifiedName~RoadToolFeed|FullyQualifiedName~ActivePanelSource"`, con solo firmas: 28 fallan, 42 pasan.
- `Confirm_WithMarks_SendsNothing_AndAsksForTheDialog`: `Assert.Equal() Failure: Collections differ` (no se pide el diálogo).
- `WithOnlyMarks_TheButtonsActOnTheMarks`: `Assert.Equal() Failure: Values differ` (los botones no ven las marcas).
- `Discard_WithMarks_RemovesThemAll`: `Assert.True() Failure` (`HasPlan` falso).
- `EraseSummaryTests` y las que leen `State` o aceptan el diálogo: `NotImplementedException`.
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "Category!=Slow"`: Presentation 2755 y Simulation 10604 pasan (1 omitido), 0 fallan; lentas de Presentation en Release: 13 pasan; `dotnet build` 0 warnings; `dotnet format --verify-no-changes` sin cambios; `comprobar-antes-de-revisar.ps1` sin using ni premisas ni deuda. Después solo cambiaron dos `<summary>` (`f7a290f69`), con los 170 tests de la carpeta tocada en verde.
**Arreglos de la revisión previa** (M1, M2, m1-m3): **fallo inicial** 8 de 864 tests de `Tools` con aserción (p. ej. `WithAnErasureInTheQueue`: `Expected [1, 0]`, `Actual [1, 1]`); **verde final** 864 de `Tools`, rápidas de la solución (Presentation 2764, Simulation 10694, 1 omitido) y `dotnet format` sin cambios. Cambia además `RoadEditController.cs` (quinto archivo).

## Decisiones propias
- **Resumen** (`EraseSummary`): los metros son los del eje de los caminos viejos; una unión desaparece si hoy tiene 3 ramas vivas o más y sin lo marcado menos de 3. Lo que ya está en cola cuenta como ya borrado.
- **Sin marcas ni trazos** manda CA-1 al pie de la letra: en Editar, con un plano devuelto y deshecho entero, «Rehacer» actúa sobre las marcas y el plano se recupera al volver a Trazar `[PREGUNTA: aplicada la recomendada]`.
- **Estado con marcas:** no lleva el resumen ni el estado de la confirmación del plano; `Erase` es el de las marcas. El rechazo de un borrado sale también sin marcas si el plano no tiene nada que decir, y sin marcas dura lo que dure ese plano.
- **Diálogo:** se vuelve a pedir si cambian las marcas o el resumen; sin nada marcado, aceptar no hace nada; cerrar la herramienta lo descarta.
- **Cola:** `Queued` del panel sigue contando solo órdenes de construir; ningún criterio pide contar las de borrar.
- **Cuarto archivo:** `RoadEditMarks.cs` (reclamado por la sesión) da `IsLive` y `BranchesAt` al resumen, para no repetirlos.

## Revisión de código
Fecha: 2026-12-27 · Veredicto: APPROVED (autorrevisión; falta la independiente) · Commit: `f7a290f69` · Archivos: EraseSummary.cs, RoadToolFeed.cs, ActivePanelSource.cs, RoadEditMarks.cs y sus tests
- Arquitectura: solo `Presentation`, sin tipos de motor; las órdenes siguen saliendo de `RoadEditController`.
- TDD: `a31cb48b9` (test) antes de `6c09ba9af` (implementación); refactor aparte (`7591a64d5`).
- Sin hallazgos abiertos; las decisiones de arriba quedan para el usuario.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-27 (cierre en lote) · **Evidencias**: 2026-12-27-bateria-b.md (commit ece60cb83), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: El usuario acepta el 2026-12-27 el cierre de las 20 y las tres decisiones aplicadas (borrado: solo se unen tramos en los puntos tocados; profundidad en ladera desde el terreno del punto de unión; la cuña exterior entre dos anchos queda sin rellenar). Capturas aceptadas: 141, 088e2, 100b y 142.
