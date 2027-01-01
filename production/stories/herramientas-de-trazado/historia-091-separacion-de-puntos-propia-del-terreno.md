# Historia 091: El trazo de terreno tiene su propia separación de puntos

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: Hecha (2026-12-26)
> **Capa**: Base y Presentación
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r808-herramientas-091
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-25 (r808: implementada)

## Contexto
**Origen**: hallazgo 17 de r322 (menor). Comprobado en `a4d581b9`: `ValleyView.ToolSelectorOf` crea el plano de terreno con `MinNodeSpacingMm` de las reglas de caminos (`src/Game/Valley/ValleyView.cs:175`; el de caminos, `:167`; recontado por r788 contra `af97825f`), y `ToolPlan` ignora en silencio un punto más cerca que eso del anterior (`ToolPlan.cs:178-184`). Bajar la separación de nodos de los caminos (`data/logistics/roads/limits.jsonc`, hoy 2 m) cambiaría también la zanja y el área.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada). No fija una separación para los puntos del terreno.
**Requisitos**: TR-trazado-010.
**ADR** (aprobados): ADR-0007 (parámetros en `data/`; presentación fuera del hash); ADR-0026 (nombres en inglés).
**Ensamblados**: Content, Game · **APIs de Godot**: ninguna nueva

## Criterios de aceptación
- [x] (`BaseData_DrawingTool_HasTheTerrainPointSpacing`) `drawing.jsonc` tiene `min_terrain_point_spacing_m: 2` (0,1–10, con `x-class`), y `DrawingToolParameters` lo da. Test antes que la implementación (aserción que falla: el parámetro vale 2). `[PREGUNTA: aplicada la recomendada: 2 m, el valor que hoy se aplica, para no cambiar el comportamiento; solo se desacopla. El rango 0,1–10 m también es propuesta de esta ficha: ni el parámetro ni su rango están en la tabla «Parámetros» de la especificación aprobada]`
- [x] (`Load_TerrainPointSpacingOutOfItsRange_…`, `…InItsRange_…`) Un valor fuera de rango no carga, en los dos extremos.
- [x] (lectura de `ValleyView.cs`) El plano de terreno usa ese valor y el de caminos sigue con `min_node_spacing_m`. Cableado en `ValleyView`, comprobado leyendo el código (`tests/` no tiene `Game.Tests`).
- [x] (`TerrainPointSpacingTests`) Con el mínimo del rango (0,1 m), el evaluador de terreno evalúa sin excepción una zanja con puntos a esa distancia. El caso del área pasa a la 089a: hoy el evaluador lanza `NotSupportedException` para ella (`TerraformingPlanEvaluator.cs:181-184`). `[PREGUNTA: aplicada la recomendada: la 091 no espera a la 089a]` Test en `Presentation.Tests` o `Simulation.Tests`; si falla, se sube el mínimo del esquema y se anota.
- [x] (`BaseData_DrawingTool_StaysOutOfTheHashOfTheContent`) El hash de contenido no cambia (tabla de presentación).

## Archivos
Producción: 5 (≤ 5).
- data/game/tools/drawing.jsonc
- data/game/tools/drawing.schema.json
- src/Content/DrawingToolBinding.cs
- src/Game/Valley/ValleyView.cs (el plano de terreno se crea con el valor nuevo)
- src/Presentation/Tools/ToolPlan.cs (solo el nombre y la documentación de su parámetro)

Tests: `tests/Simulation.Tests/Content/DrawingToolDataTests.cs`, `DrawingTerrainParametersTests.cs`, `tests/Presentation.Tests/Tools/TerrainPointSpacingTests.cs` y `TerrainPlanControllerHarness.cs`; el renombrado toca además otros cinco tests de `Presentation.Tests/Tools`.

## Fuera de alcance
- Un mensaje al ignorar un punto demasiado cercano; el imán del terreno a sus propios puntos; cambiar la separación de los caminos.

## Deuda
- `comprobar-deuda.ps1`: EXACTA **TD-534** por tocar `ValleyView.cs` (la paga render 041; si no está integrada, esta historia no la paga). CARPETA de `src/Content/`: ningún disparador se cumple.

## Qué cambia en el hash, la huella y el soak
Nada. Sin soak. Como cambia `data/`, se pasan también las lentas de `Content`, `Session` y `SimCli`.

## Dependencias
- Depende de: 088a y 088c (integradas).
- El caso del área a 0,1 m está en los criterios de la 089a.
- En serie con: render 041 y toda historia que toque `ValleyView.cs` o `DrawingToolBinding.cs`.
- Para la principal: fila `min_terrain_point_spacing_m` en el glosario de identificadores y, con OK del usuario, en la tabla «Parámetros» de `interfaz/herramientas-de-trazado` (2 m, 0,1–10).

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (firmas sin comportamiento: el parámetro se carga como 0 y los datos aún no tienen la clave):
```
dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~Content.Drawing" -m:1
DrawingTerrainParametersTests.BaseData_DrawingTool_HasTheTerrainPointSpacing
   Assert.Equal() Failure: Values differ · Expected: 2 · Actual: 0
DrawingTerrainParametersTests.Load_TerrainPointSpacingInItsRange_IsGivenInMillimetres(0.1, 0.1006, 10)
   Assert.Empty() Failure: [drawing.default.min_terrain_point_spacing_m] key not allowed
```
Los casos de fuera de rango pasaban ya en rojo (la clave entera se rechazaba); solo valen junto con los de dentro de rango, que fallaban.
Los dos tests de `Presentation.Tests/Tools/TerrainPointSpacingTests.cs` (zanja con puntos a 0,1 m) son de caracterización: el evaluador ya la admitía y no hubo que subir el mínimo.
**Verde final** (2026-12-25, sobre `832757f0`):
- `dotnet build TheGrass.sln -m:1`: 0 avisos, 0 errores · `dotnet format --verify-no-changes`: sin cambios.
- `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Presentation 2467/2467; Simulation 9552 pasan, 1 omitido, 0 fallan.
- Lentas (cambia `data/`): `Content` 381/381, `Session` 30/30, `SimCli` 27/27.

**Cambio de esquema**: campo obligatorio nuevo, sin subir `schema_version` ni migración (como los campos añadidos en 042 y 088a; tabla de presentación, no entra en el guardado).

## Revisión de código
Autorrevisión de la sesión de desarrollo (2026-12-25); la revisión independiente previa a integrar queda pendiente. `comprobar-premisas` no aplica: no cambia `src/Simulation`.
**Veredicto de la autorrevisión**: sin defectos abiertos.
- Extremos del dato: 0,1 m → 100 mm y 10 m → 10 000 mm (siempre positivo, que es lo que exige `ToolPlan`); un valor con fracción de milímetro se redondea; 0, 0,09, 10,1 y la clave ausente no cargan.
- Doble clic: termina el trazo por su propio evento, no porque el segundo punto caiga demasiado cerca.
- Ninguna otra parte del terreno en `Presentation` o `Game` usa la separación de nodos de los caminos.
- Arreglado en la revisión: el parámetro de `ToolPlan` se llamaba `minNodeSpacingMm` y ahora recibe también la separación del terreno (`refactor` aparte).
- Sin medir en pantalla: el cableado de `ValleyView` se comprobó leyendo el código.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Sin parte visible; decisiones propias aceptadas por el usuario el 2026-12-26; bateria 2026-12-26-bateria-b (PASS).
