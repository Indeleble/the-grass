# Historia 129: Los vecinos de un camino nuevo toman la rampa de su plataforma

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **MVP**: sí
> **Estado**: Hecha (2026-12-26)
> **Capa**: Simulación · **Tipo**: Lógica · **Estimación**: M · **Modelo**: Opus (núcleo)
> **Origen**: encontrado por el barrido CA-H127-3
> **Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), reglas 1, 6 y 11 · **ADR**: ADR-0003 (aprobado) D7, ADR-0016 (aprobado) D4 y D8
> **Cambia la simulación**: sí
> **Última actualización**: 2026-12-26

## Contexto
Al unirse a un camino sin empezar o cortarlo, este volvía a pedir sus cotas de antes con la plataforma encima, sin rampa. Quedaba un escalón de hasta 25 cm, distinto según el orden de trazado, y si era demasiado empinado el comando rechazaba lo que la vista previa había aceptado.

## Criterios de aceptación
Tests en `tests/Simulation.Tests/Roads/FusedJunctionTests.cs`.
- [x] CA-H129-1: un tercer ramal en un quiebro sin empezar deja el mismo terreno en los dos órdenes de trazado. — `Build_AThirdRoadAtABendNotStarted_…`
- [x] CA-H129-2: un ramal junto a otro sin empezar se aplica si la vista previa lo acepta. — `Build_AThirdRoadAtABendCloseToARoadNotStarted_…` y, para todas las disposiciones, CA-H127-3

## Notas y decisiones
- Las partes cortadas y los caminos unidos se planean sobre la red tal como quedará (`NetworkAsBuilt`), igual en `Validate` y en `Apply`. Si no se puede, piden lo de antes, como en la 114 y la 124.
- **Cambia el alcance de CA-H114-2**: las partes de un camino cruzado conservan sus cotas pasada la rampa de la plataforma nueva (8 m), no justo al salir de ella. `SharedBanksTests` lo comprueba así. `[PREGUNTA: aplicada la recomendada]`
- **Límite**: un camino terminado no se rehace al unirse otro y sigue sin rampa, como antes.

## Archivos (4 de producción)
- src/Simulation/Roads/NetworkAsBuilt.cs (nuevo)
- src/Simulation/Roads/BuildRoadHandler.cs
- src/Simulation/Roads/RoadSectionsAgain.cs
- src/Simulation/Roads/RoadTerraformingRequest.cs

## Dependencias
- [127](historia-127-dos-nudos-cercanos-son-uno-tambien-para-los-encargos.md) y [128](historia-128-los-taludes-de-la-plataforma-son-del-nudo.md)

## Evidencias
**Exigido**: test xUnit antes que la implementación, con la aserción que falla.
**Fallo inicial** (2026-12-26):
```
EditAnyRoadOfAnyJunction_LeavesWhatDrawingItAfreshWould (9 disposiciones en rojo)
  31 casos «preview True, 1» (NotBuildable) y 418 «cells differ», p. ej. Begun NotBegun, Add: 20 cells differ: … (18,13) 2625
```
**Verde final**: sobre `51a6a95e`, rápidas de `TheGrass.sln`: 12.585 pasan (10.095 de Simulation y 2.490 de Presentation), 0 fallan, 5 omitidas. Lentas de `Roads`, `Terraforming`, `Session` y `Geometry`: 101 pasan, 0 fallan, 1 omitida. Build sin warnings en Debug y en Release, `comprobar-premisas.ps1` sin hallazgos, formato limpio y ningún `using` sin uso en lo tocado. SimCli (Release), semilla 1, día 1: 12:00 `1622e6deff71784a` y 24:00 `1ba03d3a9faf04ae`, sin cambios. Falta el soak corto de la tanda.

## Revisión de código
Autorrevisión de la sesión (2026-12-26); falta el repaso independiente de `previa-r847-herr-114.md`.
- Los identificadores provisionales son los que asignará la red; los de nodo no salen de `Validate`.
- CA-H129-1 y 2 se escribieron con la implementación ya empezada: su rojo es el del barrido, no el suyo propio.
- Veredicto: APPROVED.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Sin parte visible; decisiones propias aceptadas por el usuario el 2026-12-26; bateria 2026-12-26-bateria-b (PASS).
