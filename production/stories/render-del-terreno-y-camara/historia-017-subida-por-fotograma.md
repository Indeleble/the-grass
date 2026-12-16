# Historia 017: Subida de las ediciones del terreno con tope

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Implementada (revisada; capturas pendientes de la revisión del usuario)
> **Capa**: Presentación
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/render-del-terreno-y-camara-017-subida-por-fotograma
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-16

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
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~TerrainUploadPumpTests"` — 11 de 11 fallan con `System.NotImplementedException` en `TerrainUploadPump` (commit `979806d0`).
**Verde final** (lo rellena /dev-story): los 11 en verde (`e75fdb99`); rápidas de la solución: 1.434 de Presentation y 7.992 de Simulation, 0 fallos; `dotnet format --verify-no-changes` limpio; `Game` compila sin warnings. Sin carpetas con lentas tocadas. Soak N/A (no cambia la simulación).
**Criterios**: [x] tope de 2 regiones y 32 trozos, y todos terminan subiéndose — `TerrainUploadPumpTests` · [x] `FullSnapshot` fuera del tope — `Clear_*` para la bomba y, en Godot, 4 regiones en 430 ms sin nada pendiente después · [x] medición: p99 1,99 ms (sin margen) · [x] capturas de la obra de 144 trozos en 5 fotogramas. Informe y capturas: `production/informes/capturas/2026-12-16-render-017-medida.md`.
**Lo que no cuadraba**: el adaptador de la 016 no bajaba `edited` tras `update_maps`, así que cada fotograma volvía a subir todas las regiones (p99 16,71 ms). Corregido en `9717fa3a`, junto con pedir solo el mapa de alturas en las ediciones. **Desviación**: la corrección no tiene test automático que falle antes (`Presentation.Tests` no puede cargar Godot); su evidencia es la medición antes y después.
**Archivos, además de los previstos**: `src/Presentation/View/TerrainUploadPump.cs` (el reparto, para poder probarlo sin Godot; reclamado por la sesión).

## Revisión de código
Fecha: 2026-12-16 · Veredicto: APPROVED WITH SUGGESTIONS (autorrevisión con `/revisar-codigo`, misma sesión, sin subagentes) · Archivos: `TerrainUploadPump.cs`, `TerrainUploader.cs`, `ITerrainView.cs`, `Terrain3DView.cs`, `TerrainUploadPumpTests.cs`. Sin cambios obligatorios.
1. `CommitUploads` pide solo el mapa de alturas, que es lo único que se escribe hoy — Consecuencia: cuando se suba el color por sustrato (ADR-0017 D3), las ediciones no cambiarían de color — Propuesta: deuda (disparador: la historia que escriba el mapa de color o suba la columna).
2. `TerrainUploader` exige llamar a `UploadSnapshot` tras aplicar cada `FullSnapshot` y antes del primer `UploadFrame` — Consecuencia: sin ello, `UploadFrame` lanza en una partida nueva y una carga a media partida sube el mapa con tope — Propuesta: deuda (disparador: render 019, que lo conecta).
3. El p99 medido es 1,99 ms con un límite de 2, en una sola pasada Debug — Consecuencia: un equipo o una escena algo más cargados incumplen el presupuesto — Propuesta: volver a medir en la escena del valle (render 019).

## Dependencias
- Depende de: production/stories/render-del-terreno-y-camara/historia-016-adaptador-de-terrain3d.md, production/stories/render-del-terreno-y-camara/historia-001-publicador-del-terreno.md y production/stories/publicacion-a-la-vista/historia-016-tope-de-subidas-al-render.md
- Desbloquea: historia 019 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
