# Historia 045c: El agua pregunta a la acequia sin saber cómo se guarda su forma

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH2 («Vista»)
> **Estado**: Lista
> **Capa**: Presentación · **Tipo**: Visual (refactor de sombreadores) · **Estimación**: S
> **Origen**: partición de la [045](historia-045-el-terreno-talla-acequias-estrechas.md) (2027-01-01)
> **ADR**: ADR-0017 (aprobado), D5
> **Ensamblados**: Game (sombreadores)
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
Los sombreadores del agua leen los componentes del campo antiguo (`ditch_field(...).y`, `ditch_height(field)`, `ditch_depth_m()`, `ditch_sample_m`). Con el campo nuevo el talud va de la solera al terreno (AM4), así que la altura de la acequia necesita el suelo. Antes del cambio, el agua tiene que preguntar por funciones que no dependan de cómo es el campo.

## Criterios de aceptación
- [ ] Fuera de `ditch_field.gdshaderinc`, los tres sombreadores del agua no leen componentes del campo ni sus uniformes: llaman a funciones con el punto y el suelo (dentro de la acequia, solera, boca, hondo, margen).
- [ ] Capturas antes y después de una acequia con agua, su boca y un desborde: 0 píxeles distintos (las revisa el usuario).
- [ ] Revisión de `godot-shaders-specialist` antes de `Implementada`.

## Archivos (4 de producción)
- src/Game/Terrain/ditch_field.gdshaderinc
- src/Game/Water/ditch_water.gdshader
- src/Game/Water/water_look.gdshaderinc
- src/Game/Water/water_surface.gdshader

## Dependencias
- Depende de: nada. En serie con 017j (`ditch_field.gdshaderinc`). Desbloquea: 045d.

## Evidencias
**Fallo inicial**: N/A (presentación pura; refactor, commit aparte).
**Verde final** (lo rellena /dev-story):
**Capturas**:

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Sin test: sombreadores.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
