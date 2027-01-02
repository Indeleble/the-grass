# Historia 039: Partir Walls

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-H4)
> **Estado**: En curso
> **Capa**: Funcionalidad
> **Tipo**: Lógica (refactor puro)
> **Estimación**: S
> **Rama**: sesion/r1387-calidad-039
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-02

## Contexto
**Origen**: `Walls.cs` tiene 511 líneas y 9 tipos: los datos de un muro, el registro `Walls` (`:132`) y el cálculo `WallPlan` (`:403`).
**Qué hace**: cada grupo a su archivo, sin cambiar ni una línea de código ni de firma.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0008 (aprobado) · **Ensamblado**: Simulation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H039-1: `Walls.cs` queda con `Walls`; los datos, en `Wall.cs`; `WallPlan`, en `WallPlan.cs`.
- [ ] CA-H039-2: sin cambio de comportamiento: batería rápida y lentas de `World` en verde antes y después, sin tocar ningún test; SimCli día 1 12:00 con el mismo hash que `main`.
- [ ] CA-H039-3: commits solo `refactor(...)`; build sin warnings y `dotnet format --verify-no-changes`.

## Archivos
Contados sobre el código (2027-01-01), 3 de producción (`src/Simulation/World/Terraforming/`):
- Walls.cs
- Wall.cs (nuevo)
- WallPlan.cs (nuevo)

## Fuera de alcance
Acortar métodos.

## Dependencias
Espera a `r1330-escalon` (reclama la carpeta). En serie con 019 a 022 y 053 y con las que tocan `Walls.cs`: acequias 026 y 038 y terraformación 030-2 a 038.

## Evidencias
**Exigido**: los tests existentes en verde y el hash.
**Fallo inicial**: N/A (refactor puro, sin comportamiento nuevo)
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Refactor: sin test nuevo.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
