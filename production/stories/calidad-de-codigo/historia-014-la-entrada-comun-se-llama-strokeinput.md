# Historia 014: La entrada común de trazos se llama StrokeInput

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-H7)
> **Estado**: Bloqueada (011)
> **Capa**: Presentación
> **Tipo**: Lógica (refactor puro)
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: `RoadToolInput` recibe los clics de caminos, terreno y acequias. El nombre engaña.
**Qué hace**: cambia el nombre de la clase y del archivo. Nada más.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0011 y ADR-0026 (aprobados) · **Ensamblado**: Presentation y Game · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H014-1: `RoadToolInput` no aparece en `src/` ni en `tests/`; los archivos de test que lo llevan en el nombre también cambian.
- [ ] CA-H014-2: sin cambio de comportamiento: batería rápida en verde; en los tests solo cambia el nombre.
- [ ] CA-H014-3: commits solo `refactor(...)`, con `git mv` para conservar el historial; build sin warnings y `dotnet format --verify-no-changes`.

## Archivos
Contados sobre el código (2027-01-01), 5 de producción:
- src/Presentation/Tools/StrokeInput.cs (antes `RoadToolInput.cs`)
- src/Presentation/Tools/PlanGhost.cs
- src/Game/Tools/RoadToolNode.cs
- src/Game/Tools/TerrainToolNode.cs
- src/Game/Tools/DitchToolNode.cs

Tras la 011, los nodos pueden nombrarlo menos: se vuelve a contar.

## Fuera de alcance
`PlanConfirmation` (010) y el `PlanEdge` de la malla (038).

## Dependencias
Depende de: 011. En serie con herramientas 162, 162-2 y 160.

## Evidencias
**Exigido**: los tests existentes en verde antes y después.
**Fallo inicial**: N/A (refactor puro, sin comportamiento nuevo)
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Refactor: sin test nuevo.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
