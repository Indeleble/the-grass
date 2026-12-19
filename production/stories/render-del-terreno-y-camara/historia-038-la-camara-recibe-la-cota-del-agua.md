# Historia 038: La cámara recibe la cota del agua y elige el suelo bajo el cursor

> **Épica**: render-del-terreno-y-camara · **Estado**: Lista (debe ir antes o junto a la 026 de render, que dibuja la lámina) · **Capa**: Presentación · **Tipo**: Integración · **Estimación**: S
> **Origen**: hallazgos 1 y 2 (medios) de `2026-12-19-render-hecho-revision-independiente.md` (r363). (1) `CameraNode.cs:44-46` crea `WaterCeilingMirror` y no lo guarda; nadie llama a `WaterCeilingMirror.Apply` (`ValleyTerrainFeed.cs:93` solo aplica la publicación al relieve y al sustrato): las reglas «nunca bajo el agua» no actúan en el juego y ninguna ficha lo tiene asignado. (2) `CameraGestures.cs:254-263` (`GroundUnder`) usa `IWaterSurfaceView.SurfaceHeightAt`, que devuelve la mayor de 3 × 3 trozos (`WaterCeilingMirror.cs:38-56`): un techo, no la superficie bajo el cursor.
> **Especificación**: `interfaz/camara-y-controles` (aprobada), reglas 1 y 5 · **ADR**: ADR-0017 D12 (aprobado)

## Criterios de aceptación
- [ ] CA-H038-1: el valle aplica cada publicación también al `WaterCeilingMirror` de la cámara; test del feed: tras una publicación con cota, `SurfaceHeightAt` la da (hoy no la recibe nunca).
- [ ] CA-H038-2: el puerto separa el techo (`CeilingAt`, para `LineOfSight`) de la superficie bajo un punto (`SurfaceAt`, la del trozo propio, o nula mientras no haya agua por celda); `GroundUnder` usa la segunda.
- [ ] CA-H038-3: test de gestos: con agua más alta en un trozo vecino, el punto elegido por el arrastre, la rueda y la marca de la órbita está en el suelo, no flotando sobre la orilla.
- [ ] CA-H038-4: cerca de un embalse, `LowestPivotM` e `IsClear` ven la lámina y la cámara no baja por debajo (con el test que corresponda al espejo alimentado).

## Archivos
Producción: ≤ 5 por contar (`ValleyView.cs`/`CameraNode.cs`, `ValleyTerrainFeed.cs`, `IWaterSurfaceView`, `WaterCeilingMirror.cs`, `CameraGestures.cs`). Recontar contra `main`; si salen más de 5, partir (alimentar el espejo / separar techo y superficie).

## Dependencias
Depende de: 021, 011, 019b-3 (hechas). Antes de render 026 (lámina). Registro: `hallazgos-abiertos.md` (r363).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
