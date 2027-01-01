# Historia 038: Partir PlanPieceMesh

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-H4 y Q-H7)
> **Estado**: Lista
> **Capa**: Presentación
> **Tipo**: Lógica (refactor puro)
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: `PlanPieceMesh.cs` tiene 619 líneas y 12 tipos: datos, caché, constructor de malla y corte en triángulos. También declara `InternalsVisibleTo` del ensamblado (`:10`), donde nadie lo buscaría.
**Qué hace**: cada grupo a su archivo. El `PlanEdge` de la malla pasa a llamarse `MeshEdge`, porque `Roads` tiene otro `PlanEdge`.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0011 (aprobado) · **Ensamblado**: Presentation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H038-1: los datos de la malla, `PlanMeshBuilder` y el corte en triángulos (`EarCutting`, `EarCutter`, `PlanPointGrid`) están en su archivo; `PlanPieceMesh.cs` se queda con `PlanPieceMesh` y `PlanMeshCache`.
- [ ] CA-H038-2: `InternalsVisibleTo` está en `Presentation.csproj`.
- [ ] CA-H038-3: `PlanEdge` ya no existe en Presentation. Si `MeshEdge` obliga a tocar más de 6 archivos, se deja para otra ficha y se dice.
- [ ] CA-H038-4: sin cambio de comportamiento: `Presentation.Tests` en verde antes y después, sin tocar aserciones; `PlanTriangulationSpeedTests`, a solas, en el mismo tiempo que `main`.
- [ ] CA-H038-5: commits solo `refactor(...)`; el movimiento, aparte del cambio de nombre.

## Archivos
Contados sobre el código (2027-01-01), 5 de producción:
- src/Presentation/Tools/PlanPieceMesh.cs
- src/Presentation/Tools/PlanMesh.cs (nuevo: los registros de datos)
- src/Presentation/Tools/PlanMeshBuilder.cs (nuevo)
- src/Presentation/Tools/EarCutting.cs (nuevo)
- src/Presentation/Presentation.csproj

## Fuera de alcance
Cambiar el algoritmo.

## Dependencias
Ninguna. En serie con herramientas 076, que toca `PlanPieceMesh`.

## Evidencias
**Exigido**: los tests existentes en verde antes y después.
**Fallo inicial**: N/A (refactor puro, sin comportamiento nuevo)
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Refactor: sin test nuevo.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
