# Historia 125: Quitar un ramal deja a los demás del nudo con sus propias cotas

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **MVP**: sí
> **Estado**: Implementada · **Rama**: `sesion/r847-herr-114`
> **Capa**: Simulación · **Tipo**: Lógica · **Estimación**: M · **Modelo**: Opus (núcleo)
> **Origen**: encontrado por la sesión al buscar M1 en los otros comandos (`previa-r847-herr-114.md`, segunda ronda)
> **Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), reglas 1, 6 y 11 · **ADR**: ADR-0003 (aprobado) D7, ADR-0016 (aprobado) D8
> **Cambia la simulación**: sí
> **Última actualización**: 2026-12-26

## Contexto
El defecto de M1 al revés: si se quita un ramal de un nudo, los tramos sin empezar que quedan seguían pidiendo la plataforma, aunque ya no hubiera nudo. Pasaba desde la 114 con las partes de un camino cruzado, y la 124 lo extendía a todos los tramos del nodo.

## Criterios de aceptación
Tests en `tests/Simulation.Tests/Roads/NodePlatformTests.cs`, con los encargos reales de una partida montada.
- [x] CA-H125-1: tras borrar, cancelar o desmantelar el tercer ramal, las cotas pedidas por los otros dos son las que tendrían sin él. — `Remove_TheThirdRoadOfAJunction_…` (3 casos)
- [x] CA-H125-2: lo mismo para las partes de un camino al cancelar el que lo cruzó. — `Cancel_ARoadThatCutAnother_…`
- [x] CA-H125-3: también en laderas al azar, con uno o dos caminos en el nodo. — `Remove_TheThirdRoadOfAJunctionOnManySlopes_…` (60 casos)
- [x] CA-H125-4: si quedan tres ramales, la plataforma es la suya y queda en su plano. — `Delete_TheFourthRoadOfAJunction_…`

## Notas y decisiones
- Los vecinos sin empezar se planean de nuevo con su trazo (`RoadSectionsAgain.LayNeighbours`) si compartían nudo con lo que se quita o le habían cedido taludes. Sustituye a `MakeBanksAgain` de la 123, que reconstruía las cotas a partir de los encargos cancelados; sus criterios siguen en verde.
- Si lo nuevo no fuera construible, el tramo conserva su encargo, como en la 123.
- **Comandos repasados**: construir y mover (124); borrar, cancelar y desmantelar (esta). `roads.split_section` solo admite tramos terminados. `terraforming.cancel` deja el tramo sin encargo, como antes.
- **Límite**: un vecino con la obra empezada se queda como estaba; es CA-H118-9.

## Archivos (5 de producción)
- src/Simulation/Roads/CancelRoadHandler.cs
- src/Simulation/Roads/EditRoadHandlers.cs
- src/Simulation/Roads/RoadSectionsAgain.cs
- src/Simulation/Session/SessionRoads.cs
- src/Simulation/World/Terraforming/RoadWorkOrders.cs

## Dependencias
- [124](historia-124-el-nudo-queda-en-el-plano-de-su-plataforma.md), en la misma rama.

## Evidencias
**Exigido**: test xUnit antes que la implementación, con la aserción que falla.
**Fallo inicial** (2026-12-26): 5 en rojo.
```
Remove_TheThirdRoadOfAJunction_LeavesTheLevelsOfTheOthersAlone (3 casos)
Remove_TheThirdRoadOfAJunctionOnManySlopes_LeavesTheLevelsOfTheOthersAlone
Cancel_ARoadThatCutAnother_LeavesTheLevelsOfTheOtherAlone
  Assert.Equal() Failure: Collections differ
```
`Delete_TheFourthRoadOfAJunction_…` ya pasaba: es un test de caracterización.
**Verde final**: rápidas de `TheGrass.sln` (`5f1847f1`): 12.569 pasan (10.079 de Simulation y 2.490 de Presentation), 0 fallan, 5 omitidas que ya lo estaban. Lentas de `Roads`, `Terraforming` y `Session`: 56 pasan, 1 omitida. Build sin warnings en Debug y en Release, `comprobar-premisas.ps1` sin hallazgos y formato limpio en lo tocado. SimCli (Release), semilla 1, día 1: 12:00 `1622e6deff71784a` y 24:00 `1ba03d3a9faf04ae`, sin cambios. Falta el soak corto de la tanda.

## Revisión de código
Autorrevisión de la sesión (2026-12-26); el repaso independiente es el de `previa-r847-herr-114.md`.
- Los vecinos se recorren por identificador de tramo; los conjuntos solo se consultan.
- `RoadSectionsAgain` solo lee: `CommandRulesTests` avisó de que recibía el acceso de escritura, y ahora se lo pasa el manejador en cada llamada.
- Veredicto: APPROVED.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
