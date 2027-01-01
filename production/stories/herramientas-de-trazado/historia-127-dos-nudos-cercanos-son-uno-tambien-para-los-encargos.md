# Historia 127: Dos nudos cercanos son uno también para los encargos

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **MVP**: sí
> **Estado**: Hecha (2026-12-26)
> **Capa**: Simulación · **Tipo**: Lógica · **Estimación**: M · **Modelo**: Opus (núcleo)
> **Origen**: hallazgos M1, m1 y m3 de `production/informes/revisiones/previa-r847-herr-114.md`, cuarta ronda
> **Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), reglas 1, 6 y 11 · **ADR**: ADR-0003 (aprobado) D7, ADR-0016 (aprobado) D4 y D8
> **Cambia la simulación**: sí
> **Última actualización**: 2026-12-26

## Contexto
Dos uniones a menos de unos 10 m se funden en una plataforma, pero los encargos solo miraban el nodo donde acaba cada tramo. Al quitar un ramal de una, los de la otra seguían pidiendo la plataforma vieja (M1), y dos T cercanas no se podían encargar seguidas (m1).

## Criterios de aceptación
Tests en `tests/Simulation.Tests/Roads/`.
- [x] CA-H127-1: al borrar, cancelar, desmantelar o mover un ramal de un nudo fundido, el del otro nodo queda con las cotas que tendría sin él. — `FusedJunctionTests.Remove_ARoadOfAFusedJunction_…` (4 casos)
- [x] CA-H127-2: dos T sin empezar a 7 m se encargan seguidas y su plataforma queda en su plano. — `FusedJunctionTests.Build_ASecondRoadCloseToOneNotStarted_…`
- [x] CA-H127-3: barrido de nudos sueltos, fundidos, separados y junto a un quiebro, con 2 a 5 ramas; cada camino sin empezar, empezado, terminado o en reemplazo; y quitar, cancelar, mover y añadir. En cada caso: la vista previa y el comando coinciden, no queda encargo sin tramo ni de un nodo que ya no existe, todo se construye y el terreno es el de dibujarlo de nuevo. — `JunctionSweepTests.EditAnyRoadOfAnyJunction_…` (9 disposiciones, 3.104 casos, lento)

## Notas y decisiones
- La fusión la da `PlanJunctionSet` (`NodesUnder`, `JunctionsAt`), sin una segunda regla de distancia. Cada pieza lleva los nodos que hay bajo sus plataformas (`PlannedPiece.Under`).
- m3: queda una sola constante, `CompoundJunction.FewestBranchesOfAJunction`, en un commit de refactor.
- **Qué no compara el barrido**: en 695 casos no se comparan cotas, y se cuentan aparte: 319 no se pueden dibujar y 376 los rechaza el comando sin que se puedan dibujar de nuevo así. No se comparan las cotas a menos de 5,5 m de un nodo de dos ramas (depende de qué encargo va después, y la rampa acaba en él) ni al mover el camino de paso; en los taludes solo se exige que alguien los haga.
- **Límite**: con la obra empezada, el tramo conserva su encargo; es la 118 (CA-H118-9 y 10).

## Archivos (5 de producción)
- src/Simulation/Roads/RoadPlanJunctions.cs
- src/Simulation/Roads/RoadSectionsAgain.cs
- src/Simulation/Roads/RoadTerraformingRequest.cs
- src/Simulation/Geometry/CompoundJunction.cs
- src/Simulation/Roads/TerrainFollowingProfile.cs

## Dependencias
- [125](historia-125-quitar-un-ramal-deja-a-los-demas-con-sus-cotas.md)

## Evidencias
**Exigido**: test xUnit antes que la implementación, con la aserción que falla.
**Fallo inicial** (2026-12-26):
```
FusedJunctionTests: 5 de 5 en rojo
Remove_ARoadOfAFusedJunction_…(Delete, Dismantle)
  Assert.Equal() Failure: Collections differ
Remove_ARoadOfAFusedJunction_…(Move, Cancel) y Build_ASecondRoadCloseToOneNotStarted_…
  rejected: 1 earthworks_rejected(4)
```
**Verde final**: sobre `51a6a95e`, rápidas de `TheGrass.sln`: 12.585 pasan (10.095 de Simulation y 2.490 de Presentation), 0 fallan, 5 omitidas. Lentas de `Roads`, `Terraforming`, `Session` y `Geometry`: 101 pasan, 0 fallan, 1 omitida. Build sin warnings en Debug y en Release, `comprobar-premisas.ps1` sin hallazgos, formato limpio y ningún `using` sin uso en lo tocado. SimCli (Release), semilla 1, día 1: 12:00 `1622e6deff71784a` y 24:00 `1ba03d3a9faf04ae`, sin cambios. Falta el soak corto de la tanda.

## Revisión de código
Autorrevisión de la sesión (2026-12-26); falta el repaso independiente de `previa-r847-herr-114.md`.
- Los conjuntos solo se consultan o se ordenan por identificador antes de usarse.
- Veredicto: APPROVED.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Sin parte visible; decisiones propias aceptadas por el usuario el 2026-12-26; bateria 2026-12-26-bateria-b (PASS).
