# Historia 070: Los auxiliares del evaluador de acequias van con él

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
**Origen**: propuesta de la 036 (`production/informes/revisiones/propuesta-036-lectores-de-la-vista-previa-2027-01-01.md`), segunda parte de la 069.
**Qué hace**: `DitchDirection`, `DitchHoles` y `DitchJoint` (con `DitchJoints` y `DitchCeiling`), que solo usa el evaluador, pasan a `Preview/Captures`.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0016 D8 y su nota de 2027-01-01 (por aprobar) · **Ensamblado**: Simulation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H070-1: los tres archivos declaran `TheGrass.Simulation.Preview.Captures`; ningún archivo de `Preview/` usa esa carpeta. Las cifras de `Preview` en `folder-cycles-baseline.txt` bajan y no aparece ningún par nuevo.
- [ ] CA-H070-2: la entrada de `DitchDirection` en `size-baseline.txt` solo cambia de nombre.
- [ ] CA-H070-3: sin cambio de comportamiento: batería rápida y lentas de `Preview` en verde antes y después, sin tocar aserciones (solo `using`); SimCli día 1 12:00 con el mismo hash que `main`.
- [ ] CA-H070-4: commits solo `refactor(...)`, con `git mv`.

## Archivos
Contados sobre el código (2027-01-01), 3 de producción, de `src/Simulation/Preview/` a `src/Simulation/Preview/Captures/`:
- DitchDirection.cs
- DitchHoles.cs
- DitchJoint.cs

## Fuera de alcance
Cambiar las reglas de dirección, pozos o uniones.

## Dependencias
Depende de: la nota al ADR-0016 y 069.

## Evidencias
**Exigido**: los tests existentes en verde, el hash y la línea base más corta.
**Fallo inicial**: N/A (refactor puro, sin comportamiento nuevo)
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Refactor: sin test nuevo.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
