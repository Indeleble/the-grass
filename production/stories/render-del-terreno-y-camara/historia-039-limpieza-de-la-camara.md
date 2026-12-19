# Historia 039: Limpieza de la cámara: foco del ratón, línea de visión y «no_tool»

> **Épica**: render-del-terreno-y-camara · **Estado**: Lista · **Capa**: Presentación · **Tipo**: Lógica · **Estimación**: S
> **Origen**: menores 3, 4 y 8 de `2026-12-19-render-hecho-revision-independiente.md` (r363), agrupados por su recomendación.
> **Especificación**: `interfaz/camara-y-controles` (aprobada), caso límite de la línea 413 · **ADR**: ADR-0017

## Criterios de aceptación
- [ ] CA-H039-1 (3): `LoseFocus` y un evento nuevo de «ratón fuera de la ventana» ponen `_cursor = null` (`CameraController.cs:129-142`; `GodotInputAdapter.cs:78-92` atiende `NotificationWMMouseExit`); con `edge_scroll` activado la cámara deja de moverse al perder el foco. Test en `CameraControllerTests`, antes.
- [ ] CA-H039-2 (4): `LineOfSight` (`:20`, `:45-54`) corta el recorrido en el borde del mapa (como `TerrainPicker.ClipToSide`) y deriva el paso de `CellSideMetres / 2` en vez de 1 m fijo; el resultado dentro del mapa es el mismo (test de equivalencia en varios ángulos) y el número de muestras baja fuera del borde.
- [ ] CA-H039-3 (8): el identificador `"no_tool"` vive en un solo sitio (`CameraNode.cs:20` y `CameraController.cs:18`), con un test o una constante compartida que los obligue a coincidir.

## Archivos
Producción: ≤ 4 (`CameraController.cs`, `GodotInputAdapter.cs`, `LineOfSight.cs`, `CameraNode.cs`); tests no cuentan. Recontar contra `main`.

## Fuera de alcance (ver r363)
5 (sombreador: medir antes de decidir); 6 y 10 → criterios de la 036; 7 → deuda; 9 descartado hasta que exista la carga en sesión.

## Dependencias
Depende de: 011, 012, 013, 018 (hechas). Después de la 038 si comparten `CameraNode.cs`.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación; refactors aparte.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
