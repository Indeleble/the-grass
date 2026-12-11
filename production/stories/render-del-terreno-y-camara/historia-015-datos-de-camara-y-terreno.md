# Historia 015: Parámetros de cámara y del terreno dibujado en datos

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Lista (pide permiso)
> **Capa**: Presentación
> **Tipo**: Datos
> **Estimación**: M
> **Rama**: historia/render-del-terreno-y-camara-015-datos-de-camara-y-terreno
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-11

## Contexto
**Condición previa**: permiso del usuario para las carpetas `data/game/camera/` y `data/game/terrain_view/`.
**Especificación**: `docs/10-sistemas/interfaz/camara-y-controles/especificacion.md` (estado: aprobado), «Parámetros»
**Pruebas**: `docs/10-sistemas/interfaz/camara-y-controles/pruebas.md` (estado: borrador): CA-30e sobre los datos reales
**Requisitos**: TR-camara-003, TR-terra-001
**ADR**: ADR-0017 (estado: aprobado), D3 y «Propagaciones»
**Resumen del ADR**: topes de subida, colores por sustrato y parámetros de presentación en datos.
**Versión del ADR**: ADR-0017 2026-12-07
**Ensamblado**: Content (y `data/`)
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: esquema e IDs en inglés.
- Prohibido: parámetros de presentación en el código.
- Límite: `distancia_max_m` no es un parámetro (sale de F4).

## Criterios de aceptación
- [ ] Los valores iniciales de «Parámetros» de la cámara están en datos y cumplen su esquema.
- [ ] `terrain_upload_regions_per_frame_max` = 2 y `terrain_uploads_per_frame_max` = 32, y un color por cada sustrato definido en `data/world/substrates/`.
- [ ] GIVEN un sustrato sin color o un tope ≤ 0 THEN la carga falla nombrándolo.

## Notas de implementación
- `Content` no referencia `Presentation`: entrega registros propios y `Game` los convierte a `CameraSettings`.
- Los datos de publicacion-a-la-vista 016 (los dos topes) viven aquí.
- `[PREGUNTA: aplicada la recomendada: los colores van en datos de presentación aparte, no dentro de cada sustrato]`

## Fuera de alcance
- Los parámetros de seguimiento y modo adaptativo.

## Archivos
- data/game/camera/camera.jsonc
- data/game/camera/camera.schema.json
- data/game/terrain_view/terrain_view.jsonc
- data/game/terrain_view/terrain_view.schema.json
- src/Content/CameraBinding.cs
- src/Content/TerrainViewBinding.cs
- tests/Simulation.Tests/Content/ViewDataTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Datos · **Exigido**: test xUnit que carga los datos reales, escrito antes y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/render-del-terreno-y-camara/historia-007-ajustes-de-camara.md
- Desbloquea: historias 016 y 019 de esta épica y production/stories/publicacion-a-la-vista/historia-016-tope-de-subidas-al-render.md (sus datos)

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
