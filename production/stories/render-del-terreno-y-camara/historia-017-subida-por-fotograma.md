# Historia 017: Subida de las ediciones del terreno con tope

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Lista (permisos de la historia 016)
> **Capa**: Presentación
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/render-del-terreno-y-camara-017-subida-por-fotograma
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-11

## Contexto
**Condición previa**: permisos de la historia 016.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), «Pendiente de arquitectura» (envío al render)
**Pruebas**: criterios de validación 2 y 3b de ADR-0017
**Requisitos**: TR-terra-001, TR-render-002
**ADR**: ADR-0017 (estado: aprobado), D3; ADR-0010 (estado: aprobado), D4
**Resumen del ADR**: cada fotograma se toman de `UploadScheduler` los trozos sucios, se escriben y se hace una sola actualización por mapa.
**Versión del ADR**: ADR-0017 2026-12-07 · ADR-0010 2026-12-01
**Ensamblado**: Game
**APIs de Godot**: las del adaptador
**Reglas del manifiesto (esta capa)**:
- Obligatorio: los dos topes; ningún trozo sucio se descarta; una `CommitUploads` por fotograma.
- Prohibido: retener una publicación tras `Release`; calcular reglas en `Game`.
- Límite: subidas ≤ 2 ms de CPU por fotograma (p99).

## Criterios de aceptación
- [ ] GIVEN trozos sucios THEN cada fotograma se suben como mucho 2 regiones y 32 trozos, y todos terminan subiéndose.
- [ ] GIVEN el `FullSnapshot` THEN se sube por regiones enteras, fuera del tope.
- [ ] Medición: 32 trozos en 2 regiones ≤ 2 ms de CPU en p99 (informe).
- [ ] Captura de una obra grande de prueba que llega a lo largo de varios fotogramas sin huecos.

## Notas de implementación
- La conversión de 0,1 mm a metros se hace al subir y solo ahí.
- `TerrainUploader` es quien suscribe `ViewMirror.ChunkApplied` y llama a `UploadScheduler.MarkDirty` (decisión 3 de publicacion-a-la-vista 016). Los dos topes llegan como datos ya cargados (015b): no lee `data/` (ADR-0029 D1).

## Fuera de alcance
- Teselas de camino (comparten tope, ADR-0017 D7).

## Archivos
- src/Game/Terrain/TerrainUploader.cs
- src/Game/Terrain/Terrain3DView.cs
- src/Game/Terrain/ITerrainView.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: medición y capturas en `production/informes/`.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/render-del-terreno-y-camara/historia-016-adaptador-de-terrain3d.md, production/stories/render-del-terreno-y-camara/historia-001-publicador-del-terreno.md y production/stories/publicacion-a-la-vista/historia-016-tope-de-subidas-al-render.md
- Desbloquea: historia 019 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
