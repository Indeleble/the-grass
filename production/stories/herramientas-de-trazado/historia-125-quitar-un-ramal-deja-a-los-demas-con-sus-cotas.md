# Historia 125: Quitar un ramal deja a los demás del nudo con sus propias cotas

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **MVP**: sí
> **Estado**: Hecha (2026-12-26)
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

De la tercera ronda de la revisión previa (M1 y m1), en `tests/Simulation.Tests/Roads/JunctionBranchesTests.cs`:
- [x] CA-H125-5: al desmantelar o cancelar entero el camino del que salía un ramal sin empezar, terminado o no, el ramal queda con las cotas que tendría solo. — `Remove_TheRoadARoadNotStartedLeavesFrom_…` (3 casos)
- [x] CA-H125-6: en una esquina de dos, mover el otro extremo de uno no cambia el encargo del otro. — `Move_TheFarEndOfARoadOfABend_…`
- [x] CA-H125-7: con 2, 3 y 4 ramas, terminadas o sin empezar, y cada una intacta, borrada, cancelada, desmantelada o movida, los tramos sin empezar piden la plataforma solo si quedan tres ramas o más, y en una esquina ningún encargo se rehace para pedir lo mismo. — `EditAnyRoadsOfANode_…` (705 combinaciones, lento)

## Notas y decisiones
- Los vecinos sin empezar se planean de nuevo con su trazo (`RoadSectionsAgain.LayNeighbours`) si compartían nudo con lo que se quita o le habían cedido taludes. Sustituye a `MakeBanksAgain` de la 123, que reconstruía las cotas a partir de los encargos cancelados; sus criterios siguen en verde.
- Si lo nuevo no fuera construible, el tramo conserva su encargo, como en la 123.
- **Comandos repasados**: construir y mover (124); borrar, cancelar y desmantelar (esta). `roads.split_section` solo admite tramos terminados. `terraforming.cancel` deja el tramo sin encargo, como antes.
- **Una sola regla para las ramas de un nudo** (`RoadTerraformingRequest.BranchesAt`): cada tramo vivo que acaba en él es una, y un tramo En reemplazo y su obra nueva en ese nudo son una sola. La usan el plan, para poner la plataforma, y `RoadSectionsAgain.Leaving`, que cuenta las ramas antes de que el comando cambie la red.
- Consecuencia: ya se puede mover un segundo tramo terminado de un nudo con otro En reemplazo. Antes se rechazaba, porque el viejo y su obra nueva contaban como dos ramas con un ángulo demasiado cerrado.
- **Taludes cedidos** (m2): `TakesBackBanks` sustituye a `HasLeftBanksTo`. En una esquina, un encargo solo se rehace si el nuevo va a hacer celdas que había cedido; los cancelados se filtran una sola vez, en `LayNeighbours`.
- **En un nudo de tres o más**, todos los tramos sin empezar piden de nuevo su encargo si cambia una rama, aunque alguno acabe con las mismas cotas: la plataforma la pone entera el primero que la pide, y sustituir solo algunos dejaría celdas sin dueño.
- Los rechazos de más que quedaban al mover un ramal los quitó la [126](historia-126-mover-un-ramal-no-choca-con-la-plataforma-que-se-va-a-rehacer.md), y los nudos fundidos con otro cercano, la [127](historia-127-dos-nudos-cercanos-son-uno-tambien-para-los-encargos.md).
- **Límite**: un vecino con la obra empezada se queda como estaba; es CA-H118-9.

## Archivos (7 de producción: 5 en la primera entrega; la tercera ronda toca 6)
- src/Simulation/Roads/CancelRoadHandler.cs
- src/Simulation/Roads/EditRoadHandlers.cs
- src/Simulation/Roads/RoadPlanJunctions.cs (tercera ronda)
- src/Simulation/Roads/RoadSectionsAgain.cs
- src/Simulation/Roads/RoadTerraformingRequest.cs (tercera ronda)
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
**Fallo inicial de la tercera ronda** (2026-12-26, sobre `4da19b1b`): 7 de 7 en rojo.
```
Move_TheFarEndOfARoadOfABend_KeepsTheOrderOfTheOther
  Assert.Equal() Failure: Values differ (Expected: 2, Actual: 4)
Remove_TheRoadARoadNotStartedLeavesFrom_LeavesTheLevelsOfTheOtherAlone (3 casos)
  Assert.Equal() Failure: Collections differ
EditAnyRoadsOfANode_LeavesThoseNotBegunWithAPlatformOnlyIfItIsAJunction (3 casos; con 4 ramas, 165 fallos)
```
**Verde final**: tercera ronda, sobre `9fb2e148`, rápidas de `TheGrass.sln`: 12.573 pasan (10.083 de Simulation y 2.490 de Presentation), 0 fallan, 5 omitidas que ya lo estaban. Lentas de `Roads`, `Terraforming` y `Session`: 59 pasan, 1 omitida. Build sin warnings en Debug y en Release, `comprobar-premisas.ps1` sin hallazgos, formato limpio y ningún `using` sin uso (IDE0005) en los archivos de la rama. SimCli (Release), semilla 1, día 1: 12:00 `1622e6deff71784a` y 24:00 `1ba03d3a9faf04ae`, sin cambios.
**Verde final de la primera entrega**: rápidas de `TheGrass.sln` (`5f1847f1`): 12.569 pasan (10.079 de Simulation y 2.490 de Presentation), 0 fallan, 5 omitidas que ya lo estaban. Lentas de `Roads`, `Terraforming` y `Session`: 56 pasan, 1 omitida. Build sin warnings en Debug y en Release, `comprobar-premisas.ps1` sin hallazgos y formato limpio en lo tocado. SimCli (Release), semilla 1, día 1: 12:00 `1622e6deff71784a` y 24:00 `1ba03d3a9faf04ae`, sin cambios. Falta el soak corto de la tanda.

## Revisión de código
Autorrevisión de la sesión (2026-12-26); el repaso independiente es el de `previa-r847-herr-114.md`.
- Los vecinos se recorren por identificador de tramo; los conjuntos solo se consultan.
- `RoadSectionsAgain` solo lee: `CommandRulesTests` avisó de que recibía el acceso de escritura, y ahora se lo pasa el manejador en cada llamada.
- Tercera ronda: M1, m1 y m2 cerrados con una sola regla de ramas; falta el repaso del revisor. m2 va en el mismo commit que el arreglo porque el método cambia entero.
- Veredicto: APPROVED.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Sin parte visible; decisiones propias aceptadas por el usuario el 2026-12-26; bateria 2026-12-26-bateria-b (PASS).
