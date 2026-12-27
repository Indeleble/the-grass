# Historia 148: Los motivos de Editar junto al cursor, en los dos idiomas

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **Estado**: Hecha (2026-12-27) · **Capa**: Presentación · **Tipo**: Lógica · **Estimación**: S
> **Origen**: partida de la 141 (previa r913-140, M1: con el cableado de Trazar salía en 6 archivos)
> **Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobada), regla 15 · **ADR**: ADR-0027 (aprobado)
> **Manifiesto de control**: 2026-12-12b · **Ensamblado**: Presentation · **APIs de Godot**: ninguna · **Cambia la simulación**: no.

## Criterios de aceptación
- [x] CA-H148-1: las seis claves de Editar (`tools.edit.two_branch_node`, `whole_road`, `not_erasable`, `pending_strokes`, `marks_pending`, `nothing_there`) existen, con texto, en inglés y en español.
- [x] CA-H148-2: cada texto dice lo que pasa y, si la hay, qué hacer, sin términos internos; `whole_road` dice que se borra por tramos y que otro clic elige el tramo (CA-H141-2).

## Archivos (2)
`data/locale/en/tools.po`, `data/locale/es/tools.po`.
Tests: las seis claves, en `tests/Presentation.Tests/Locale/ToolPanelTextsTests.cs`.

## Fuera de alcance
Enseñarlos junto al cursor (141).

## Dependencias
La 140 (dice cuándo sale cada motivo). La 141 depende de esta.

## Rendimiento
Sin impacto esperado.

## Evidencias
**Fallo inicial**: `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~ToolPanelTextsTests" -m:1` → 8 fallan, 30 pasan.
- Las seis claves: `'tools.edit.whole_road' has no text in 'en'.` (igual las otras cinco).
- `TheReasonOfAWholeRoad_SaysSectionBySectionAndToClick`: `Assert.Contains() Failure: Sub-string not found · Not found: "section"` (y `"tramo"`).

**Verde final**: `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1` → Presentation 2728/2728; `tests/Simulation.Tests` con el mismo filtro → 10604 (1 omitido). `tests/Simulation.Tests -c Release --filter "Category=Slow&FullyQualifiedName~Content"` → 381/381. Build sin warnings y formato correcto.

**Criterios**: CA-H148-1 `EveryKeyOfThePanel_HasANonEmptyTextInEachLanguage`; CA-H148-2 `TheReasonOfAWholeRoad_SaysSectionBySectionAndToClick` (el resto de la redacción, por lectura contra `RoadEditInput` y `RoadEditMarks`).

## Desviaciones y decisiones propias
- `nothing_there` manda apuntar a un tramo y no «selecciona un camino»: con un camino entero seleccionado, borrar daría `whole_road`.
- `pending_strokes` dice «lo que has trazado», que vale para camino, sendero y pasarela.
- `marks_pending` y `pending_strokes` dicen «confirma o descarta». Confirmar borrados en Editar llega con la 142.
- No se nombra la tecla de borrar, que se puede reasignar.

## Revisión de código
Fecha: 2026-12-27 · Veredicto: APPROVED (revisión de la propia sesión; falta la independiente) · Archivos: `data/locale/en/tools.po`, `data/locale/es/tools.po`
Sin hallazgos.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: se ve en la 141)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-27 (cierre en lote) · **Evidencias**: 2026-12-27-bateria-b.md (commit ece60cb83), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: El usuario acepta el 2026-12-27 el cierre de las 20 y las tres decisiones aplicadas (borrado: solo se unen tramos en los puntos tocados; profundidad en ladera desde el terreno del punto de unión; la cuña exterior entre dos anchos queda sin rellenar). Capturas aceptadas: 141, 088e2, 100b y 142.
