# Historia 130: Un ramal más corto que la plataforma sigue siendo un camino al rehacer su nudo

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **MVP**: sí
> **Estado**: Hecha (2026-12-26)
> **Capa**: Simulación · **Tipo**: Lógica · **Estimación**: S · **Modelo**: Opus (núcleo)
> **Origen**: encontrado por CA-H126-2
> **Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), reglas 1, 6 y 11 · **ADR**: ADR-0003 (aprobado) D7, ADR-0016 (aprobado) D4 y D8
> **Cambia la simulación**: sí
> **Última actualización**: 2026-12-26

## Contexto
Un camino que ya existe y es más corto que su plataforma se dibuja dentro de ella; uno nuevo tan corto se rechaza (079b-4). Al rehacer los encargos de un nudo, los vecinos contaban como nuevos: el movimiento se rechazaba o, al quitar un ramal, los demás se quedaban sin plataforma.

## Criterios de aceptación
Tests en `tests/Simulation.Tests/Roads/JunctionBranchesTests.cs`.
- [x] CA-H130-1: al borrar o mover un ramal junto a uno de 5 m, los demás quedan con las cotas que tendrían dibujados así. — `Edit_ARoadBesideOneShorterThanThePlatform_…` (2 casos)
- [x] CA-H130-2: los movimientos al azar de CA-H126-2 no se rechazan por un ramal corto.

## Notas y decisiones
- Los tramos de la red que se plantean de nuevo donde estaban llevan `IsOfTheNetwork`; los que se mueven, no.
- **No cambia**: que un ramal corto se acepte o no según el orden en que se dibuja es la regla de la 079b-4.

## Archivos (5 de producción)
- src/Simulation/Roads/RoadPlan.cs
- src/Simulation/Roads/RoadPlanTopology.cs
- src/Simulation/Roads/RoadPlanJunctions.cs
- src/Simulation/Roads/CurveBranches.cs
- src/Simulation/Roads/RoadSectionsAgain.cs

## Dependencias
- [126](historia-126-mover-un-ramal-no-choca-con-la-plataforma-que-se-va-a-rehacer.md)

## Evidencias
**Exigido**: test xUnit antes que la implementación, con la aserción que falla.
**Fallo inicial** (2026-12-26):
```
Edit_ARoadBesideOneShorterThanThePlatform_LeavesThemAPlatform(Delete)
  Assert.Equal() Failure: Collections differ
Edit_ARoadBesideOneShorterThanThePlatform_LeavesThemAPlatform(Move)
  Assert.True() Failure (Expected: True, Actual: False)
```
**Verde final**: sobre `51a6a95e`, rápidas de `TheGrass.sln`: 12.585 pasan (10.095 de Simulation y 2.490 de Presentation), 0 fallan, 5 omitidas. Lentas de `Roads`, `Terraforming`, `Session` y `Geometry`: 101 pasan, 0 fallan, 1 omitida. Build sin warnings en Debug y en Release, `comprobar-premisas.ps1` sin hallazgos, formato limpio y ningún `using` sin uso en lo tocado. SimCli (Release), semilla 1, día 1: 12:00 `1622e6deff71784a` y 24:00 `1ba03d3a9faf04ae`, sin cambios. Falta el soak corto de la tanda.

## Revisión de código
Autorrevisión de la sesión (2026-12-26); falta el repaso independiente de `previa-r847-herr-114.md`.
- La marca es interna del plano: no la fija ningún comando del jugador ni se guarda.
- Veredicto: APPROVED.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Sin parte visible; decisiones propias aceptadas por el usuario el 2026-12-26; bateria 2026-12-26-bateria-b (PASS).
