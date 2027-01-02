# Historia 039: Partir Walls

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-H4)
> **Estado**: Implementada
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
- [x] CA-H039-1: `Walls.cs` queda con `Walls`; los datos, en `Wall.cs`; `WallPlan`, en `WallPlan.cs`.
- [x] CA-H039-2: sin cambio de comportamiento: batería rápida y lentas de `World` en verde antes y después, sin tocar ningún test; SimCli día 1 12:00 con el mismo hash que `main`.
- [x] CA-H039-3: commits solo `refactor(...)`; build sin warnings y `dotnet format --verify-no-changes`.

## Archivos
Contados sobre el código (2027-01-01), 3 de producción (`src/Simulation/World/Terraforming/`):
- Walls.cs
- Wall.cs (nuevo)
- WallPlan.cs (nuevo)

De test: `tests/Simulation.Tests/Architecture/folder-cycles-baseline.txt` (tres cifras; ver «Decisiones propias»).

## Fuera de alcance
Acortar métodos.

## Dependencias
Espera a `r1330-escalon` (reclama la carpeta). En serie con 019 a 022 y 053 y con las que tocan `Walls.cs`: acequias 026 y 038 y terraformación 030-2 a 038.

## Evidencias
**Exigido**: los tests existentes en verde y el hash.
**Fallo inicial**: N/A (refactor puro, sin comportamiento nuevo)
**Verde final** (2027-01-02):
- Rápidas (`Category!=Slow`, Debug): 12.871 pasan y 0 fallan, antes y después.
- Lentas en Release: `World`, 9 de 9 antes; `World` y `Architecture`, 15 de 15 después.
- SimCli Release, `--seed 1 --days 1`, igual antes y después: 12:00 `535b9d6f9013378b`, 24:00 `4196cf8193ad2ac0`.
- Build sin warnings y `dotnet format --verify-no-changes` sin cambios. Sin contar `using`, `namespace` y líneas en blanco, los tres archivos tienen las mismas líneas que el `Walls.cs` anterior.

**Deuda**: ninguna EXACTA. De la carpeta, TD-503 y TD-511 son de acopios y esta historia no cumple su disparador.

**Decisiones propias**:
- [PREGUNTA: aplicada la recomendada, subir tres cifras de `folder-cycles-baseline.txt`] El test cuenta archivos por carpeta, y al partir uno en tres sube la cuenta con los mismos usos: `World/Terraforming` -> `Entities` 11 a 12, `Geometry` 16 a 18 y `World/Terrain` 56 a 58. CA-H039-1 no se puede cumplir sin ello. Ningún archivo `.cs` de test cambia.
- `Walls.cs` pierde `using System.Linq`, que ya solo usaba `WallPlan`.

## Revisión de código
Autorrevisión de la sesión (2027-01-02): sin defectos. Premisas sin hallazgos. Los métodos largos ya apuntados en `size-baseline.txt` siguen igual (acortarlos queda fuera de alcance). Falta la revisión independiente previa a la integración.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Refactor: sin test nuevo.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
