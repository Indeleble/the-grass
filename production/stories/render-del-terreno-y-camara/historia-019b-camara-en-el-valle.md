# Historia 019b: La cámara en el valle

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Partida en 019b-1 a 019b-4 (2026-12-18); no se ejecuta, este archivo queda como índice
> **Capa**: Presentación
> **Tipo**: Visual
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-18

## Contexto
Parte 2 de 3 de la [019](historia-019-escena-del-valle.md): la cámara fija de la 019a pasa a ser la de órbita de `Presentation`, movida con los controles. Condición previa: permiso P-S para `src/Game/Valley/` (concedido el 2026-12-17, D128).

**Especificación**: [cámara y controles](../../../docs/10-sistemas/interfaz/camara-y-controles/especificacion.md) (estado: aprobado), reglas 1–7 y requisitos visuales
**ADR**: ADR-0011, ADR-0017 (D6) y ADR-0029 (D1), aprobados

## Partes

| Parte | Qué hace | Tipo | Archivos de producción | Estado | Depende de |
|---|---|---|---|---|---|
| [019b-1](historia-019b-1-umbrales-de-los-gestos-en-datos.md) | `drag_threshold_px` y `double_click_interval_s` en `data/game/controls/` | Datos | 3 | Lista | — |
| [019b-2](historia-019b-2-conversion-de-datos-y-controlador-de-camara.md) | Conversión de datos a `Presentation`, acciones a movimientos y controlador de cámara (sin Godot, TDD) | Lógica | 4 | Bloqueada | 019b-1 |
| [019b-3](historia-019b-3-camara-en-pantalla.md) | `CameraNode`, `PivotMarker`, `ValleyView` y `Valley.tscn`: la cámara se ve y se mueve (CA-H019b-1, 2, 3, 4, 6 y 7) | Visual | 4 | Bloqueada | 019b-2 |
| [019b-4](historia-019b-4-recorte-vertical-del-relieve.md) | Recorte vertical del relieve con la cámara real (CA-H019b-5) | Visual | 0–1 | Bloqueada | 019b-3 |

Orden: 019b-1 → 019b-2 → 019b-3 → 019b-4, en serie. 019b-1 y 019b-2 pueden ir en la misma sesión (cadena de dos, `sesiones.md`).

## Por qué así
Una sesión que leyó la ficha contra el código de `main` el 2026-12-18 paró sin escribir (práctica 1 de épica: se parte en la ficha). Comprobado:
- `Presentation.csproj` no referencia `Content`: la conversión de `CameraParameters` → `CameraSettings` y de `ControlsData` → `ActionCatalogue`/`InputBinding`/`GestureSettings` la hace `Game`; hoy solo la hacen los tests (`CameraDataTests.SettingsOf`, `ControlsDataTests.CatalogueOf/BindingsOf`).
- No hay código que pase de acciones (`pan_forward`…) a `CameraMoves`.
- `CameraGestures` y `CameraConstraints` exigen `IWaterSurfaceView` (ya existe `WaterCeilingMirror`, sin publicar hasta render 026), `TerrainPicker`, `IGestureContext`, `IActionConditions` e `IRealTimeSource`.
- **Hallazgo nuevo**: `GestureSettings` (umbral de arrastre, intervalo de doble clic) no tiene origen en `data/` ni en `ControlsData`. De ahí la 019b-1.
- Con todo, la ficha original pasaba de 5 archivos de producción; la partición deja 3, 4, 4 y 0–1.

## Reparto de los criterios de la 019b original
CA-H019b-1, 2, 3, 4, 6 y 7 → 019b-3 · CA-H019b-5 → 019b-4 · nuevos: CA-H019b-8 (019b-1) y CA-H019b-9 y 10 (019b-2).
