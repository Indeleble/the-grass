# Historia 042: Los parámetros del imán y de las guías, en datos

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: En curso
> **Capa**: Base (datos de presentación)
> **Tipo**: Datos
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Rama**: sesion/r545-042
> **Última actualización**: 2026-12-21 (en curso en sesion/r545-042)

## Contexto
**Origen**: análisis `production/informes/revisiones/analisis-caminos-2026-12-19.md`. Ningún parámetro de la regla 11 está en `data/` (búsqueda en `a79dbf7d`: ni imán ni guías). Van todos juntos para que el imán (043) y las guías (049) no abran cada una su archivo.
**Permiso**: carpeta nueva `data/game/tools/`, **concedido por el usuario el 2026-12-19 (decisión D-2 del informe de análisis)**.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), Parámetros: `distancia_iman_px` (12; 4–40), `distancia_iman_max_m` (5; 2–20, ≥ `separacion_nodos_min_m`), `metros_por_pixel_max_trazado` (1; 0,2–5), `paso_angulo_grados` (15; 1–45), `paso_distancia_guia_m` (1; 0,1–10), `captura_angulo_automatica_grados` (4; 0–10, 0 = desactivada), `longitud_visible_guia_m` (40; 10–100), `activacion_automatica_perpendicular` (sí).
**Identificadores**: los fija ya el glosario (`docs/20-arquitectura/glosario-de-identificadores.md:302-303,337-338,382-385`); no se inventan otros.
**Prototipo**: `prototypes/alineacion-trazado/INFORME.md`, cambio propuesto 3 (los mismos parámetros).
**ADR**: ADR-0007 (aprobado): datos con esquema y validación al arrancar; ADR-0016 (aprobado) D10 (las guías y el imán usan sus parámetros de `data/`); ADR-0026 (aprobado): identificadores en inglés británico.
**Ensamblado**: Content

## Criterios de aceptación
- [ ] CA-H042-1: `data/game/tools/drawing.jsonc` (con `schema_version`) trae los ocho valores con los nombres del glosario: `snap_distance_px` (12), `max_snap_distance_m` (5), `max_layout_m_per_px` (1), `angle_step_deg` (15), `guide_distance_step_m` (1), `auto_angle_snap_deg` (4), `guide_visible_length_m` (40) y `auto_perpendicular_enabled` (`true`).
- [ ] CA-H042-2: el esquema exige los rangos de la especificación; un valor fuera de rango hace fallar la carga nombrando el parámetro. Además, `max_snap_distance_m` menor que `min_node_spacing_m` hace fallar la carga nombrando los dos: `min_node_spacing_m` es **global**, de `data/logistics/roads/limits.jsonc:7`, no de cada tipo de camino. Esa comprobación entre dos tablas es un validador cruzado (`ICrossValidator`, como `TerrainViewRules` o el de `ControlsBinding`) que vive dentro de `DrawingToolBinding.cs`, no un archivo aparte. Test antes que la implementación.
- [ ] CA-H042-3: `Content` los convierte a una estructura tipada (nombre provisional `DrawingToolParameters`) que `BaseGameContent` expone como los de la cámara y la vista del terreno; el test de datos de la base comprueba los valores de la especificación.

## Archivos
Producción: 4, recontados contra `0f66c30e`.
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

## Dependencias
- Depende de: nada pendiente (permiso concedido). En serie por `BaseGameContent.cs` con 018b-1b.
- Desbloquea: 043 y 049.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A: datos de presentación, fuera del hash; pasar las lentas de `Content`.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
