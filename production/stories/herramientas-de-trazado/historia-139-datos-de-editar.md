# Historia 139: Los datos de Editar (radio de selección y la tecla Supr)

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **Estado**: Hecha (2026-12-26) · **Rama**: sesion/r882-datos-139 · **Última actualización**: 2026-12-26 · **Capa**: Contenido · **Tipo**: Datos · **Estimación**: S
> **Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 2 y 15; `interfaz/camara-y-controles` (aprobada), reglas 12, 15 y 19 · **ADR**: ADR-0027 (aprobado) no aplica: sin textos
> **Manifiesto de control**: 2026-12-12b · **Cambia la simulación**: no.

## Criterios de aceptación
- [x] CA-H139-1: el radio de selección (`radio_seleccion_min_px` de cámara y controles: 8, de 4 a 20) se lee de `data/`, validado por su esquema. (`BaseData_DrawingTool_HasTheValuesOfTheSpecification`, `Load_SelectionRadiusChangedInData_IsWhatTheParametersCarry`, `Load_ValueAtTheEndOfItsRange_Loads`)
- [x] CA-H139-2: con el perfil `roads_edit`, Supr y Mayús+Supr (cámara y controles, regla 19; CA-52e) resuelven la acción de borrar; con otro perfil no. (`RoadEditControlsDataTests`)
- [x] CA-H139-3: fuera de rango o sin la clave, la carga falla con su mensaje. (`Load_ValueOutOfItsRange_IsRejectedNamingIt`, `Load_ValueThatIsMissing_IsRejectedNamingIt`)

## Preguntas abiertas
- `[PREGUNTA: aplicada la recomendada]` El radio va en `data/game/tools/drawing.jsonc` (`min_selection_radius_px`) mientras no exista la selección general.

## Archivos (5)
`data/game/controls/controls.jsonc`, `data/game/tools/drawing.jsonc`, `data/game/tools/drawing.schema.json`, `src/Content/DrawingToolBinding.cs`, `docs/20-arquitectura/glosario-de-identificadores.md`.
Tests: `tests/Simulation.Tests/Content/DrawingToolDataTests.cs`, `tests/Presentation.Tests/Tools/RoadEditControlsDataTests.cs` (nuevo).

## Dependencias
Ninguna.

## Evidencias
**Fallo inicial** (firmas: `MinSelectionRadiusPx` entregado como 0, sin clave en datos ni esquema):
- `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~DrawingToolDataTests"`: `BaseData_DrawingTool_HasTheValuesOfTheSpecification` → `Assert.Equal() Failure: Values differ` (`MinSelectionRadiusPx = 8` esperado, `0` real); `Load_ValueThatIsMissing_IsRejectedNamingIt("min_selection_radius_px")` → `Assert.Throws() Failure: No exception was thrown`.
- `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~RoadEditControlsDataTests"`: `BaseData_DeleteKeyInEditar_ResolvesTheDeleteAction` → `Assert.True() Failure: Expected True, Actual False`.
- Arreglo H1 de la previa: `BaseData_ShiftDeleteInEditar_ResolvesTheDeleteAction` → `Assert.True() Failure: Expected True, Actual False`.

**Verde final** (tras los arreglos de la previa y `git merge main`):
- `dotnet build TheGrass.sln`: 0 avisos. `dotnet format --verify-no-changes` (archivos tocados): limpio.
- `dotnet test TheGrass.sln --filter "Category!=Slow"`: Presentation 2617 pasan; Simulation 10217 pasan, 6 omitidos; 0 fallan.
- Lentas de `Content`: 381 pasan.

**Valores (antes → después)**:
- `drawing.jsonc` `min_selection_radius_px`: no existía → 8 (rango 4–20, de la especificación).
- `controls.jsonc`: nuevo contexto `edit` (nivel 4), solo en el perfil `roads_edit`; acción `edit_delete` en `Delete` (Supr) y en Mayús+Supr. Las dos borran lo seleccionado (nodo o tramo), nunca el camino entero.
- El resto de teclas de Editar de la especificación (Ctrl+clic, M, K, V, J) no son de esta historia: van con sus acciones en la épica `edicion-de-caminos`.

**Esquema**: clave nueva obligatoria con `schema_version` 1 sin migración (datos de presentación, fuera del hash y del guardado; sin mods que los sobrescriban).

**Deuda**: `comprobar-deuda`: ninguna EXACTA; las CARPETA de `src/Content` no ven cumplido su disparador (no se toca validador, componedor ni tipado de necesidades; el esquema tocado ya cierra sus objetos).

## Revisión de código
Autorrevisión del 2026-12-26 sobre `main...sesion/r882-datos-139`, tras el filtro sin modelo (`comprobar-antes-de-revisar.ps1`): sin hallazgos abiertos. El filtro vio un `using` sin uso en el test nuevo, ya quitado. No sustituye a la revisión independiente previa a la integración.
- Arquitectura y datos: los valores van a `data/`; `Content` solo lee la clave y el rango lo pone el esquema.
- Alcance: nadie consume aún `MinSelectionRadiusPx` ni `edit_delete`; los usa la historia 140.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Sin parte visible; decisiones propias aceptadas por el usuario el 2026-12-26; bateria 2026-12-26-bateria-b (PASS).
