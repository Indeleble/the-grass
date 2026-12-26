# Historia 039b: La línea de visión corta en el borde del mapa y deriva su paso de la celda

> **Épica**: render-del-terreno-y-camara · **Estado**: En curso · **Capa**: Presentación · **Tipo**: Lógica · **Estimación**: S
> **Origen**: criterio CA-H039-2 (menor 4 de `2026-12-19-render-hecho-revision-independiente.md`, r363), que la 039 no pudo hacer: con el código actual tocaba 7 archivos de producción en total (recuento de la sesión r423). `LineOfSight` (`:20`, `:45-54`) recorre a 1 m fijo y no corta en el borde del mapa.
> **Especificación**: `interfaz/camara-y-controles` (aprobada) · **ADR**: ADR-0017 (aprobado)

## Criterios de aceptación
- [ ] CA-H039b-1: `LineOfSight` corta el recorrido en el borde del mapa (como `TerrainPicker.ClipToSide`) y deriva el paso de `CellSideMetres / 2` en vez de 1 m fijo.
- [ ] CA-H039b-2: el resultado dentro del mapa es el mismo que antes (test de equivalencia en varios ángulos) y el número de muestras baja fuera del borde.
- [ ] CA-H039b-3: el lado de la celda llega a `LineOfSight` por `CameraConstraints` desde el `TerrainHeightLayout` (hoy `CameraConstraints` tiene `mapSizeM` pero no el lado de celda, y `TerrainHeightSampler` no expone el layout); sin números de diseño nuevos en el código.

## Archivos
Producción: 3 (`src/Presentation/Camera/LineOfSight.cs`, `CameraConstraints.cs`, `src/Presentation/View/TerrainHeightSampler.cs`; busca las rutas reales). Los tests no cuentan. Recontar contra `main`.

## Dependencias
Depende de: 039 (para no pisar `CameraController`/`CameraNode`). Registro: `hallazgos-abiertos.md` (r363, menor 4).

## Evidencias
**Fallo inicial** (2026-12-26, `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~LineOfSightEdgeTests"`): 7 fallan, 9 pasan (los 8 de equivalencia y el paso de 1 m con celdas de 2 m son de caracterización).
```
TheWalk_EndsAtTheEdgeOfTheMap (5 casos): Assert.InRange() Failure · Range: (0 - 1) · Actual: 31 (30 en diagonal)
TheWalk_StepsHalfACell(512, 8): Expected: 8 · Actual: 1
TheWalk_StepsHalfACell(32, 0,5): Expected: 0,5 · Actual: 1
```

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: la equivalencia se prueba con tests)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
