# Historia 015a: Pasos de los botones de la acequia (pendiente, ancho, hondo y toma)

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`); extensión de trazado, regla 32
> **Estado**: Hecha (2027-01-01)
> **Capa**: Datos
> **Tipo**: Datos
> **Estimación**: S
> **Rama**: sesion/r1187-pasos-acequia
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-30 (r1187: desarrollo)

## Contexto
**Origen**: la 015 necesita `ditch_slope_step_m_m` y tocarlo suma 3 archivos a los 5 de la 015. Se separa aquí. Desde el 2026-12-29 el jugador elige también ancho, hondo y toma con botones: sus pasos van en los mismos archivos.
**Especificación**: `interfaz/herramientas-de-trazado/extension.md` (aprobada), regla 32 y «Parámetros».
**ADR**: ADR-0016 (aprobado), D3.
**Ensamblados**: Presentation y datos · **APIs de Godot**: ninguna

## Criterios de aceptación
- [x] `ditch_slope_step_m_m` (0,001), `ditch_width_step_m` (0,1), `ditch_depth_step_m` (0,1) y `ditch_intake_step_m` (0,05) en `data/game/tools/drawing.jsonc` con su esquema, cargados en `DrawingToolBinding` y fuera del hash. Test antes (aserción que falla: el binding no expone los pasos). Fuera de los rangos de la especificación (0,0001–0,01 la pendiente; 0,01–0,2 los demás) se rechazan nombrando la clave; el 0, también. — `DrawingToolDataTests` (valores base, fuera del hash, extremos, fuera de rango, ausentes)
- [x] Los pasos de ancho, hondo y toma son un número entero de centímetros: 0,015 se rechaza. — `Load_StepThatIsNotWholeCentimetres_IsRejectedNamingIt`
- [x] El valor sale de los datos, no del código. — `Load_DitchStepsChangedInData_AreWhatTheParametersCarry`

## Archivos
Producción: 3 (≤ 5).
- data/game/tools/drawing.jsonc
- data/game/tools/drawing.schema.json
- src/Content/DrawingToolBinding.cs
Tests: los de carga de parámetros de herramientas.

## Fuera de alcance
- El controlador que lo usa (015).

## Qué cambia en el hash, la huella y el soak
Nada.

## Dependencias
- Depende de: nada de la cadena de acequias.
- Desbloquea: 015.

## Evidencias
**Tipo**: Datos · **Exigido**: tests de carga en verde.

**Fallo inicial** (`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~DrawingToolDataTests" -m:1`, con los cuatro campos en el binding leídos como 0): 71 fallan, 1 pasa.
- `BaseData_DrawingTool_HasTheValuesOfTheSpecification`: `Assert.Equal() Failure: Values differ` (los pasos llegan a 0).
- `Load_DitchStepsChangedInData_AreWhatTheParametersCarry`: `ditch_slope_step_m_m] key not allowed` (el esquema aún no las admite; por eso fallan también los demás tests que escriben el archivo).

**Verde final** (2026-12-30): `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Presentation 3809 y Simulation 12035 pasan (1 omitido), 0 fallan. Lentas de `Content` en Release: 381 pasan. Build sin warnings y `dotnet format --verify-no-changes` en verde. Sin lentas de SimCli ni Session ni hash (dato de presentación).

**Decisiones propias:**
- Los rangos van en el esquema y la regla de centímetros enteros en `DrawingRules` (`DrawingToolBinding.cs`), como la de celdas enteras del terreno.
- La pendiente no tiene regla de múltiplo: solo su rango.
- Nombres en los parámetros: `DitchSlopeStepMPerM`, `DitchWidthStepM`, `DitchDepthStepM`, `DitchIntakeStepM`.

**Deuda:** `comprobar-deuda.ps1` solo da entradas de CARPETA; esta historia no cumple el disparador de ninguna.

## Revisión de código
Fecha: 2026-12-30 · Revisor: sesión independiente r1190-revisar-015a (`production/informes/revisiones/previa-r1187-pasos-acequia.md`) · Veredicto: CON DEFECTOS (2 menores, de texto); código y datos sin hallazgos. Arreglados por la vía corta; pendiente el repaso corto de la principal.
1. Faltaba esta sección — arreglado.
2. El comentario de `drawing.jsonc` y la ficha citaban la regla 31; los pasos salen solo de la 32 — arreglado.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2027-01-01 (cierre en lote) · **Evidencias**: 2027-01-01-bateria-b.md (commit 83dfdbe29), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote del 2027-01-01: el usuario acepta las decisiones propias (trazado, huecos, plano que cambia, sentido, a nivel, escalon al continuar, cambio de ancho u hondo). El sentido del agua es reversible (regla 3). 017h aceptada por ahora.
