# Historia 028c: Los rótulos del plano se leen a cualquier distancia

> **Épica**: textos-traducibles · **Estado**: En curso · **Capa**: Presentación · **Tipo**: Visual · **Estimación**: XS
> **Origen**: hallazgo H2 de `previa-r871-textos-028.md` (anterior a la 028). **Paga**: sin TD (hallazgo)
> **Especificación**: `docs/10-sistemas/interfaz/idioma-y-textos/especificacion.md` (aprobada) · **ADR**: ADR-0027 (aprobado)
> **Cambia la simulación**: no. **Visible**: sí.

## Defecto comprobado en el código
- `Game/Tools/PlanDrawing.cs` (`NewLabel`) crea los rótulos del plano («pendiente», clase y motivos) con tamaño en metros (`label_pixel_size_m`): encogen con la distancia y desde la altura habitual no se leen.

## Criterios de aceptación
- [ ] CA-H028c-1: `plan_view.label_pixel_size_ratio` se lee de `data/`. (`BaseData_PlanView_HasTheStartingValues`)
- [ ] CA-H028c-2: un valor fuera de rango se rechaza nombrando el campo. (`Load_InvalidPlanViewField_IsRejectedNamingIt`)
- [ ] CA-H028c-3: los rótulos del plano mantienen su tamaño en pantalla y se leen de cerca y de lejos. Sin test (nodo de Godot): captura.
- [ ] CA-H028c-4: las líneas de un rótulo y los rótulos vecinos no se solapan en la captura.

## Archivos (4)
`Content/PlanViewParameters.cs`, `data/game/tools/drawing.jsonc`, `data/game/tools/drawing.schema.json`, `Game/Tools/PlanDrawing.cs`.

## Datos
`label_pixel_size_m` (0,02, metros) se sustituye por `label_pixel_size_ratio` (0,0005, el mismo que el aviso de la zanja). Es un archivo de presentación del juego base; `schema_version` sigue en 1 (sin partidas guardadas ni mods publicados que lo usen).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
