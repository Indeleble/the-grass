# Historia 066: Las bocas y los cortes de una acequia van con su sistema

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
**Origen**: propuesta de la 036 (`production/informes/revisiones/propuesta-036-lectores-de-la-vista-previa-2027-01-01.md`). `DitchMouths` y `DitchCutPath` son reglas de acequias que no leen la captura.
**Qué hace**: los dos pasan a `HydraulicWorks`. Además, `DitchTrace`, `DitchCutPoint` y `DitchBedLimit` salen de `DitchPlanEvaluator.cs` a su propio archivo, todavía en `Preview`, para que la 067 sea solo un cambio de sitio.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0016 D8 y su nota de 2027-01-01 (por aprobar) y ADR-0020 (aprobado) · **Ensamblado**: Simulation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H066-1: el cruce `Preview → Water` no existe y se borra de `folder-cycles-baseline.txt`. Lo que suba en las líneas de `HydraulicWorks` es lo que baja en las de `Preview`, sin ningún par de carpetas nuevo.
- [ ] CA-H066-2: ningún tipo cambia de nombre ni de firma.
- [ ] CA-H066-3: sin cambio de comportamiento: batería rápida y lentas de `Preview` y `HydraulicWorks` en verde antes y después, sin tocar aserciones (solo `using`); SimCli día 1 12:00 con el mismo hash que `main`.
- [ ] CA-H066-4: commits solo `refactor(...)`, con `git mv`; la entrada de `DitchMouths` en `size-baseline.txt` solo cambia de nombre.

## Archivos
Contados sobre el código (2027-01-01), 5 de producción (`src/Simulation/`):
- HydraulicWorks/DitchMouths.cs (viene de `Preview/`)
- HydraulicWorks/DitchCutPath.cs (viene de `Preview/`)
- Preview/DitchHoles.cs (`using`)
- Preview/DitchTrace.cs (nuevo; sale de `DitchPlanEvaluator.cs`)
- Preview/DitchPlanEvaluator.cs

## Fuera de alcance
Cambiar las reglas de las bocas.

## Dependencias
Depende de: la nota al ADR-0016 y 031 (comentario de `DitchMouths`). Nunca a la vez que la 024 (resolución de canales).

## Evidencias
**Exigido**: los tests existentes en verde, el hash y la línea base más corta.
**Fallo inicial**: N/A (refactor puro, sin comportamiento nuevo)
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Refactor: sin test nuevo.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
