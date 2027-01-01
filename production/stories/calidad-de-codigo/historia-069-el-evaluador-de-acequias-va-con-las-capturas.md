# Historia 069: El evaluador de acequias va con las capturas

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-A1: A1g)
> **Estado**: Bloqueada (nota ADR-0016)
> **Capa**: Base
> **Tipo**: Lógica (refactor puro)
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2027-01-01
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: propuesta de la 036 (`production/informes/revisiones/propuesta-036-lectores-de-la-vista-previa-2027-01-01.md`). `DitchPlanEvaluator` lee la captura directamente y usa caminos, obras y terreno: está por encima de los sistemas.
**Qué hace**: nace `Preview/Captures` (carpeta autorizada por el usuario el 2027-01-01) con `DitchPlanEvaluator`. Es el primero porque nadie de `Preview` lo usa: se mueve de arriba abajo para que `Preview` nunca use `Preview/Captures`. `DitchPlanPreview` y `DitchTracePreview` se quedan en `Preview`, en su archivo.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0016 D8 y su nota de 2027-01-01 (por aprobar) · **Ensamblado**: Simulation, Content y Presentation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H069-1: `DitchPlanEvaluator` declara `TheGrass.Simulation.Preview.Captures`, igual que su carpeta; ningún archivo de `Preview/` usa esa carpeta y `Preview/Captures` no está en ningún círculo.
- [ ] CA-H069-2: las entradas de `DitchPlanEvaluator` en `size-baseline.txt` solo cambian de nombre; ninguna cifra sube.
- [ ] CA-H069-3: sin cambio de comportamiento: batería rápida y lentas de `Preview` y `HydraulicWorks` en verde antes y después, sin tocar aserciones (solo `using`); SimCli día 1 12:00 con el mismo hash que `main`.
- [ ] CA-H069-4: commits solo `refactor(...)`, con `git mv`.

## Archivos
Contados sobre el código (2027-01-01), 5 de producción:
- src/Simulation/Preview/Captures/DitchPlanEvaluator.cs (viene de `Preview/`)
- src/Simulation/Preview/DitchPlanPreview.cs (nuevo; sale de `DitchPlanEvaluator.cs`)
- src/Content/BaseGameContent.cs (`using`)
- src/Presentation/Tools/DitchPlanController.cs (`using`)
- src/Presentation/Tools/DitchPreview.cs (`using`)

## Fuera de alcance
Que el evaluador lea por interfaces (pregunta 1 de la propuesta).

## Dependencias
Depende de: la nota al ADR-0016 y 068.

## Evidencias
**Exigido**: los tests existentes en verde, el hash y la línea base más corta.
**Fallo inicial**: N/A (refactor puro, sin comportamiento nuevo)
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Refactor: sin test nuevo.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
