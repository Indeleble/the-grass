# Historia 124: El nudo queda en el plano de su plataforma para todos sus tramos

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **MVP**: sí
> **Estado**: Hecha (2026-12-26)
> **Capa**: Simulación · **Tipo**: Lógica · **Estimación**: M · **Modelo**: Opus (núcleo)
> **Origen**: hallazgo M1 (medio, anterior a la rama) de la segunda ronda de `production/informes/revisiones/previa-r847-herr-114.md`
> **Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), reglas 1, 6 y 11 · **ADR**: ADR-0003 (aprobado) D7, ADR-0016 (aprobado) D8
> **Cambia la simulación**: sí
> **Última actualización**: 2026-12-26

## Contexto
Al unirse a un nodo existente y formar un nudo, solo el camino nuevo pedía la plataforma. Los tramos viejos sin empezar conservaban las cotas de su franja y, como mandan los encargos anteriores, 8 de las 11 celdas de la plataforma quedaban 12-13 cm fuera de su plano en una ladera del 10 %. Lo mismo pasaba en el otro extremo de un ramal al mover su nodo, porque la plataforma cambia de forma.

## Criterios de aceptación
Tests en `tests/Simulation.Tests/Roads/NodePlatformTests.cs`, con los encargos reales de una partida montada; el terreno se mira con la obra terminada.
- [x] CA-H124-1: en pausa, tras unir un tercer ramal al quiebro de un camino o a la esquina de dos, cada celda de la plataforma queda en su plano. — `Build_FromANodeOfRoadsNotStarted_…` (2 casos)
- [x] CA-H124-2: también si después se cruza uno de los tramos viejos lejos del nudo. — `Build_AcrossARoadFarFromItsJunction_…`
- [x] CA-H124-3: en laderas al azar, lo que la vista previa acepta se aplica y queda en su plano; un tramo viejo que se queda sin tierra que mover se construye igual. — `Build_FromNodesOnManySlopes_…` (60 casos), `Build_WhereARoadOnlyChangedTheGroundUnderThePlatform_…`
- [x] CA-H124-4: la vista previa sobre la captura y la validación sobre el estado dan la misma huella. — `Preview_FromANodeOfRoadsNotStartedOverACapture_…`
- [x] CA-H124-5: mover el extremo de un ramal deja la plataforma nueva del otro extremo en su plano. — `Move_TheFarEndOfARoadOfAJunction_…` (2 casos)
- [x] CA-H124-6: lo mismo en laderas al azar, y lo que la vista previa acepta se aplica. — `Move_TheFarEndOfARoadOfAJunctionOnManySlopes_…` (60 casos)

## Notas y decisiones
- **Al construir**, los tramos sin empezar de un nodo donde el plano pone plataforma renuncian a su encargo y lo piden otra vez con ella, como las partes de un corte. `Validate` lo ensaya con `CanReplace` y la vista previa cuenta los taludes de esa plataforma en cada camino.
- **Al mover**, esos tramos se planean otra vez junto a los que se mueven, así que la plataforma vieja no deja restos.
- **`MakeBanksAgain` pisaba la plataforma**: volvía a pedir los tramos recién encargados con cotas del encargo cancelado. Lo destapó CA-H124-6; ahora no toca los recién encargados.
- **Encargo que se queda sin nada que mover**: el tramo olvida el cancelado (`RoadNetwork.ForgetWorkOrder`); si no, lo esperaba para siempre. Pasaba en 44 de 400 terrenos de prueba.
- **Ampliada por la [129](historia-129-los-vecinos-de-un-camino-nuevo-toman-su-rampa.md)**: esos tramos toman además la rampa de la plataforma.
- **Límite**: un tramo viejo con la obra empezada conserva su encargo; es CA-H118-10.

## Archivos (5 de producción)
- src/Simulation/Roads/BuildRoadHandler.cs
- src/Simulation/Roads/EditRoadHandlers.cs
- src/Simulation/Roads/RoadNetwork.cs
- src/Simulation/Roads/RoadSectionsAgain.cs (nuevo; sale de `EditRoadHandlers.cs` en un refactor aparte)
- src/Simulation/Roads/RoadTerraformingRequest.cs

## Dependencias
- [121](historia-121-unirse-a-un-nodo-con-la-obra-sin-terminar.md) y [122](historia-122-mover-un-nodo-con-la-obra-sin-empezar.md), en la misma rama.

## Evidencias
**Exigido**: test xUnit antes que la implementación, con la aserción que falla.
**Fallo inicial** (2026-12-26): 6 de 7 en rojo.
```
Build_FromANodeOfRoadsNotStarted_LeavesThePlatformOnItsPlane (2 casos)
  Assert.All() Failure: 8 out of 11 items in the collection did not pass.
  Expected: 131000  Actual: 132249
Move_TheFarEndOfARoadOfAJunction_LeavesThePlatformOnItsPlane (2 casos)
  Assert.All() Failure: 10 out of 15 items in the collection did not pass.
```
**Verde final**: rápidas de `TheGrass.sln` (`5f1847f1`): 12.569 pasan (10.079 de Simulation y 2.490 de Presentation), 0 fallan, 5 omitidas que ya lo estaban. Lentas de `Roads`, `Terraforming` y `Session`: 56 pasan, 1 omitida. Build sin warnings en Debug y en Release, `comprobar-premisas.ps1` sin hallazgos y formato limpio en lo tocado. SimCli (Release), semilla 1, día 1: 12:00 `1622e6deff71784a` y 24:00 `1ba03d3a9faf04ae`, sin cambios. Falta el soak corto de la tanda.

## Revisión de código
Autorrevisión de la sesión (2026-12-26); el repaso independiente es el de `previa-r847-herr-114.md`.
- Los tramos que vuelven a pedir van por identificador, entre las partes de los cortes y las piezas nuevas; mismo orden en `Validate` y en `Apply`.
- Veredicto: APPROVED.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Sin parte visible; decisiones propias aceptadas por el usuario el 2026-12-26; bateria 2026-12-26-bateria-b (PASS).
