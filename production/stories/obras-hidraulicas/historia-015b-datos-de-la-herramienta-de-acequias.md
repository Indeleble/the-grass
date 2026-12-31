# Historia 015b: Datos de la herramienta de acequias (pendiente máxima y perfil de entrada)

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`); extensión de trazado, reglas 28 y 32
> **Estado**: Lista
> **Capa**: Datos
> **Tipo**: Datos
> **Estimación**: S
> **Rama**: por asignar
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
- [ ] `max_ditch_slope_m_m` (0,05) en `data/game/tools/drawing.jsonc` con su esquema, cargado en `DrawingToolParameters` y fuera del hash. Test antes (aserción que falla: el parámetro llega a 0).
- [ ] Fuera de 0–0,05 se rechaza nombrando la clave; los dos extremos se aceptan; ausente, se rechaza.
- [ ] El valor sale de los datos: cambiado en `data/`, cambia el parámetro.
- [ ] Perfil `ditches_ditch` en `controls.jsonc`, con los contextos `global`, `camera` y `draw`. Test: el catálogo base lo trae con esos tres.
- [ ] No se añade tecla para abrir la herramienta: la especificación la deja para después, y mientras tanto se abre con el botón (016).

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
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
