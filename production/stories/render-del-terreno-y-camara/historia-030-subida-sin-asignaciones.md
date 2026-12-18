# Historia 030: Subida del terreno sin asignaciones

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: En curso
> **Capa**: Presentación
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: sesion/r263-render-030-sin-asignacion
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-18

## Contexto
La [017](historia-017-subida-por-fotograma.md) no cumple su límite de ≤ 2 ms en p99 de `TerrainUploader.UploadFrame` (2,9 a 3,4 ms en Debug y en Release). El diagnóstico del 2026-12-18 ([medida](../../informes/capturas/2026-12-16-render-017-medida.md), «Release y diagnóstico de la cola») atribuye la cola al recolector de gen0: `UploadFrame` asigna 3 504 B por fotograma. Autorizada por el usuario el 2026-12-18. Bloquea el CA-H019a-0 de la [019a](historia-019a-valle-en-pantalla.md).

**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), «Pendiente de arquitectura» (envío al render)
**Pruebas**: criterio de validación 2 de ADR-0017
**Requisitos**: TR-terra-001, TR-render-002
**ADR**: ADR-0017 (estado: aprobado), D3
**Resumen del ADR**: cada fotograma se suben como mucho 2 regiones y 32 trozos, con una sola actualización por mapa y ≤ 2 ms de CPU en p99.
**Versión del ADR**: ADR-0017 2026-12-07
**Ensamblado**: Game (y Presentation solo si hiciera falta el planificador)
**APIs de Godot**: `GodotObject.Set`/`Call` con `StringName` y `Variant[]` guardados en campos
**Reglas del manifiesto (esta capa)**:
- Obligatorio: no se reserva memoria por fotograma (`.claude/rules/game.md`); los dos topes; una `CommitUploads` por fotograma.
- Prohibido: reglas en `Game`; rebajar el límite de 2 ms.
- Límite: subidas ≤ 2 ms de CPU por fotograma (p99).

## Criterios de aceptación
- [ ] CA-H030-1: en régimen estable, `TerrainUploader.UploadFrame` asigna **0 B por fotograma** (medido con `GC.GetAllocatedBytesForCurrentThread()` alrededor de la llamada, en los 600 fotogramas de la escena de medida: 2048 × 2048 celdas de 2 m, 4 regiones, topes 2 regiones y 32 trozos, 32 trozos editados por fotograma). Antes: 3 504 B.
- [ ] CA-H030-2: en esos 600 fotogramas, las recolecciones de gen0 dentro del tramo cronometrado (`GC.CollectionCount(0)` antes y después) son 0.
- [ ] CA-H030-3: el camino que no es de Godot (`TerrainUploadPump` y `UploadScheduler`) asigna 0 B en 600 fotogramas con la forma de la escena medida. Test xUnit en `Presentation.Tests`.
- [ ] CA-H030-4: remedida en Release, tres pasadas: p50, p99, máx., B por fotograma y recolecciones dentro, en la sección «Tras la 030» del informe de la medida. Si las tres cumplen ≤ 2 ms en p99, se marca el CA-H019a-0. Si no, el límite no se toca: se informa con la medida y una propuesta.

## Notas de implementación
- Lo mínimo que consiga el límite: no se rehace el diseño de la subida.
- El origen de cada asignación se busca con un perfil por llamada, no se supone.
- El planificador solo se toca si, sin recolecciones, el p99 sigue sobre 2 ms.

## Fuera de alcance
- Compilación exportada (el motor de la medida es el del editor).
- La ordenación por inserción de `TakeChunksOf` con miles de trozos sucios (punto B de la revisión r207 de la 017).

## Archivos
- src/Game/Terrain/Terrain3DView.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: medición en `production/informes/capturas/`.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: [017](historia-017-subida-por-fotograma.md)
- Desbloquea: CA-H019a-0 de la [019a](historia-019a-valle-en-pantalla.md)

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
