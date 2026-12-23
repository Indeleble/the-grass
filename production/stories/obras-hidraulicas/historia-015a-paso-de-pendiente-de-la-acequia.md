# Historia 015a: Paso de pendiente de la acequia en los parámetros de la herramienta

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`); extensión de trazado, regla 31
> **Estado**: Lista
> **Capa**: Datos
> **Tipo**: Datos
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-23 (r685: partida de la 015 por la revisión previa)

## Contexto
**Origen**: la 015 necesita `ditch_slope_step_m_m` y tocarlo suma 3 archivos a los 5 de la 015. Se separa aquí.
**Especificación**: `interfaz/herramientas-de-trazado/extension.md` (aprobada), regla 31.
**ADR**: ADR-0016 (aprobado), D3.
**Ensamblados**: Presentation y datos · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] `ditch_slope_step_m_m` en `data/game/tools/drawing.jsonc` con su esquema, cargado en `DrawingToolBinding` y fuera del hash. Test antes (aserción que falla: el binding no expone el paso de pendiente; un valor ≤ 0 se rechaza al validar).
- [ ] El valor sale de los datos, no del código.

## Archivos
Producción: 3 (≤ 5).
- data/game/tools/drawing.jsonc
- su esquema (el que valida `drawing.jsonc`; se localiza al empezar)
- `DrawingToolBinding` (se localiza con Grep al empezar)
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

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
