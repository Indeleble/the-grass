# Historia 056: Los tests de tiempo van aparte y los omitidos se vigilan

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-T; tdd-flujo, b2, b3, b5 y c5)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Lógica (solo tests y herramientas)
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: las baterías en rojo de diciembre, y la del 2027-01-01, cayeron solo por tests que miden tiempo con la máquina ocupada. Hay 5 tests omitidos que el registro no cuenta; uno espera a herramientas 083, bloqueada por una rama que se integró el 2026-12-26.
**Qué hace**: etiqueta los tests de tiempo para pasarlos a solas, y un test comprueba que cada omitido cita una historia viva.
**Especificación**: N/A (calidad interna) · **ADR**: N/A · **Ensamblado**: proyectos de test · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H056-1: todo test que falla por un límite de **tiempo** lleva `[Trait("Category", "Timing")]` además de `Slow`. Entran al menos `HerbaceousDayStepCostTests`, `HerbaceousPublisherCostTests`, `PlanTriangulationSpeedTests` y `DitchFieldTests`. Los que miden memoria o número de operaciones no: son estables. La ficha trae la lista.
- [ ] CA-H056-2: un test sobre el código falla si uno que usa `Stopwatch` y compara con un límite no lleva la etiqueta.
- [ ] CA-H056-3: un test falla si un `Skip` no cita una historia (épica y número) que exista, o si esa historia ya está `Hecha`.
- [ ] CA-H056-4: no se sube ningún límite de tiempo ni se borra ningún test.
- [ ] CA-H056-5 (**la principal, en `tools/`**): `registrar-bateria.ps1` deja fuera `Timing` y los pasa después, a solas. Si fallan, lo escribe como aviso con sus cifras, sin cambiar el PASS.
- [ ] CA-H056-6 (**la principal, en `tools/`**): el registro dice cuántos se omitieron y guarda las duraciones; los de más de 10 s sin etiqueta `Slow` salen en una lista.

## Archivos
Contados sobre el código (2027-01-01), **0 de `src/`**. De test, los que usan `Stopwatch` con límite (26 archivos de `Simulation.Tests` y `Presentation.Tests` usan `Stopwatch`; se mira cuáles comparan) y `Architecture/SkippedTestsTests.cs` (nuevo). Además, `tools/registrar-bateria.ps1` (**solo la principal**).

## Fuera de alcance
Hacer más rápido lo que miden. Desbloquear herramientas 083: fila P5 de la épica.

## Dependencias
Ninguna de esta épica. Espera a `r1330-escalon` (reclama `tests/Simulation.Tests/*`). CA-H056-5 se integra a la vez que CA-H056-1; si no, los `Timing` seguirían en las lentas.

## Evidencias
**Exigido**: los dos tests nuevos.
**Fallo inicial** (lo rellena /dev-story, con aserción):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
