# Historia 015b: Datos de la herramienta de acequias (pendiente máxima y perfil de entrada)

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`); extensión de trazado, reglas 28 y 32
> **Estado**: Hecha (2027-01-01)
> **Capa**: Datos
> **Tipo**: Datos
> **Estimación**: S
> **Rama**: sesion/r1217-015b
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (r1216: creada al partir la 015)

## Contexto
**Origen**: partición de la 015 (r1215). El controlador y sus opciones necesitan un tope de pendiente y un perfil de entrada que hoy no existen.
**Especificación**: `interfaz/herramientas-de-trazado/extension.md` (aprobada), regla 28 (tabla de acciones), regla 32 («Pendiente») y «Parámetros».
**ADR**: ADR-0016 (aprobado), D3.
**Requisitos**: TR-trazado-009.
**Ensamblados**: Presentation (datos) y Content · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `79e052857`)
- El tope de 0,05 solo está en `ditch_types.schema.json`, como máximo de `default_ditch_slope_m_m`; la herramienta no lo lee.
- `DrawingToolBinding` carga ya los pasos de la 015a; falta el tope.
- `controls.jsonc` tiene un perfil por subherramienta de caminos y terreno; ninguno de acequias.

## Criterios de aceptación
- [x] `max_ditch_slope_m_m` (0,05) en `data/game/tools/drawing.jsonc` con su esquema, cargado en `DrawingToolParameters` y fuera del hash. Test antes (aserción que falla: el parámetro llega a 0). — `BaseData_DrawingTool_HasTheValuesOfTheSpecification`, `BaseData_DrawingTool_StaysOutOfTheHashOfTheContent`
- [x] Fuera de 0–0,05 se rechaza nombrando la clave; los dos extremos se aceptan; ausente, se rechaza. — `Load_ValueOutOfItsRange_IsRejectedNamingIt`, `Load_ValueAtTheEndOfItsRange_Loads`, `Load_ValueThatIsMissing_IsRejectedNamingIt`
- [x] El valor sale de los datos: cambiado en `data/`, cambia el parámetro. — `Load_MaxDitchSlopeChangedInData_IsWhatTheParametersCarry`
- [x] Perfil `ditches_ditch` en `controls.jsonc`, con los contextos `global`, `camera` y `draw`. Test: el catálogo base lo trae con esos tres. — `BaseData_DitchProfile_HasTheGlobalCameraAndDrawContexts`
- [x] No se añade tecla para abrir la herramienta: la especificación la deja para después, y mientras tanto se abre con el botón (016). — `controls.jsonc` no gana acciones ni asignaciones (diff de la rama)

## Archivos
Producción: 4 (≤ 5).
- data/game/tools/drawing.jsonc
- data/game/tools/drawing.schema.json
- src/Content/DrawingToolBinding.cs
- data/game/controls/controls.jsonc
Tests: `DrawingToolDataTests` y los de carga de controles.

## Fuera de alcance
- Usar el tope (015d) y el perfil (015c).
- Tecla de la herramienta.

## Deuda
- A 2026-12-31, ninguna EXACTA abierta en los archivos de la historia.

## Qué cambia en el hash, la huella y el soak
Nada (datos de presentación).

## Dependencias
- Depende de: nada pendiente.
- Desbloquea: 015c y 015d.

## Evidencias
**Tipo**: Datos · **Exigido**: tests de carga en verde.
**Fallo inicial**: con solo la firma (`MaxDitchSlopeMPerM` a 0) y sin datos ni esquema.
- `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~DrawingToolDataTests" -m:1`: 75 fallan, 3 pasan (78); las escrituras de prueba se rechazan con `max_ditch_slope_m_m … key not allowed`.
- `BaseData_DrawingTool_HasTheValuesOfTheSpecification`: `Assert.Equal() Failure: Values differ` (el parámetro llega a 0 y se esperaba 0,05).
- `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~DitchToolControlsDataTests" -m:1`: `Assert.Single() Failure: The collection did not contain any matching items` (no hay perfil `ditches_ditch`).
**Verde final** (`4237ccdcc`):
- `dotnet build -m:1`: 0 advertencias, 0 errores. `dotnet format --verify-no-changes`: sin cambios.
- Rápidas, `Presentation.Tests`: 3826 pasan, 0 fallan.
- Rápidas, `Simulation.Tests` entero: 12251 pasan, 1 omitido, 0 fallan; `Tests.Content` repetido tras el arreglo de formato: 1978 pasan.
- Sin lentas ni hash con río: datos de presentación, fuera del hash.

**Decisiones propias**: `ToolSelectorDataTests` pasa de contar 10 perfiles de herramienta a 11, por el perfil nuevo.

**Deuda**: `comprobar-deuda.ps1` solo da entradas CARPETA de `src/Content`; ningún disparador se cumple (no se tocan mods, capas, necesidades, ciclo de vida ni cargas nuevas).

## Revisión de código
Autorrevisión de la sesión sobre `4237ccdcc` (no sustituye a la revisión previa a integrar): sin hallazgos. Cuatro archivos de producción; el valor está en `data/` con su rango en el esquema; la tabla sigue siendo de presentación; `ditches_ditch` no lo pide todavía ningún `SubTool` (lo usa la 015c).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2027-01-01 (cierre en lote) · **Evidencias**: 2027-01-01-bateria-b.md (commit 83dfdbe29), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote del 2027-01-01: el usuario acepta las decisiones propias (trazado, huecos, plano que cambia, sentido, a nivel, escalon al continuar, cambio de ancho u hondo). El sentido del agua es reversible (regla 3). 017h aceptada por ahora.
