# Historia 042: Los parámetros del imán y de las guías, en datos

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Bloqueada (permiso del usuario para la carpeta nueva `data/game/tools/`, CLAUDE.md «Antes de crear … carpeta nueva: pregunta»)
> **Capa**: Base (datos de presentación)
> **Tipo**: Datos
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-19

## Contexto
**Origen**: análisis `production/informes/revisiones/analisis-caminos-2026-12-19.md`. Ningún parámetro de la regla 11 está en `data/` (búsqueda en `a79dbf7d`: ni imán ni guías). Van todos juntos para que el imán (043) y las guías (049) no abran cada una su archivo.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), Parámetros: `distancia_iman_px` (12; 4–40), `distancia_iman_max_m` (5; 2–20, ≥ `separacion_nodos_min_m`), `metros_por_pixel_max_trazado` (1; 0,2–5), `paso_angulo_grados` (15; 1–45), `paso_distancia_guia_m` (1; 0,1–10), `captura_angulo_automatica_grados` (4; 0–10, 0 = desactivada), `longitud_visible_guia_m` (40; 10–100), `activacion_automatica_perpendicular` (sí).
**Prototipo**: `prototypes/alineacion-trazado/INFORME.md`, cambio propuesto 3 (los mismos parámetros).
**ADR**: ADR-0007 (aprobado): datos con esquema y validación al arrancar; ADR-0016 (aprobado) D10 (las guías y el imán usan sus parámetros de `data/`).
**Ensamblado**: Content

## Criterios de aceptación
- [ ] CA-H042-1: `data/game/tools/drawing.jsonc` (con `schema_version`) trae los ocho valores con unidad en el nombre: `magnet_distance_px`, `magnet_max_distance_m`, `join_max_metres_per_pixel`, `guide_angle_step_degrees`, `guide_distance_step_m`, `guide_auto_capture_degrees`, `guide_visible_length_m`, `guide_auto_perpendicular`. `[PREGUNTA: aplicada la recomendada: nombres en inglés británico por ADR-0026; por confirmar con el glosario]`
- [ ] CA-H042-2: el esquema exige los rangos de la especificación; un valor fuera de rango o `magnet_max_distance_m` menor que la separación mínima de nodos del tipo de camino hace fallar la carga nombrando el parámetro. Test antes que la implementación.
- [ ] CA-H042-3: `Content` los convierte a una estructura tipada (nombre provisional `DrawingToolParameters`) que lee la herramienta; el test de datos de la base comprueba los valores de la especificación.

## Archivos
Producción: 4, recontados contra `a79dbf7d`.
- data/game/tools/drawing.jsonc (nuevo, carpeta nueva)
- data/game/tools/drawing.schema.json (nuevo)
- src/Content/DrawingToolBinding.cs (nuevo)
- src/Content/BaseGameContent.cs (lo registra y lo expone)

`[PREGUNTA: aplicada la recomendada: archivo propio en data/game/tools/, como camera y controls, en vez de mezclarlo con controls.jsonc, que es de teclas]`

## Dependencias
- Depende de: permiso de carpeta. Desbloquea: 043 y 049.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A: datos de presentación, fuera del hash; pasar las lentas de `Content`.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
