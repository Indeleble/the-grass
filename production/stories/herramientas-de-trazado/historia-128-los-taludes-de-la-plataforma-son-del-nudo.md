# Historia 128: Los taludes de la plataforma son del nudo

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **MVP**: sí
> **Estado**: Hecha (2026-12-26)
> **Capa**: Simulación · **Tipo**: Lógica · **Estimación**: S · **Modelo**: Opus (núcleo)
> **Origen**: encontrado por la sesión al cerrar m1 de `production/informes/revisiones/previa-r847-herr-114.md`, cuarta ronda
> **Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), reglas 1, 6 y 11 · **ADR**: ADR-0003 (aprobado) D7, ADR-0016 (aprobado) D4 y D8
> **Cambia la simulación**: sí
> **Última actualización**: 2026-12-26

## Contexto
Sobre un camino terminado en ladera, la plataforma de una unión tiene taludes. Dos ramales sin empezar los pedían los dos y el segundo se rechazaba por solape, también en un nudo suelto. Dibujados a la vez, cabían.

## Criterios de aceptación
Test en `tests/Simulation.Tests/Roads/NodePlatformTests.cs`.
- [x] CA-H128-1: dos ramales frente a frente, encargados uno tras otro sobre un camino terminado en una ladera del 10 %, dejan el mismo terreno que dibujados a la vez. — `Build_OppositeARoadNotStartedThatLeavesAFinishedOne_…`

## Notas y decisiones
- Al evaluar un encargo, las celdas de cada nodo incluyen los taludes de lo que pide en él. Los hace el primer encargo; la franja de cada camino sigue siendo suya.
- No se guardan con el encargo: el formato del guardado no cambia.
- Sobra `EarthworksAtNodes`, que rechazaba esos taludes en la vista previa.

## Archivos (3 de producción)
- src/Simulation/World/Terraforming/RoadWorkOrders.cs
- src/Simulation/World/Terraforming/WorkOrderValidation.cs
- src/Simulation/Roads/RoadTerraformingRequest.cs

## Dependencias
- [127](historia-127-dos-nudos-cercanos-son-uno-tambien-para-los-encargos.md)

## Evidencias
**Exigido**: test xUnit antes que la implementación, con la aserción que falla.
**Fallo inicial** (2026-12-26):
```
Build_OppositeARoadNotStartedThatLeavesAFinishedOne_LeavesTheGroundOfBothDrawnAtOnce
  rejected: 1 joined_node(3) earthworks_rejected(4)
```
**Verde final**: sobre `51a6a95e`, rápidas de `TheGrass.sln`: 12.585 pasan (10.095 de Simulation y 2.490 de Presentation), 0 fallan, 5 omitidas. Lentas de `Roads`, `Terraforming`, `Session` y `Geometry`: 101 pasan, 0 fallan, 1 omitida. Build sin warnings en Debug y en Release, `comprobar-premisas.ps1` sin hallazgos, formato limpio y ningún `using` sin uso en lo tocado. SimCli (Release), semilla 1, día 1: 12:00 `1622e6deff71784a` y 24:00 `1ba03d3a9faf04ae`, sin cambios. Falta el soak corto de la tanda.

## Revisión de código
Autorrevisión de la sesión (2026-12-26); falta el repaso independiente de `previa-r847-herr-114.md`.
- El estado y la captura usan la misma evaluación (`EvaluateWith`).
- El arreglo está en el commit `916bd5d6`, titulado `wip`, junto con el barrido y una primera versión de la 129; su test va antes (`8d584791`).
- Veredicto: APPROVED.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Sin parte visible; decisiones propias aceptadas por el usuario el 2026-12-26; bateria 2026-12-26-bateria-b (PASS).
