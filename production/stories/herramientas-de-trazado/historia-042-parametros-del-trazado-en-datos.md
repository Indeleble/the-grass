# Historia 042: Los parámetros del imán y de las guías, en datos

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-24)
> **Capa**: Base (datos de presentación)
> **Tipo**: Datos
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Rama**: sesion/r545-042
> **Última actualización**: 2026-12-21 (implementada en sesion/r545-042)

## Contexto
**Origen**: análisis `production/informes/revisiones/analisis-caminos-2026-12-19.md`. Ningún parámetro de la regla 11 está en `data/` (búsqueda en `a79dbf7d`: ni imán ni guías). Van todos juntos para que el imán (043) y las guías (049) no abran cada una su archivo.
**Permiso**: carpeta nueva `data/game/tools/`, **concedido por el usuario el 2026-12-19 (decisión D-2 del informe de análisis)**.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), Parámetros: `distancia_iman_px` (12; 4–40), `distancia_iman_max_m` (5; 2–20, ≥ `separacion_nodos_min_m`), `metros_por_pixel_max_trazado` (1; 0,2–5), `paso_angulo_grados` (15; 1–45), `paso_distancia_guia_m` (1; 0,1–10), `captura_angulo_automatica_grados` (4; 0–10, 0 = desactivada), `longitud_visible_guia_m` (40; 10–100), `activacion_automatica_perpendicular` (sí).
**Identificadores**: los fija ya el glosario (`docs/20-arquitectura/glosario-de-identificadores.md:302-303,337-338,385-388`; las líneas se han movido desde que se escribió la ficha: eran 382-385); no se inventan otros.
**Prototipo**: `prototypes/alineacion-trazado/INFORME.md`, cambio propuesto 3 (los mismos parámetros).
**ADR**: ADR-0007 (aprobado): datos con esquema y validación al arrancar; ADR-0016 (aprobado) D10 (las guías y el imán usan sus parámetros de `data/`); ADR-0026 (aprobado): identificadores en inglés británico.
**Ensamblado**: Content

## Criterios de aceptación
- [x] CA-H042-1 (`BaseData_DrawingTool_HasTheValuesOfTheSpecification`): `data/game/tools/drawing.jsonc` (con `schema_version`) trae los ocho valores con los nombres del glosario: `snap_distance_px` (12), `max_snap_distance_m` (5), `max_layout_m_per_px` (1), `angle_step_deg` (15), `guide_distance_step_m` (1), `auto_angle_snap_deg` (4), `guide_visible_length_m` (40) y `auto_perpendicular_enabled` (`true`).
- [x] CA-H042-2 (`Load_ValueOutOfItsRange_IsRejectedNamingIt`, `Load_ValueAtTheEndOfItsRange_Loads`, `Load_ValueThatIsMissing_IsRejectedNamingIt`, `Load_MaxSnapDistanceBelowTheMinNodeSpacing_IsRejectedNamingBoth`, `Load_MaxSnapDistanceEqualToTheMinNodeSpacing_Loads`): el esquema exige los rangos de la especificación; un valor fuera de rango hace fallar la carga nombrando el parámetro. Además, `max_snap_distance_m` menor que `min_node_spacing_m` hace fallar la carga nombrando los dos: `min_node_spacing_m` es **global**, de `data/logistics/roads/limits.jsonc:7`, no de cada tipo de camino. Esa comprobación entre dos tablas es un validador cruzado (`ICrossValidator`, como `TerrainViewRules` o el de `ControlsBinding`) que vive dentro de `DrawingToolBinding.cs`, no un archivo aparte. Test antes que la implementación.
- [x] CA-H042-3 (`BaseData_DrawingTool_HasTheValuesOfTheSpecification`, `BaseData_DrawingTool_StaysOutOfTheHashOfTheContent`, `Load_ValueChangedInData_IsWhatTheParametersCarry`): `Content` los convierte a una estructura tipada (nombre provisional `DrawingToolParameters`) que `BaseGameContent` expone como los de la cámara y la vista del terreno; el test de datos de la base comprueba los valores de la especificación.

## Archivos
Producción: 4, recontados contra `0f66c30e` y confirmados contra `main` (`0bfb6477`) con `git diff --stat main...sesion/r545-042`. Premisas comprobadas al empezar: `data/game/tools/` no existía; `camera` y `controls` siguen el patrón de tabla de presentación con una sola entrada `default`; `BaseGameContent.cs` no había cambiado en lo que toca (listas `Tables()` y `Validators()`, accesores de presentación).
Tests: `tests/Simulation.Tests/Content/DrawingToolDataTests.cs` (nuevo) y `tests/Simulation.Tests/Time/WorldTimeDataTests.cs` (su lista de tablas, escrita a mano, copia la de `BaseGameContent` y fallaba con un archivo de datos que nadie leía; se le añaden la tabla `drawing` y su validador; reclamado aparte por la sesión).
- data/game/tools/drawing.jsonc (nuevo, carpeta nueva con permiso D-2)
- data/game/tools/drawing.schema.json (nuevo)
- src/Content/DrawingToolBinding.cs (nuevo: lectura, tipos y el validador cruzado de CA-H042-2)
- src/Content/BaseGameContent.cs (lo registra y lo expone)

`[PREGUNTA: aplicada la recomendada: archivo propio en data/game/tools/, como camera y controls, en vez de mezclarlo con controls.jsonc, que es de teclas]`

## Evidencias
**Exigido**: test xUnit antes que la implementación; **Fallo inicial** con la aserción y **Verde final**.

**Fallo inicial** (firmas que compilan: `DrawingToolBinding.Typed` y `BaseGameContent.DrawingTool` lanzan `NotImplementedException`, el validador cruzado no devuelve nada, el esquema solo tiene la forma sin rangos y no hay `drawing.jsonc` ni registro):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~DrawingToolDataTests" -m:1` → 35 en total, 32 con error, 3 superados.
- `Load_ValueOutOfItsRange_IsRejectedNamingIt` (14 casos), `Load_MaxSnapDistanceBelowTheMinNodeSpacing_IsRejectedNamingBoth`: `Assert.Throws() Failure: Exception type was not an exact match · Expected: typeof(TheGrass.Content.ContentLoadException) · Actual: typeof(System.NotImplementedException)`: el esquema no tiene rangos, el valor fuera de rango llega a la conversión.
- `Load_ValueAtTheEndOfItsRange_Loads` (13), `Load_MaxSnapDistanceEqualToTheMinNodeSpacing_Loads`, `Load_ValueChangedInData_IsWhatTheParametersCarry`, `BaseData_DrawingTool_HasTheValuesOfTheSpecification`: `System.NotImplementedException` en `DrawingToolBinding.Typed` y `BaseGameContent.DrawingTool`.
- `BaseData_DrawingTool_StaysOutOfTheHashOfTheContent`: `Assert.Contains() Failure`, la tabla `drawing` no está entre las de presentación (sin registrar).
- Superados ya en rojo: `Load_ValueThatIsMissing_IsRejectedNamingIt` (3 casos), porque la forma del esquema ya los exige.

**Verde final** (commit `1b774c77` y `daaa89fe`):
- `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~DrawingToolDataTests" -m:1` → 35 de 35.
- `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1` → Presentation.Tests 2039 de 2039; Simulation.Tests 8970 de 8971 en la primera pasada: fallaba `WorldTimeDataTests.Binding_Names_AreTheEnglishOnes` (su lista de tablas escrita a mano no leía el nuevo `drawing.jsonc`); arreglado en `daaa89fe` y repasado `FullyQualifiedName~WorldTimeDataTests` → 60 de 60.
- Lentas de Content: `dotnet test tests/Simulation.Tests --filter "Category=Slow&FullyQualifiedName~Content" -m:1` → 381 de 381.
- Build sin warnings (hook de compilación) y `dotnet format --verify-no-changes` sobre los archivos tocados: limpio.
- `tools/comprobar-premisas.ps1 -Rama sesion/r545-042`: sin hallazgos.
- SimCli Release `--seed 1 --days 1`: `hash day=1 time=12:00 step=360 total=b8dd4e089ab7259d` (sin cambio: datos de presentación, fuera del hash).
- `tools/comprobar-deuda.ps1 -Rama sesion/r545-042`: ninguna EXACTA; 19 CARPETA de `src/Content`, ninguna con el disparador cumplido por esta historia (TD-386, parámetros de presentación sueltos, no aplica: `drawing` es una tabla, como `camera`).

**Decisiones propias**:
- Los siete números se leen como `double` (también `snap_distance_px`), como `edge_margin_px` de la cámara: el esquema no exige enteros. `DrawingToolBinding.cs`.
- Clave de la tabla y de su lista: `drawing`; entrada única `default`; id del validador `drawing.snap`. `DrawingToolBinding.cs`.
- El tope `max_snap_distance_m ≥ min_node_spacing_m` admite la igualdad (la especificación dice ≥). Test `Load_MaxSnapDistanceEqualToTheMinNodeSpacing_Loads`.

## Revisión de código
**Autorrevisión** (historia suelta, tras el filtro sin modelo: premisas sin hallazgos y batería rápida en verde). Falta la revisión independiente previa a la integración, que reparte la principal.
- Arquitectura: solo `Content`; nada de Godot; datos de presentación fuera del conjunto y del hash (test `StaysOutOfTheHashOfTheContent` y hash del día 1 sin cambio).
- Datos: ningún número de diseño en el código; cada valor con su unidad en el nombre; rangos de la especificación en el esquema; ningún campo de tiempo, así que no hace falta `x-flow`.
- Validador cruzado: lee el documento ya validado por el esquema (con un valor fuera de rango, la carga da un solo error, el del esquema: `Load_ValueOutOfItsRange_IsRejectedNamingIt` con `Assert.Single`), así que `[0]` y los valores existen. Nombra los dos parámetros con su valor.
- Código limpio: el patrón de `CameraBinding` y `RoadTypeValidator`; métodos cortos; sin duplicación nueva en producción. Menor, fuera de esta historia: `WorldTimeDataTests` repite a mano la lista de `BaseGameContent` y se rompe con cada tabla nueva (propuesta de deuda en el informe).
- Curvas automáticas (memoria `project_curvas_automaticas_decision`): estos parámetros no dicen nada de nodos de curva ni la contradicen.
- Veredicto: sin defectos que arreglar en la rama.

## Dependencias
- Depende de: nada pendiente (permiso concedido). En serie por `BaseGameContent.cs` con 018b-1b.
- Desbloquea: 043 y 049.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A: datos de presentación, fuera del hash; pasar las lentas de `Content`.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-24 (cierre en lote) · **Evidencias**: 2026-12-24-bateria.md (commit 61e283c5), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: usuario, 2026-12-24: cierra las de logica y datos con las decisiones de las sesiones tal como estan; acepta cerrar con hallazgos abiertos de la epica que no afectan a estas historias
