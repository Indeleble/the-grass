# Historia 019b-1: Los umbrales de los gestos en datos

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Lista (sin dependencias abiertas; 3 archivos de producción contados contra el código el 2026-12-18)
> **Capa**: Presentación (datos)
> **Tipo**: Datos
> **Estimación**: S
> **Rama**: historia/render-del-terreno-y-camara-019b-1-umbrales-de-los-gestos-en-datos
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-18 (partida de la 019b)

## Contexto
Parte 1 de 4 de la [019b](historia-019b-camara-en-el-valle.md). `GestureRecognizer` exige un `GestureSettings(DragThresholdPx, DoubleClickIntervalS)` (`src/Presentation/Input/PointerInput.cs:14`; lanza si el umbral no es positivo), y el glosario ya nombra `drag_threshold_px`, pero **ningún archivo de `data/` ni `ControlsData` lo lleva** (comprobado: sin coincidencias en `data/` ni en `src/Content/`). Sin esos dos valores, `Game` tendría que inventarlos en código, que CLAUDE.md prohíbe. Esta historia los pone en `data/game/controls/` para que la 019b-2 los convierta.

**Especificación**: `docs/10-sistemas/interfaz/camara-y-controles/especificacion.md` (estado: aprobado), parámetros de gestos
**Pruebas**: `docs/10-sistemas/interfaz/camara-y-controles/pruebas.md` (estado: borrador)
**Requisitos**: TR-render-001
**ADR**: ADR-0011 (estado: aprobado); ADR-0026 (identificadores en inglés, aprobado)
**Versión del ADR**: ADR-0011 vigente
**Ensamblado**: Content
**APIs de Godot**: ninguna
**Reglas del manifiesto (esta capa)**: valores de diseño en `data/`; los datos de presentación quedan fuera del hash del contenido (como `controls`).

## Criterios de aceptación
- [ ] CA-H019b-8a: `controls.jsonc` declara `drag_threshold_px` y `double_click_interval_s` (con unidad y `x-flow: false` el segundo, por la regla de datos); el esquema los exige y los valida (positivos); `ControlsData` los expone. `[PREGUNTA: aplicada la recomendada: valores por defecto 6 px y 0,35 s, los de uso común; los confirma el usuario al revisar; la especificación de cámara y controles no fija cifra]`
- [ ] CA-H019b-8b: un valor no positivo o ausente falla la carga con un diagnóstico que nombra el campo.
- [ ] CA-H019b-8c: cambiar los valores no cambia el hash del contenido (los controles ya están fuera de él; test existente `Controls_StayOutOfTheHashOfTheData` sigue en verde).

## Notas de implementación
- Los tests viven en `tests/Presentation.Tests/Input/ControlsDataTests.cs` (el patrón `Rewrite` ya existe).
- No se toca `Presentation`: `GestureSettings` sigue igual; la conversión es de la 019b-2.

## Fuera de alcance
- La conversión a `GestureSettings`, `ActionCatalogue` y `InputBinding` (019b-2), la cámara en pantalla (019b-3).

## Archivos
- data/game/controls/controls.jsonc
- data/game/controls/controls.schema.json
- src/Content/ControlsBinding.cs

3 archivos de producción, recontados el 2026-12-18. Tests (no cuentan): `tests/Presentation.Tests/Input/ControlsDataTests.cs`.
**Hash**: no toca simulación ni el hash del contenido; el del día 1 12:00 no cambia. Sin soak.

## Casos de prueba
N/A — implementar contra los criterios de aceptación (tests de datos).

## Evidencias
**Tipo**: Datos · **Exigido**: tests antes que la implementación (firma compila, aserción falla); validación del esquema.
**Fallo inicial**: (lo rellena /dev-story; no vale «no compila»)
**Verde final**: (lo rellena /dev-story)

## Dependencias
- Depende de: nada abierto (018 hecha: `GestureRecognizer`).
- Desbloquea: [019b-2](historia-019b-2-conversion-de-datos-y-controlador-de-camara.md).
- Cadena posible: la misma sesión puede hacer 019b-1 y 019b-2 seguidas (`.claude/rules/sesiones.md`, «Cadenas de historias»).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
